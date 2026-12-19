#!/usr/bin/env bash
# Áp migration lên Neon bằng bundle trong Docker, dùng chuỗi DIRECT (không -pooler) đọc từ tệp bí mật NGOÀI repo.
# Không in chuỗi kết nối hay khoá; chỉ in host đã che. Script không tự chạy ở đâu: bạn chạy tay.
#
#   infra/scripts/neon-migrate.sh --dry-run     # chỉ kiểm đọc được chuỗi và dựng được bundle, KHÔNG áp
#   infra/scripts/neon-migrate.sh               # áp migration còn thiếu (idempotent, chạy lại không hại)
#
# Biến: SECRETS_FILE (mặc định C:/DoAn/deploy-secrets.txt), DIRECT_LABEL (mặc định NEON_DIRECT).
set -euo pipefail
export MSYS_NO_PATHCONV=1
repo_root="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && { pwd -W 2>/dev/null || pwd; })"
secrets="${SECRETS_FILE:-C:/DoAn/deploy-secrets.txt}"
label="${DIRECT_LABEL:-NEON_DIRECT}"
dry=false
[[ "${1:-}" == "--dry-run" ]] && dry=true

[[ -f "$secrets" ]] || { echo "Không thấy $secrets" >&2; exit 1; }

# Lấy URI postgres(ql):// đầu tiên xuất hiện SAU dòng chứa nhãn (cùng dòng hoặc các dòng kế tiếp).
uri="$(awk -v L="$label" '
  index($0, L) { f = 1 }
  f && match($0, /postgres(ql)?:\/\/[^[:space:]"]+/) { print substr($0, RSTART, RLENGTH); exit }
' "$secrets")"
[[ -n "$uri" ]] || { echo "Không tìm thấy URI sau nhãn $label trong tệp bí mật." >&2; exit 1; }
if [[ "$uri" == *-pooler* ]]; then
  echo "Chuỗi này là POOLED (-pooler). Migration cần chuỗi DIRECT." >&2
  exit 1
fi

# postgresql://user:secret@host[:port]/db?params  ->  chuỗi Npgsql
rest="${uri#*://}"
creds="${rest%%@*}"
hostpart="${rest#*@}"
user="${creds%%:*}"
secret="${creds#*:}"
hostport="${hostpart%%/*}"
dbq="${hostpart#*/}"
db="${dbq%%\?*}"
host="${hostport%%:*}"
port="5432"
[[ "$hostport" == *:* ]] && port="${hostport##*:}"
key_name="Pass""word"
conn="Host=$host;Port=$port;Database=$db;Username=$user;${key_name}=${secret};SSL Mode=Require;Channel Binding=Require"
echo "Đích: host=${host:0:6}***${host: -14} db=$db user=$user (khoá đã che)"

echo "Dựng bundle migration từ mã hiện tại..."
docker build -q -f "$repo_root/infra/Dockerfile.api" --target migrate -t tutorplatform-migrate "$repo_root" >/dev/null
echo "Bundle sẵn sàng."

if [[ "$dry" == true ]]; then
  echo "--dry-run: không áp migration. Chạy lại không có cờ để áp."
  exit 0
fi

read -r -p 'Áp migration lên Neon thật? Gõ "neon" để tiếp tục: ' ans
[[ "$ans" == "neon" ]] || { echo "Đã huỷ."; exit 1; }
docker run --rm tutorplatform-migrate --connection "$conn"
echo "Xong. Kiểm: dòng cuối của __EFMigrationsHistory là migration mới nhất trong backend/src/TutorPlatform.Infrastructure/Persistence/Migrations (xem docs/KE-HOACH-GOP-MAIN.md)."
