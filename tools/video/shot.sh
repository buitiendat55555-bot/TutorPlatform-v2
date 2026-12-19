#!/usr/bin/env bash
# Chụp hai màn hình của máy ảo quay video, ghép gia sư (B) | học viên (A) → tools/video/out/shot.png (xem nhanh khi thăm dò).
set -euo pipefail
unset MSYS_NO_PATHCONV
export PATH="$LOCALAPPDATA/Microsoft/WinGet/Links:$PATH"
here="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
adb="${LOCALAPPDATA}/Android/Sdk/platform-tools/adb.exe"
ids=($("$adb" -s emulator-5554 shell dumpsys SurfaceFlinger --display-id | tr -d '\r' | grep -oE '^Display [0-9]+' | cut -d' ' -f2))
"$adb" -s emulator-5554 exec-out screencap -p -d "${ids[0]}" >"$here/out/shotA.png"
"$adb" -s emulator-5554 exec-out screencap -p -d "${ids[1]}" >"$here/out/shotB.png"
ffmpeg -v error -y -i "$here/out/shotB.png" -i "$here/out/shotA.png" \
  -filter_complex "[0]scale=432:-1[b];[1]scale=432:-1[a];[b][a]hstack" "$here/out/shot.png"
