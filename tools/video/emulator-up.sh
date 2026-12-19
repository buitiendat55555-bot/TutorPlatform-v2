#!/usr/bin/env bash
# Đợt 19: dựng máy ảo để quay video — MỘT máy ảo, HAI màn hình (máy dev 16 GB không đủ RAM cho hai máy ảo; ảnh
# hệ thống API 37 luôn chạy 4 GB RAM khách dù -memory 2048).
#   - màn hình chính (0): tác tử học viên  vn.edu.tutorplatform.va
#   - màn hình phụ  1080x2400: tác tử gia sư vn.edu.tutorplatform.vb
#
#   tools/video/emulator-up.sh [--no-boot]
#
# Cần: tools/video/build-agent-apk.sh, tools/video/tts.mjs (tạo out/media/*.wav) đã chạy.
set -euo pipefail
here="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
repo="$(cd "$here/../.." && pwd)"
sdk="${LOCALAPPDATA}/Android/Sdk"
adb="$sdk/platform-tools/adb.exe"
serial="emulator-5554"
avd="${VIDEO_AVD:-GiaSuViet}"
export MSYS_NO_PATHCONV=1

if [[ "${1:-}" != "--no-boot" ]]; then
  # -no-snapshot-load: khởi động nguội. -no-window: không vẽ cửa sổ (đỡ RAM), vẫn quay được bằng screenrecord.
  nohup "$sdk/emulator/emulator.exe" -avd "$avd" -read-only -no-snapshot-load -port 5554 -memory 2048 \
    -gpu swiftshader_indirect -no-audio -no-boot-anim -no-window -camera-front emulated -camera-back none \
    >"$here/out/emulator.log" 2>&1 &
  for _ in $(seq 1 90); do
    [[ "$("$adb" -s $serial shell getprop sys.boot_completed 2>/dev/null | tr -d '\r')" == "1" ]] && break
    sleep 5
  done
  sleep 15
fi

"$adb" -s $serial emu multidisplay add 1 1080 2400 420 0 >/dev/null
sleep 3
# Không để hộp "... isn't responding" (máy ảo quá tải) lọt vào khung hình.
"$adb" -s $serial shell settings put global hide_error_dialogs 1
"$adb" -s $serial shell settings put global window_animation_scale 0.5
"$adb" -s $serial shell settings put global transition_animation_scale 0.5
# Đồng hồ, pin, sóng trên thanh trạng thái gọn gàng (chế độ demo của SystemUI).
"$adb" -s $serial shell settings put global sysui_demo_allowed 1
"$adb" -s $serial shell am broadcast -a com.android.systemui.demo -e command enter >/dev/null
"$adb" -s $serial shell am broadcast -a com.android.systemui.demo -e command battery -e level 100 -e plugged false >/dev/null
"$adb" -s $serial shell am broadcast -a com.android.systemui.demo -e command network -e wifi show -e level 4 >/dev/null
"$adb" -s $serial shell am broadcast -a com.android.systemui.demo -e command notifications -e visible false >/dev/null

display_b="$("$adb" -s $serial shell dumpsys display | tr -d '\r' | grep -oE 'mDisplayId=[0-9]+' | sort -u | grep -v 'mDisplayId=0$' | head -1 | cut -d= -f2)"
echo "Màn hình phụ: $display_b"

"$adb" -s $serial push "$(cygpath -w "$here/out/media/loi-giang.wav")" /data/local/tmp/loi-giang.wav >/dev/null
"$adb" -s $serial push "$(cygpath -w "$here/out/media/cau-hoi.wav")" /data/local/tmp/cau-hoi.wav >/dev/null
"$adb" -s $serial push "$(cygpath -w "$repo/ai/samples/homework/phuong-trinh-bac-hai.jpg")" /data/local/tmp/bai-tap.jpg >/dev/null
"$adb" -s $serial shell chmod 644 /data/local/tmp/loi-giang.wav /data/local/tmp/cau-hoi.wav /data/local/tmp/bai-tap.jpg
for v in va vb; do
  pkg="vn.edu.tutorplatform.$v"
  "$adb" -s $serial install -r -g "$(cygpath -w "$here/out/agent-$v.apk")" >/dev/null
  # Báo thức chính xác cho chuông giải lao (không thì app hiện thẻ cảnh báo che đồng hồ).
  "$adb" -s $serial shell appops set "$pkg" SCHEDULE_EXACT_ALARM allow
  "$adb" -s $serial shell appops set "$pkg" USE_FULL_SCREEN_INTENT allow
  for p in CAMERA RECORD_AUDIO POST_NOTIFICATIONS; do
    "$adb" -s $serial shell pm grant "$pkg" "android.permission.$p" >/dev/null 2>&1 || true
  done
  # Tệp mẫu vào bộ nhớ TRONG của app bằng run-as (bản debug): tệp adb đặt ở /sdcard/Android/data/<pkg> thuộc
  # người dùng shell nên app không đọc được.
  "$adb" -s $serial shell run-as "$pkg" sh -c "'mkdir -p files/video && cp /data/local/tmp/loi-giang.wav /data/local/tmp/cau-hoi.wav /data/local/tmp/bai-tap.jpg files/video/'"
done
"$adb" -s $serial reverse tcp:7777 tcp:7777 >/dev/null

"$adb" -s $serial shell am start --display 0 -n vn.edu.tutorplatform.va/vn.edu.tutorplatform.MainActivity >/dev/null
"$adb" -s $serial shell am start --display "$display_b" -n vn.edu.tutorplatform.vb/vn.edu.tutorplatform.MainActivity >/dev/null
echo "Đã mở tác tử: học viên (màn 0), gia sư (màn $display_b)."
