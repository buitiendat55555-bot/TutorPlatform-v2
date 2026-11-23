#!/usr/bin/env bash
# Build APK release ký bằng keystore NGOÀI repo (mặc định C:/DoAn/keys/release-signing.env).
# File env gồm 4 dòng: TP_KEYSTORE_FILE, TP_KEYSTORE_PASSWORD, TP_KEY_ALIAS, TP_KEY_PASSWORD.
# Script không in mật khẩu và không ghi gì vào repo.
#
#   API_BASE_URL=https://tutorplatform-api.onrender.com \
#   GOOGLE_SERVER_CLIENT_ID=<client id loại Web, tuỳ chọn> \
#   mobile/scripts/build-release-apk.sh [đường/dẫn/ra/file.apk]
set -euo pipefail

signing_env="${TP_SIGNING_ENV:-C:/DoAn/keys/release-signing.env}"
: "${API_BASE_URL:?Đặt API_BASE_URL (https://...) trước khi build}"
if [[ "$API_BASE_URL" != https://* ]]; then
  echo "API_BASE_URL phải bắt đầu bằng https:// (bản release bắt buộc HTTPS)." >&2
  exit 1
fi

if [[ ! -f "$signing_env" ]]; then
  echo "Không thấy $signing_env (xem docs/VIEC-CUA-TOI.md mục keystore)." >&2
  exit 1
fi
set -a
# shellcheck disable=SC1090
source "$signing_env"
set +a

defines=(--dart-define="API_BASE_URL=$API_BASE_URL")
if [[ -n "${GOOGLE_SERVER_CLIENT_ID:-}" ]]; then
  defines+=(--dart-define="GOOGLE_SERVER_CLIENT_ID=$GOOGLE_SERVER_CLIENT_ID")
fi

cd "$(dirname "${BASH_SOURCE[0]}")/.."
# Obfuscate + tách debug symbols như CI (release-apk.yml); symbols lưu NGOÀI repo để giải mã stack trace sau này.
symbols_dir="${TP_SYMBOLS_DIR:-C:/DoAn/keys/symbols}"
mkdir -p "$symbols_dir"
flutter build apk --release --obfuscate --split-debug-info="$symbols_dir" "${defines[@]}"

out="${1:-}"
if [[ -n "$out" ]]; then
  cp build/app/outputs/flutter-apk/app-release.apk "$out"
  echo "Đã copy APK tới $out"
fi
