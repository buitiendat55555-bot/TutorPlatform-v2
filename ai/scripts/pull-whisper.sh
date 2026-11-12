#!/usr/bin/env bash
# Tải model Whisper (ggml) cho chuyển giọng nói thành chữ cục bộ vào ai/models/ (đã gitignore).
# Nguồn chính thức: kho whisper.cpp trên Hugging Face (ggerganov/whisper.cpp). Kiểm SHA-256 trước khi đổi tên thành tệp dùng được;
# sai mã băm thì xoá tệp tạm và thoát lỗi. Tải lại được (tiếp tục nếu đứt giữa chừng).
#
# Cách dùng: ai/scripts/pull-whisper.sh [--small] [--help]
#   (mặc định) ggml-base.bin  ~142 MiB, nhanh, tiếng Việt chấp nhận được
#   --small    ggml-small.bin ~465 MiB, chính xác hơn, chậm hơn
set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
MODELS_DIR="$SCRIPT_DIR/../models"
BASE_URL="https://huggingface.co/ggerganov/whisper.cpp/resolve/main"

name="ggml-base.bin"
sha256="60ed5bc3dd14eea856493d334349b405782ddcaf0028d4b5df4088345fba2efe"
size=147951465

case "${1:-}" in
  --small)
    name="ggml-small.bin"
    sha256="1be3a9b2063867b937e64e2ec7483364a79917e157fa98c5d94b5c1fffea987b"
    size=487601967
    ;;
  -h|--help)
    sed -n '2,9p' "${BASH_SOURCE[0]}" | sed 's/^# \{0,1\}//'
    exit 0
    ;;
  "") ;;
  *) echo "Tham số không hợp lệ: $1 (dùng --small hoặc --help)" >&2; exit 2 ;;
esac

hash_of() {
  if command -v sha256sum >/dev/null 2>&1; then sha256sum "$1" | cut -d' ' -f1; else shasum -a 256 "$1" | cut -d' ' -f1; fi
}

mkdir -p "$MODELS_DIR"
target="$MODELS_DIR/$name"
part="$target.part"

if [[ -f "$target" && "$(hash_of "$target")" == "$sha256" ]]; then
  echo "$name đã có và đúng mã băm, bỏ qua."
  exit 0
fi

echo "Đang tải $name (~$((size / 1024 / 1024)) MiB) từ Hugging Face vào $MODELS_DIR ..."
curl --fail --location --retry 3 --continue-at - --output "$part" "$BASE_URL/$name"

actual="$(hash_of "$part")"
if [[ "$actual" != "$sha256" ]]; then
  rm -f "$part"
  echo "SAI mã SHA-256 cho $name: nhận $actual, cần $sha256. Đã xoá tệp tạm." >&2
  exit 1
fi

mv -f "$part" "$target"
echo "Xong: $target (SHA-256 khớp). Đặt AI__Speech__ModelPath nếu để ở nơi khác."
