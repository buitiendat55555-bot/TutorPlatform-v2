#!/usr/bin/env bash
# Đợt 17: chụp MỌI màn app thật trên máy ảo, sáng + tối (integration_test/screenshot_tour_test.dart).
#
#   mobile/scripts/screenshot-tour.sh [--out docs/screenshots/dot-17/may-ao] [--device emulator-5554]
#                                     [--api http://10.0.2.2:5081] [--only hs-01] [--themes "sang toi"]
#
# Cần: máy ảo đang chạy, stack demo local (infra/scripts/demo-local.sh). Mật khẩu demo đọc từ
# DEMO_ENV_FILE (mặc định C:/DoAn/keys/demo-local.env) trong subshell, chỉ đi vào --dart-define, không in.
# Test in "📸 SHOT <tên>"; script chụp bằng adb exec-out screencap → <out>/<tên>-<sang|toi>.png.
set -euo pipefail

cd "$(dirname "${BASH_SOURCE[0]}")/.."
out="../docs/screenshots/dot-17/may-ao"; device=""; api="http://10.0.2.2:5081"; only=""; themes="sang toi"
while [[ $# -gt 0 ]]; do
  case "$1" in
    --out) out="$2"; shift 2 ;;
    --device) device="$2"; shift 2 ;;
    --api) api="$2"; shift 2 ;;
    --only) only="$2"; shift 2 ;;
    --themes) themes="$2"; shift 2 ;;
    *) echo "Tham số lạ: $1" >&2; exit 2 ;;
  esac
done
env_file="${DEMO_ENV_FILE:-C:/DoAn/keys/demo-local.env}"
adb="${ADB:-adb}"
command -v "$adb" >/dev/null 2>&1 || adb="${LOCALAPPDATA:-}/Android/Sdk/platform-tools/adb.exe"
[[ -n "$device" ]] || device="$("$adb" devices | awk 'NR>1 && $2=="device" {print $1; exit}')"
[[ -n "$device" ]] || { echo "Không thấy máy ảo (adb devices)." >&2; exit 1; }
[[ -f "$env_file" ]] || { echo "Không thấy $env_file" >&2; exit 1; }
mkdir -p "$out"
export MSYS_NO_PATHCONV=1

for theme in $themes; do
  if [[ "$theme" == toi ]]; then "$adb" -s "$device" shell cmd uimode night yes >/dev/null
  else "$adb" -s "$device" shell cmd uimode night no >/dev/null; fi
  echo "== Lượt $theme"
  (
    set +x; set -a; . "$env_file" >/dev/null 2>&1; set +a
    : "${APP_DEMO_PASSWORD:?Tệp env không có APP_DEMO_PASSWORD}"
    flutter test integration_test/screenshot_tour_test.dart -d "$device" \
      --dart-define="API_BASE_URL=${api}" \
      --dart-define="DEMO_PASSWORD=${APP_DEMO_PASSWORD}" \
      --dart-define="TOUR_ONLY=${only}" 2>&1
  ) | while IFS= read -r line; do
    case "$line" in
      *"📸 SHOT "*)
        name="${line##*📸 SHOT }"; name="${name//[^a-z0-9-]/}"
        "$adb" -s "$device" exec-out screencap -p > "$out/$name-$theme.png" && echo "  chụp $name-$theme.png" ;;
      *"⚠ TOUR"*|*"▶ KỊCH BẢN"*|*"All tests passed"*|*"Some tests failed"*|*"EXCEPTION"*|*"Hết "*) echo "$line" ;;
    esac
  done
done
"$adb" -s "$device" shell cmd uimode night no >/dev/null
echo "Xong: $(ls "$out" | wc -l) ảnh ở $out"
