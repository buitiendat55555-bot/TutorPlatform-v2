#!/usr/bin/env bash
# Tải model Whisper (ggml) cho chuyển giọng nói thành chữ cục bộ vào ai/models/ (đã gitignore).
# Nguồn: kho whisper.cpp trên Hugging Face (ggerganov/whisper.cpp); model VAD Silero từ ggml-org/whisper-vad. Kiểm SHA-256
# trước khi đổi tên thành tệp dùng được; sai mã băm thì xoá tệp tạm và thoát lỗi. Tải lại được (tiếp tục nếu đứt giữa chừng).
#
# Cách dùng: ai/scripts/pull-whisper.sh [--small | --medium | --large-v3-turbo] [--vad] [--help]
#   (mặc định)        ggml-base.bin                ~141 MiB, nhanh, dùng cho demo nhanh (--fast)
#   --small           ggml-small.bin               ~465 MiB, chính xác hơn base, chậm hơn
#   --medium          ggml-medium-q5_0.bin         ~514 MiB, lượng tử q5_0
#   --large-v3-turbo  ggml-large-v3-turbo-q5_0.bin ~547 MiB, chính xác nhất cho tiếng Việt, chậm nhất (Đợt 15)
#   --vad             thêm ggml-silero-v6.2.0.bin  ~0,8 MiB, lọc đoạn không có tiếng người trước khi chép (Đợt 15)
# Đánh đổi tốc độ/chất lượng đo ở docs/BAO-CAO-DOT-15.md. Có thể kết hợp, ví dụ: --large-v3-turbo --vad.
set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
MODELS_DIR="$SCRIPT_DIR/../models"
WHISPER_URL="https://huggingface.co/ggerganov/whisper.cpp/resolve/main"
VAD_URL="https://huggingface.co/ggml-org/whisper-vad/resolve/main"

model="base"
want_vad=false
for arg in "$@"; do
  case "$arg" in
    --small) model="small" ;;
    --medium) model="medium" ;;
    --large-v3-turbo) model="large-v3-turbo" ;;
    --vad) want_vad=true ;;
    -h|--help)
      sed -n '2,13p' "${BASH_SOURCE[0]}" | sed 's/^# \{0,1\}//'
      exit 0
      ;;
    *) echo "Tham số không hợp lệ: $arg (dùng --small, --medium, --large-v3-turbo, --vad hoặc --help)" >&2; exit 2 ;;
  esac
done

hash_of() {
  if command -v sha256sum >/dev/null 2>&1; then sha256sum "$1" | cut -d' ' -f1; else shasum -a 256 "$1" | cut -d' ' -f1; fi
}

# pull <tên tệp> <sha256> <kích thước byte> <url gốc>
pull() {
  local name="$1" sha256="$2" size="$3" base_url="$4"
  local target="$MODELS_DIR/$name"
  local part="$target.part"
  if [[ -f "$target" && "$(hash_of "$target")" == "$sha256" ]]; then
    echo "$name đã có và đúng mã băm, bỏ qua."
    return 0
  fi

  echo "Đang tải $name (~$((size / 1024 / 1024)) MiB) từ Hugging Face vào $MODELS_DIR ..."
  curl --fail --location --retry 3 --continue-at - --output "$part" "$base_url/$name"

  local actual
  actual="$(hash_of "$part")"
  if [[ "$actual" != "$sha256" ]]; then
    rm -f "$part"
    echo "SAI mã SHA-256 cho $name: nhận $actual, cần $sha256. Đã xoá tệp tạm." >&2
    exit 1
  fi

  mv -f "$part" "$target"
  echo "Xong: $target (SHA-256 khớp)."
}

mkdir -p "$MODELS_DIR"
case "$model" in
  base) pull ggml-base.bin 60ed5bc3dd14eea856493d334349b405782ddcaf0028d4b5df4088345fba2efe 147951465 "$WHISPER_URL" ;;
  small) pull ggml-small.bin 1be3a9b2063867b937e64e2ec7483364a79917e157fa98c5d94b5c1fffea987b 487601967 "$WHISPER_URL" ;;
  medium) pull ggml-medium-q5_0.bin 19fea4b380c3a618ec4723c3eef2eb785ffba0d0538cf43f8f235e7b3b34220f 539212467 "$WHISPER_URL" ;;
  large-v3-turbo)
    pull ggml-large-v3-turbo-q5_0.bin 394221709cd5ad1f40c46e6031ca61bce88931e6e088c188294c6d5a55ffa7e2 574041195 "$WHISPER_URL"
    ;;
esac
if [[ "$want_vad" == true ]]; then
  pull ggml-silero-v6.2.0.bin 2aa269b785eeb53a82983a20501ddf7c1d9c48e33ab63a41391ac6c9f7fb6987 885098 "$VAD_URL"
fi
echo "Đặt AI__Speech__ModelPath (và AI__Speech__VadModelPath) nếu để model ở nơi khác."
