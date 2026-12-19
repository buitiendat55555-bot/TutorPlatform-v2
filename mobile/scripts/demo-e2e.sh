#!/usr/bin/env bash
# Chạy tự động kịch bản demo hội đồng trên máy ảo Android (integration_test).
#
#   mobile/scripts/demo-e2e.sh [--device emulator-5554] [--api http://10.0.2.2:5081]
#                                [--target integration_test/perf_test.dart] [--profile]
#
# --target: chạy test khác (vd. đo hiệu năng, Đợt 14). --profile: chạy bằng
# `flutter drive --profile` (số đo khung hình sát bản phát hành hơn debug).
#
# Cần trước: máy ảo đang chạy, stack demo local đang chạy và mới reset để phòng
# học đang mở:  infra/scripts/demo-local.sh --reset --start-in 16 [--fast]
#
# Mật khẩu demo đọc từ tệp env cục bộ (mặc định C:/DoAn/keys/demo-local.env,
# đổi bằng DEMO_ENV_FILE), chỉ truyền vào test lúc chạy; KHÔNG in, KHÔNG ghi log.
# Chi tiết: docs/KIEM-THU-DEMO-E2E.md
set -euo pipefail

device=""
api="http://10.0.2.2:5081"
health="http://localhost:5081/health"
target="integration_test/demo_flow_test.dart"
profile=0
while [[ $# -gt 0 ]]; do
  case "$1" in
    --device) device="$2"; shift 2 ;;
    --api) api="$2"; shift 2 ;;
    --health) health="$2"; shift 2 ;;
    --target) target="$2"; shift 2 ;;
    --profile) profile=1; shift ;;
    *) echo "Tham số lạ: $1" >&2; exit 2 ;;
  esac
done

cd "$(dirname "${BASH_SOURCE[0]}")/.."
env_file="${DEMO_ENV_FILE:-C:/DoAn/keys/demo-local.env}"
adb="${ADB:-adb}"
if ! command -v "$adb" >/dev/null 2>&1; then
  adb="${LOCALAPPDATA:-}/Android/Sdk/platform-tools/adb.exe"
fi
pkg="vn.edu.tutorplatform"

if ! curl -fsS "$health" >/dev/null 2>&1; then
  echo "API demo chưa chạy ($health). Chạy: infra/scripts/demo-local.sh --reset --start-in 16" >&2
  echo "(Stack chạy với --lan thì dùng: --api http://<IP LAN>:5081 --health http://<IP LAN>:5081/health)" >&2
  exit 1
fi
if [[ ! -f "$env_file" ]]; then
  echo "Không thấy tệp mật khẩu demo: $env_file (đặt DEMO_ENV_FILE)." >&2
  exit 1
fi
if [[ -z "$device" ]]; then
  device="$("$adb" devices | awk 'NR>1 && $2=="device" {print $1; exit}')"
fi
if [[ -z "$device" ]]; then
  echo "Không thấy máy ảo/thiết bị Android nào (adb devices)." >&2
  exit 1
fi

# Phòng học cần camera + micro, đồng hồ giải lao cần thông báo. Hộp thoại quyền
# là của hệ điều hành (integration_test không bấm được) ⇒ cấp sẵn bằng adb, cả
# sau khi flutter cài APK mới.
grant() {
  for p in CAMERA RECORD_AUDIO POST_NOTIFICATIONS; do
    "$adb" -s "$device" shell pm grant "$pkg" "android.permission.$p" >/dev/null 2>&1 || true
  done
}
grant
( for _ in $(seq 1 120); do grant; sleep 2; done ) &
granter=$!
trap 'kill $granter 2>/dev/null || true' EXIT

echo "Chạy kịch bản demo trên $device (API $api)…"
# Mật khẩu chỉ nằm trong subshell này, đi thẳng vào --dart-define.
(
  set +x
  set -a
  # shellcheck disable=SC1090
  . "$env_file" >/dev/null 2>&1
  set +a
  : "${APP_DEMO_PASSWORD:?Tệp env không có APP_DEMO_PASSWORD}"
  extra=()
  if [[ -n "${DEMO_AI_TIMEOUT_SECONDS:-}" ]]; then
    extra+=(--dart-define="DEMO_AI_TIMEOUT_SECONDS=${DEMO_AI_TIMEOUT_SECONDS}")
  fi
  if [[ $profile -eq 1 ]]; then
    exec flutter drive --profile \
      --driver=test_driver/integration_test.dart \
      --target="$target" \
      -d "$device" \
      --dart-define="API_BASE_URL=${api}" \
      --dart-define="DEMO_PASSWORD=${APP_DEMO_PASSWORD}" \
      "${extra[@]}"
  fi
  exec flutter test "$target" \
    -d "$device" \
    --dart-define="API_BASE_URL=${api}" \
    --dart-define="DEMO_PASSWORD=${APP_DEMO_PASSWORD}" \
    "${extra[@]}"
)
