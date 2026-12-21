#!/usr/bin/env bash
# Chạy test backend trong container .NET SDK (Linux), giống CI.
# Dùng khi máy dev chặn nạp DLL vừa build (Smart App Control / App Control for Business).
#
#   backend/scripts/test-in-docker.sh                                  # toàn bộ test trừ Category=AI
#   backend/scripts/test-in-docker.sh --filter "FullyQualifiedName~Migration"
#
# Tham số được truyền tiếp cho `dotnet test`; khi có --filter thì thay bộ lọc mặc định.
# Testcontainers trong container tạo container "anh em" qua /var/run/docker.sock của máy chủ và nối tới chúng
# qua host.docker.internal (Docker Desktop). Docker Engine trên Linux: đặt TESTCONTAINERS_HOST_OVERRIDE
# thành IP bridge (vd. 172.17.0.1) trước khi chạy.
set -euo pipefail

repo_root="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
image="${DOTNET_SDK_IMAGE:-mcr.microsoft.com/dotnet/sdk:10.0}"
host_override="${TESTCONTAINERS_HOST_OVERRIDE:-host.docker.internal}"

has_filter=false
for arg in "$@"; do
  if [[ "$arg" == "--filter" || "$arg" == --filter=* ]]; then
    has_filter=true
  fi
done
test_args=("$@")
if [[ "$has_filter" == false ]]; then
  test_args+=(--filter "Category!=AI")
fi

# Đưa tham số vào lệnh bash trong container mà vẫn giữ nguyên dấu cách/ngoặc.
quoted_args="$(printf '%q ' "${test_args[@]}")"

# Git Bash trên Windows: tắt đổi đường dẫn kiểu POSIX -> Windows cho tham số docker.
export MSYS_NO_PATHCONV=1

# Mã nguồn đưa vào container qua stdin (tar), không bind mount thư mục repo: Docker Desktop đôi khi lỗi mount ổ C
# ("mkdir /run/desktop/mnt/host/c: file exists").
tar -C "$repo_root" --exclude='*/bin' --exclude='*/obj' --exclude='ai/models' \
  -cf - backend ai .config global.json .editorconfig |
docker run --rm -i \
  -v /var/run/docker.sock:/var/run/docker.sock \
  -v tutorplatform-nuget:/root/.nuget/packages \
  --add-host host.docker.internal:host-gateway \
  -e TESTCONTAINERS_HOST_OVERRIDE="$host_override" \
  -e DOTNET_NOLOGO=true \
  -e DOTNET_CLI_TELEMETRY_OPTOUT=true \
  "$image" \
  bash -c "set -euo pipefail
    mkdir /w && tar -xf - -C /w
    cd /w
    dotnet tool restore
    dotnet test backend/TutorPlatform.slnx $quoted_args"
