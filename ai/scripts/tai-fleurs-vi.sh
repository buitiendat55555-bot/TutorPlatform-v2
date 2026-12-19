#!/usr/bin/env bash
# Tải một phần bộ FLEURS tiếng Việt (google/fleurs, giấy phép CC BY 4.0, giọng người thật đọc câu Wikipedia) để đo tỉ lệ lỗi
# từ (WER) của Whisper (Đợt 15). Lấy N câu đầu của tập dev (mặc định 20) vào ai/models/wer-audio/fleurs/ (đã gitignore, không
# commit âm thanh) kèm cases.jsonl {id, file, text}. Tệp nén ~205 MiB chỉ để tạm, xoá sau khi trích.
#
#   ai/scripts/tai-fleurs-vi.sh [N]
set -euo pipefail

count="${1:-20}"
repo_root="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
out="$repo_root/ai/models/wer-audio/fleurs"
base="https://huggingface.co/datasets/google/fleurs/resolve/main/data/vi_vn"
mkdir -p "$out"
tmp="$(mktemp -d)"
trap 'rm -rf "$tmp"' EXIT

curl --fail --location --retry 3 --silent --show-error --output "$tmp/dev.tsv" "$base/dev.tsv"
# Cột: id, tên tệp, câu gốc, câu chuẩn hoá (chữ thường, bỏ dấu câu), ...; một câu có thể có nhiều bản ghi — lấy bản đầu.
awk -F'\t' '!seen[$1]++ { print $2 "\t" $4 }' "$tmp/dev.tsv" | head -n "$count" > "$tmp/pick.tsv"
echo "Tải dev.tar.gz (~205 MiB) ..."
curl --fail --location --retry 3 --silent --show-error --output "$tmp/dev.tar.gz" "$base/audio/dev.tar.gz"
cut -f1 "$tmp/pick.tsv" | sed 's|^|dev/|' > "$tmp/names.txt"
tar -xzf "$tmp/dev.tar.gz" -C "$tmp" -T "$tmp/names.txt"

: > "$out/cases.jsonl"
i=0
while IFS=$'\t' read -r file text; do
  i=$((i + 1))
  mv -f "$tmp/dev/$file" "$out/$file"
  id="fleurs-$(printf '%02d' "$i")"
  text="${text//\\/\\\\}"; text="${text//\"/\\\"}"
  printf '{"id":"%s","file":"%s","text":"%s"}\n' "$id" "$file" "$text" >> "$out/cases.jsonl"
done < "$tmp/pick.tsv"
echo "Xong: $i câu ở $out"
