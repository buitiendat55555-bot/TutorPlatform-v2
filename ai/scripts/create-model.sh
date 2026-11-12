#!/usr/bin/env bash
# Tạo model tuỳ biến "tutorplatform-qwen" từ ai/Modelfile (tuỳ chọn; không bắt buộc để chạy trợ giảng).
#   ai/scripts/create-model.sh            # dùng FROM trong Modelfile (qwen2.5:7b-instruct)
#   BASE_MODEL=qwen2.5:3b-instruct ai/scripts/create-model.sh   # máy yếu: đổi model nền
# Cần model nền đã tải (ai/scripts/pull-models.sh) và ollama CLI trong PATH.
set -euo pipefail

root="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
name="${MODEL_NAME:-tutorplatform-qwen}"
modelfile="$root/ai/Modelfile"

if ! command -v ollama >/dev/null 2>&1; then
  echo "Không tìm thấy 'ollama' trong PATH." >&2
  exit 1
fi

if [[ -n "${BASE_MODEL:-}" ]]; then
  tmp="$(mktemp)"
  trap 'rm -f "$tmp"' EXIT
  sed "s#^FROM .*#FROM ${BASE_MODEL}#" "$modelfile" >"$tmp"
  modelfile="$tmp"
fi

echo "==> Tạo model $name từ $modelfile"
ollama create "$name" -f "$modelfile"
echo "Xong. Dùng: AI__ChatModel=$name"
