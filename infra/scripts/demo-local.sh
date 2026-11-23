#!/usr/bin/env bash
# Dựng TOÀN BỘ hệ thống chạy local để quay video demo: PostgreSQL + pgvector, Mailpit, API (.NET trong Docker),
# web (nginx trong Docker), kiểm Ollama + model, dữ liệu demo (seed tự chạy lúc API khởi động).
#
#   infra/scripts/demo-local.sh                 # dựng (build lại image nếu mã đổi) rồi chờ sẵn sàng
#   infra/scripts/demo-local.sh --reset         # XOÁ dữ liệu của stack demo (project tpdemo), seed lại dữ liệu mới
#   infra/scripts/demo-local.sh --pull-models   # tải model Ollama còn thiếu (qwen2.5:7b-instruct, nomic-embed-text)
#   infra/scripts/demo-local.sh --show-passwords# in thông tin đăng nhập admin/demo (mặc định KHÔNG in)
#   infra/scripts/demo-local.sh --no-build      # dùng image cũ, không build lại
#   infra/scripts/demo-local.sh --down          # dừng và gỡ container app (giữ dữ liệu)
#
# Bí mật sinh ngẫu nhiên MỘT LẦN và lưu NGOÀI repo ở DEMO_ENV_FILE (mặc định C:/DoAn/keys/demo-local.env; tự tạo
# thư mục). Script không đọc .env của repo và không ghi gì vào repo.
set -euo pipefail

repo_root="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && { pwd -W 2>/dev/null || pwd; })"
# Chạy trong compose project RIÊNG (tpdemo) với cổng và volume riêng: không đụng CSDL dev (tutorplatform, 5432) đang có.
project="${DEMO_PROJECT:-tpdemo}"
export API_PORT="${API_PORT:-5081}" WEB_PORT="${WEB_PORT:-5174}" POSTGRES_PORT="${POSTGRES_PORT:-5543}"
export MAILPIT_SMTP_PORT="${MAILPIT_SMTP_PORT:-1126}" MAILPIT_UI_PORT="${MAILPIT_UI_PORT:-8126}"
compose=(docker compose -p "$project" -f "$repo_root/infra/docker-compose.yml")
env_file="${DEMO_ENV_FILE:-C:/DoAn/keys/demo-local.env}"
api_port="$API_PORT"
web_port="$WEB_PORT"
ollama_url="${OLLAMA_URL:-http://localhost:11434}"
tags_file="$(mktemp)"

do_reset=false; do_pull=false; show_secrets=false; do_build=true; do_down=false
for arg in "$@"; do
  case "$arg" in
    --reset) do_reset=true ;;
    --pull-models) do_pull=true ;;
    --show-passwords) show_secrets=true ;;
    --no-build) do_build=false ;;
    --down) do_down=true ;;
    -h|--help) sed -n '2,13p' "${BASH_SOURCE[0]}"; exit 0 ;;
    *) echo "Tham số không hợp lệ: $arg" >&2; exit 2 ;;
  esac
done
export MSYS_NO_PATHCONV=1

say() { printf '\n== %s\n' "$*"; }

if [[ "$do_down" == true ]]; then
  "${compose[@]}" --profile app down
  echo "Đã dừng stack demo (dữ liệu giữ trong volume; xoá hẳn bằng --reset)."
  exit 0
fi

say "1. Docker"
if ! docker info >/dev/null 2>&1; then
  echo "Docker chưa chạy. Mở Docker Desktop rồi chạy lại." >&2
  exit 1
fi
echo "Docker sẵn sàng."

say "2. Bí mật (ngoài repo)"
# Từ chối đặt tệp bí mật bên trong repo (dễ bị commit nhầm).
case "$(cd "$(dirname "$env_file")" 2>/dev/null && pwd -W 2>/dev/null || dirname "$env_file")/" in
  "$repo_root"/*) echo "DEMO_ENV_FILE không được nằm trong repo ($repo_root)." >&2; exit 1 ;;
esac
umask 077
mkdir -p "$(dirname "$env_file")"
if [[ ! -f "$env_file" ]]; then
  {
    printf '%s=%s\n' APP_JWT_KEY "$(openssl rand -base64 48 | tr -d '\n')"
    printf '%s=%s\n' APP_ADMIN_PASSWORD "$(openssl rand -hex 9)Aa1"
    printf '%s=%s\n' APP_DEMO_PASSWORD "$(openssl rand -hex 9)Aa1"
  } > "$env_file"
  echo "Đã tạo $env_file (giá trị ngẫu nhiên)."
else
  echo "Dùng lại $env_file."
fi
set -a
# shellcheck disable=SC1090
source "$env_file"
set +a

say "3. Ollama và model AI"
if ! curl -fsS -m 5 "$ollama_url/api/tags" >"$tags_file" 2>/dev/null; then
  echo "Ollama chưa trả lời ở $ollama_url, thử khởi động..."
  if command -v ollama >/dev/null 2>&1; then
    (nohup ollama serve >/dev/null 2>&1 &) || true
    for _ in $(seq 1 20); do
      curl -fsS -m 3 "$ollama_url/api/tags" >"$tags_file" 2>/dev/null && break
      sleep 2
    done
  fi
fi
ai_ok=true
if [[ -s "$tags_file" ]]; then
  echo "Ollama đang chạy ở $ollama_url."
  for model in qwen2.5:7b-instruct nomic-embed-text; do
    if grep -q "\"$model" "$tags_file"; then
      echo "Model $model: có."
    elif [[ "$do_pull" == true ]]; then
      echo "Tải model $model..."; ollama pull "$model"
    else
      echo "Model $model: THIẾU (chạy lại với --pull-models). Trợ giảng AI sẽ lỗi cho tới khi có."
      ai_ok=false
    fi
  done
else
  echo "Không kết nối được Ollama: trợ giảng AI sẽ báo ngoại tuyến (phần còn lại vẫn chạy)."
  ai_ok=false
fi
rm -f "$tags_file"

if [[ "$do_reset" == true ]]; then
  say "4. Đặt lại dữ liệu demo"
  "${compose[@]}" --profile app down -v
  echo "Đã xoá volume của project $project (CSDL dev tutorplatform ở cổng 5432 KHÔNG bị đụng)."
fi

say "5. Dựng postgres, mailpit, api, web"
build_args=()
[[ "$do_build" == true ]] && build_args+=(--build)
"${compose[@]}" --profile app up -d "${build_args[@]}"

say "6. Chờ API sẵn sàng (migrate + seed demo có thể mất 1-2 phút lần đầu)"
for i in $(seq 1 90); do
  code="$(curl -s -o /dev/null -m 3 -w '%{http_code}' "http://localhost:$api_port/health" || true)"
  if [[ "$code" == "200" ]]; then echo "API /health = 200."; break; fi
  if [[ "$i" == 90 ]]; then
    echo "API chưa sẵn sàng sau 3 phút (health=$code). Xem: docker compose -p $project -f infra/docker-compose.yml logs api" >&2
    exit 1
  fi
  sleep 2
done
web_code="$(curl -s -o /dev/null -m 5 -w '%{http_code}' "http://localhost:$web_port/" || true)"
echo "Web / = $web_code."

say "SẴN SÀNG"
echo "Web:      http://localhost:$web_port"
echo "API:      http://localhost:$api_port   (health: /health)"
echo "Mailpit:  http://localhost:$MAILPIT_UI_PORT        (email xác nhận/quên mật khẩu)"
echo "Admin:    admin@tutorplatform.local"
echo "Học viên: minhanh.nguyen@demo.tutorplatform.local, giabao.tran@demo.tutorplatform.local, khanhlinh.le@demo.tutorplatform.local"
echo "Gia sư:   lan.nguyen@demo.tutorplatform.local, quan.tran@demo.tutorplatform.local, phuc.le@demo.tutorplatform.local ..."
if [[ "$show_secrets" == true ]]; then
  echo "Đăng nhập admin: $APP_ADMIN_PASSWORD"
  echo "Đăng nhập học viên/gia sư demo (cùng một chuỗi): $APP_DEMO_PASSWORD"
else
  echo "Mật khẩu đăng nhập: nằm ở $env_file (chạy lại với --show-passwords để in)."
fi
[[ "$ai_ok" == true ]] || echo "LƯU Ý: AI chưa đủ điều kiện (xem mục 3)."
echo "Thanh toán dùng cổng giả lập (tiền giả). Dữ liệu demo dùng thời gian tương đối: nên --reset vào ngày quay."
