#!/usr/bin/env bash
# Đợt 19: build APK "tác tử quay video" (mobile/integration_test/video_agent_test.dart) cho máy ảo.
# Bản debug: chỉ bản debug cho phép HTTP tới API demo (10.0.2.2:5081) và bộ đạo diễn (127.0.0.1:7777, adb reverse).
#
#   tools/video/build-agent-apk.sh      → tools/video/out/agent-va.apk (học viên), agent-vb.apk (gia sư)
#
# Hai bản khác hậu tố package (TP_APP_ID_SUFFIX, chỉ bản debug) để chạy song song trên hai màn hình của CÙNG một máy ảo
# (máy dev 16 GB không đủ RAM cho hai máy ảo). Build tuần tự, không song song.
#
# Mật khẩu demo đọc từ tệp env cục bộ trong subshell (như mobile/scripts/demo-e2e.sh), đi thẳng vào --dart-define,
# KHÔNG in ra. APK chứa mật khẩu demo nên chỉ nằm trong tools/video/out (đã gitignore) và chỉ cài lên máy ảo.
set -euo pipefail
here="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
repo="$(cd "$here/../.." && pwd)"
env_file="${DEMO_ENV_FILE:-C:/DoAn/keys/demo-local.env}"
api="${VIDEO_API:-http://10.0.2.2:5081}"
[[ -f "$env_file" ]] || { echo "Không thấy tệp mật khẩu demo: $env_file" >&2; exit 1; }
mkdir -p "$here/out"
cd "$repo/mobile"
(
  set +x
  set -a
  # shellcheck disable=SC1090
  . "$env_file" >/dev/null 2>&1
  set +a
  : "${APP_DEMO_PASSWORD:?Tệp env không có APP_DEMO_PASSWORD}"
  for suffix in va vb; do
    TP_APP_ID_SUFFIX=".$suffix" flutter build apk --debug --target-platform android-x64 \
      -t integration_test/video_agent_test.dart \
      --dart-define="API_BASE_URL=${api}" \
      --dart-define="DEMO_PASSWORD=${APP_DEMO_PASSWORD}" \
      --dart-define="VIDEO_DIRECTOR=http://127.0.0.1:7777" >/dev/null
    cp build/app/outputs/flutter-apk/app-debug.apk "$here/out/agent-$suffix.apk"
  done
)
# Dừng Gradle daemon để trả RAM cho máy ảo (máy dev 16 GB).
(cd android && ./gradlew --stop >/dev/null 2>&1 || true)
echo "Đã build: tools/video/out/agent-va.apk, agent-vb.apk"
