#!/usr/bin/env bash
# Đặt lại CSDL dev về dữ liệu demo sạch: XOÁ toàn bộ dữ liệu trong CSDL của container postgres (compose), tạo lại rỗng.
# Lần chạy API kế tiếp tự migrate + seed demo (profile http: Database__MigrateOnStartup, Seed__Demo). Dữ liệu demo dùng
# thời gian TƯƠNG ĐỐI theo lúc seed => chạy script này (rồi khởi động API) vào sáng ngày bảo vệ.
#
#   infra/scripts/reset-demo.sh            # hỏi xác nhận (gõ "reset")
#   infra/scripts/reset-demo.sh --yes      # bỏ qua hỏi (CI/tự động)
#   infra/scripts/reset-demo.sh --start    # sau khi reset, chạy luôn API (cần Seed:AdminPassword/DemoPassword)
#
# Mật khẩu demo KHÔNG nằm trong script: đặt bằng user-secrets của project Api
#   dotnet user-secrets set "Seed:AdminPassword" "<mật khẩu>" --project backend/src/TutorPlatform.Api
#   dotnet user-secrets set "Seed:DemoPassword"  "<mật khẩu>" --project backend/src/TutorPlatform.Api
# hoặc biến môi trường Seed__AdminPassword / Seed__DemoPassword. Script không đọc .env.
set -euo pipefail

repo_root="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
compose=(docker compose -f "$repo_root/infra/docker-compose.yml")
db_user="${POSTGRES_USER:-postgres}"
db_name="${POSTGRES_DB:-tutorplatform}"

assume_yes=false
start_api=false
for arg in "$@"; do
  case "$arg" in
    --yes|-y) assume_yes=true ;;
    --start) start_api=true ;;
    -h|--help) sed -n '2,15p' "${BASH_SOURCE[0]}"; exit 0 ;;
    *) echo "Tham số không hợp lệ: $arg" >&2; exit 2 ;;
  esac
done

echo "CẢNH BÁO: sẽ XOÁ toàn bộ CSDL '$db_name' trong container postgres (compose) và tạo lại rỗng."
if [[ "$assume_yes" != true ]]; then
  read -r -p 'Gõ "reset" để tiếp tục: ' answer
  if [[ "$answer" != "reset" ]]; then
    echo "Đã huỷ."
    exit 1
  fi
fi

"${compose[@]}" up -d postgres
"${compose[@]}" exec -T postgres sh -c 'until pg_isready -U "$POSTGRES_USER" >/dev/null 2>&1; do sleep 1; done'

# WITH (FORCE) ngắt kết nối đang mở (vd. API đang chạy) để DROP được; nên tắt API trước.
"${compose[@]}" exec -T postgres psql -v ON_ERROR_STOP=1 -U "$db_user" -d postgres \
  -c "DROP DATABASE IF EXISTS \"$db_name\" WITH (FORCE)" \
  -c "CREATE DATABASE \"$db_name\""
"${compose[@]}" exec -T postgres psql -v ON_ERROR_STOP=1 -U "$db_user" -d "$db_name" \
  -c "CREATE EXTENSION IF NOT EXISTS vector" -c "CREATE EXTENSION IF NOT EXISTS btree_gist"

echo "Đã tạo lại CSDL '$db_name'."
if [[ "$start_api" == true ]]; then
  echo "Khởi động API (migrate + seed demo)..."
  exec dotnet run --project "$repo_root/backend/src/TutorPlatform.Api" --launch-profile http
fi
echo "Bước tiếp: dotnet run --project backend/src/TutorPlatform.Api --launch-profile http   (migrate + seed demo tự chạy)"
