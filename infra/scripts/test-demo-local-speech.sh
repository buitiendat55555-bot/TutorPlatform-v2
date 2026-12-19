#!/usr/bin/env bash
# Kiểm tra chọn model Whisper của demo-local.sh (Đợt 16) — không cần Docker, không đọc bí mật.
#   bash infra/scripts/test-demo-local-speech.sh
# Luật: --fast KHÔNG ép base (demo dùng large-v3-turbo); chỉ --fast-speech mới dùng base;
#       thư mục có turbo được ưu tiên hơn thư mục chỉ có base.
set -euo pipefail
here="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
script="$here/demo-local.sh"
tmp="$(mktemp -d)"; trap 'rm -rf "$tmp"' EXIT
mkdir -p "$tmp/turbo" "$tmp/base"
touch "$tmp/turbo/ggml-base.bin" "$tmp/turbo/ggml-large-v3-turbo-q5_0.bin" "$tmp/base/ggml-base.bin"

fail=0
run() { # $1 = tên ca, $2 = ứng viên, $3 = model mong đợi, $4 = thư mục mong đợi, còn lại = cờ
  local name="$1" cands="$2" want_model="$3" want_dir="$4"; shift 4
  local out
  out="$(env -u WHISPER_MODELS_DIR -u APP_WHISPER_MODEL_FILE DEMO_WHISPER_CANDIDATES="$cands" \
        bash "$script" "$@" --print-speech)"
  local model dir
  model="$(sed -n 's/^APP_WHISPER_MODEL_FILE=//p' <<<"$out")"
  dir="$(sed -n 's/^APP_WHISPER_MODELS_DIR=//p' <<<"$out")"
  if [[ "$model" == "$want_model" && "$dir" == "$want_dir" ]]; then
    echo "PASS  $name"
  else
    echo "FAIL  $name: model=$model (muốn $want_model), dir=$dir (muốn $want_dir)"; fail=1
  fi
}

run "mặc định dùng turbo"                 "$tmp/turbo"             ggml-large-v3-turbo-q5_0.bin "$tmp/turbo"
run "--fast vẫn dùng turbo"              "$tmp/turbo"             ggml-large-v3-turbo-q5_0.bin "$tmp/turbo" --fast
run "--fast-speech dùng base"            "$tmp/turbo"             ggml-base.bin                "$tmp/turbo" --fast-speech
run "--fast --fast-speech dùng base"     "$tmp/turbo"             ggml-base.bin                "$tmp/turbo" --fast --fast-speech
run "ưu tiên thư mục có turbo"           "$tmp/base $tmp/turbo"   ggml-large-v3-turbo-q5_0.bin "$tmp/turbo" --fast
run "chưa tải turbo thì base"            "$tmp/base"              ggml-base.bin                "$tmp/base"
exit $fail
