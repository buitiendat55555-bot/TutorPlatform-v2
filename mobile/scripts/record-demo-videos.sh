#!/usr/bin/env bash
# Đợt 18: quay video dự phòng cho buổi bảo vệ — chạy kịch bản demo tự động (demo-e2e.sh) trên máy ảo và quay màn
# hình bằng `adb screenrecord`, mỗi LUỒNG một tệp (mốc "▶ KỊCH BẢN: …" của integration_test/demo_flow_test.dart).
#
#   mobile/scripts/record-demo-videos.sh [--out C:/DoAn/demo-du-phong] [--device emulator-5554] [--api http://10.0.2.2:5081]
#
# Cần trước: máy ảo đang chạy, stack demo vừa reset (infra/scripts/demo-local.sh --reset --fast).
# - KHÔNG quay lúc đăng nhập: bước "Đăng nhập …" dừng quay, nên mật khẩu (dù đã che) không lên video.
# - screenrecord tối đa 180 s một tệp; luồng dài hơn được tách "-phan2", "-phan3"…
# - Mật khẩu demo chỉ đi qua demo-e2e.sh (đọc tệp env trong subshell, không in).
set -euo pipefail

out="C:/DoAn/demo-du-phong"; device=""; api="http://10.0.2.2:5081"
while [[ $# -gt 0 ]]; do
  case "$1" in
    --out) out="$2"; shift 2 ;;
    --device) device="$2"; shift 2 ;;
    --api) api="$2"; shift 2 ;;
    *) echo "Tham số lạ: $1" >&2; exit 2 ;;
  esac
done

cd "$(dirname "${BASH_SOURCE[0]}")/.."
adb="${ADB:-adb}"
command -v "$adb" >/dev/null 2>&1 || adb="${LOCALAPPDATA:-}/Android/Sdk/platform-tools/adb.exe"
[[ -n "$device" ]] || device="$("$adb" devices | awk 'NR>1 && $2=="device" {print $1; exit}')"
[[ -n "$device" ]] || { echo "Không thấy máy ảo (adb devices)." >&2; exit 1; }
mkdir -p "$out"
export MSYS_NO_PATHCONV=1
log="$out/demo-run.log"

# Mốc bước → tên luồng (tệp video). Bước không có trong bảng thì giữ luồng đang quay.
flow_of() {
  case "$1" in
    "1. "*|"2. "*|"3. "*) echo "01-hoc-vien-tim-gia-su-bang-AI-va-dat-lich" ;;
    "4. "*) echo "02-hoc-vien-vao-lop-1-1-tha-cam-xuc-hoi-dap-an-danh" ;;
    "5. "*|"6. "*) echo "03-tro-giang-AI-va-chup-bai-goi-y-tung-buoc" ;;
    "7. "*|"8. "*) echo "04-bai-on-tu-buoi-hoc-va-hoc-tap-trung" ;;
    "9. "*|"10. "*|"10b. "*|"11. "*) echo "05-gia-su-lop-nhom-bang-trang-dong-ho-giai-lao" ;;
    "12. "*|"12b. "*) echo "06-gia-su-kiem-tra-nhanh-kieu-Kahoot-va-hoi-dap" ;;
    "Đăng nhập"*|"Đăng xuất"*) echo "-" ;;   # dừng quay (không quay màn đăng nhập)
    *) echo "" ;;
  esac
}

current=""; part=0; rec_pid=""; loop_pid=""
remote_prefix="/sdcard/demo-du-phong"
"$adb" -s "$device" shell mkdir -p "$remote_prefix" </dev/null >/dev/null

stop_rec() {
  if [[ -n "$loop_pid" ]]; then
    kill "$loop_pid" 2>/dev/null || true
    wait "$loop_pid" 2>/dev/null || true
    loop_pid=""
  fi
  # Ngắt screenrecord bằng SIGINT để tệp mp4 được đóng đúng.
  "$adb" -s "$device" shell pkill -INT screenrecord </dev/null >/dev/null 2>&1 || true
  sleep 2
  current=""
}

start_rec() {
  local name="$1"
  current="$name"
  (
    p=1
    while true; do
      suffix=""; [[ $p -gt 1 ]] && suffix="-phan$p"
      "$adb" -s "$device" shell screenrecord --time-limit 180 --bit-rate 6000000 \
        "$remote_prefix/$name$suffix.mp4" </dev/null >/dev/null 2>&1 || true
      p=$((p + 1))
    done
  ) &
  loop_pid=$!
}

cleanup() { stop_rec; }
trap cleanup EXIT

echo "Quay video vào $out (log: $log)…"
set +e
# Vòng đọc chạy ở tiến trình chính (process substitution) để biến current/loop_pid còn giữ sau vòng lặp.
# Mọi lệnh adb trong vòng phải có </dev/null: `adb shell` đọc stdin và sẽ nuốt mất các mốc bước của kịch bản
# (lần quay đầu chỉ ra luồng 01 vì lỗi này).
status_file="$(mktemp)"
while IFS= read -r line; do
  printf "%s\n" "$line"
  case "$line" in
    *"▶ KỊCH BẢN: "*)
      step="${line#*▶ KỊCH BẢN: }"
      step="${step#"${step%%[![:space:]]*}"}"
      flow="$(flow_of "$step")"
      if [[ "$flow" == "-" ]]; then
        [[ -n "$current" ]] && stop_rec
      elif [[ -n "$flow" && "$flow" != "$current" ]]; then
        [[ -n "$current" ]] && stop_rec
        echo "● Quay: $flow"
        start_rec "$flow"
      fi
      ;;
  esac
done < <(
  bash scripts/demo-e2e.sh --device "$device" --api "$api" 2>&1 | tee "$log"
  echo "${PIPESTATUS[0]}" > "$status_file"
)
status="$(cat "$status_file" 2>/dev/null || echo 1)"
rm -f "$status_file"
set -e
stop_rec

"$adb" -s "$device" pull "$remote_prefix/." "$out/" </dev/null >/dev/null
"$adb" -s "$device" shell rm -rf "$remote_prefix" </dev/null >/dev/null
echo "Kịch bản kết thúc với mã $status. Video:"
ls -la "$out"/*.mp4 2>/dev/null || echo "(không có video)"
exit "$status"
