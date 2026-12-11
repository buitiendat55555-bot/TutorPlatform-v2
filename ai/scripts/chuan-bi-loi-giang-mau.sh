#!/usr/bin/env bash
# Chuẩn bị "lời giảng mẫu" cho demo ghi lời giảng trên máy ảo Android (Đợt 10).
#
#   ai/scripts/chuan-bi-loi-giang-mau.sh duong-dan/ban-ghi.m4a
#
# Đầu vào: bản ghi GIỌNG NGƯỜI THẬT đọc một đoạn giảng 60–120 giây (ghi bằng điện thoại/laptop, định dạng bất kỳ ffmpeg
# đọc được). Đầu ra: WAV PCM 16-bit 16 kHz mono ở ai/samples/loi-giang-mau.wav và bản sao trong
# mobile/assets/demo/loi-giang-mau.wav (đóng gói vào APK ở lần build sau ⇒ gia sư thấy nút "Dùng lời giảng mẫu").
# Dùng ffmpeg trên máy nếu có, không thì ffmpeg trong Docker (image linuxserver/ffmpeg, tải lần đầu).
set -euo pipefail

if [[ $# -ne 1 || ! -f "$1" ]]; then
  echo "Cách dùng: $0 <tệp ghi âm>" >&2
  exit 2
fi

repo_root="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
input_dir="$(cd "$(dirname "$1")" && pwd)"
input_name="$(basename "$1")"
out="$repo_root/ai/samples/loi-giang-mau.wav"
mkdir -p "$repo_root/ai/samples" "$repo_root/mobile/assets/demo"

# -ac 1 -ar 16000 -sample_fmt s16: đúng định dạng backend nhận (WavHeader), cắt tối đa 120 giây.
args=(-y -hide_banner -loglevel error -t 120 -ac 1 -ar 16000 -sample_fmt s16 -map_metadata -1)
if command -v ffmpeg >/dev/null 2>&1; then
  ffmpeg -i "$input_dir/$input_name" "${args[@]}" "$out"
else
  docker run --rm -v "$input_dir:/in:ro" -v "$repo_root/ai/samples:/out" linuxserver/ffmpeg \
    -i "/in/$input_name" "${args[@]}" /out/loi-giang-mau.wav
fi

cp "$out" "$repo_root/mobile/assets/demo/loi-giang-mau.wav"
bytes=$(wc -c < "$out")
echo "Đã tạo $out (~$(( (bytes - 44) / 32000 )) giây) và chép vào mobile/assets/demo/."
echo "Build lại APK (mobile/scripts/build-release-apk.sh) để gia sư có nút \"Dùng lời giảng mẫu\"."
