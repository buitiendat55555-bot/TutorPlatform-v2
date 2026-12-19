#!/usr/bin/env bash
# Build APK RELEASE để THỬ trong mạng LAN (Đợt 13) — KHÔNG phải bản phát hành,
# KHÔNG trỏ cloud. App trỏ http://<IP LAN>:5081 (stack demo-local.sh --lan).
#
#   TP_SIGNING_ENV=<tệp export TP_KEYSTORE_FILE/TP_KEYSTORE_PASSWORD/TP_KEY_ALIAS/TP_KEY_PASSWORD> \
#     mobile/scripts/build-lan-release-apk.sh <IP LAN> [thư-mục-ra]
#
# - Khoá ký: tự cung cấp (vd. keystore thử tạo bằng keytool). Script không đọc
#   khoá phát hành thật và không in mật khẩu.
# - Ra: APK tách theo ABI (arm64-v8a cho điện thoại, x86_64 cho máy ảo,
#   armeabi-v7a cho máy cũ), đã R8 + thu gọn tài nguyên + làm rối mã Dart;
#   symbol Dart để ở <thư-mục-ra>/symbols (cần khi đọc stack trace).
# - Package: vn.edu.tutorplatform.lan (cài song song bản thường), tên "Gia Sư Việt LAN".
set -euo pipefail

ip="${1:?Thiếu IP LAN, vd. 192.168.1.7}"
out="${2:-build/lan-release}"
: "${TP_SIGNING_ENV:?Đặt TP_SIGNING_ENV trỏ tới tệp export khoá ký thử}"

cd "$(dirname "${BASH_SOURCE[0]}")/.."
mkdir -p "$out/symbols"

(
  set +x
  # shellcheck disable=SC1090
  . "$TP_SIGNING_ENV"
  export TP_LAN_HOST="$ip"
  flutter build apk --release --split-per-abi \
    --obfuscate --split-debug-info="$out/symbols" \
    --dart-define="API_BASE_URL=http://${ip}:5081" \
    --dart-define=LAN_TEST=true
)

for abi in arm64-v8a armeabi-v7a x86_64; do
  src="build/app/outputs/flutter-apk/app-${abi}-release.apk"
  [[ -f "$src" ]] || continue
  cp "$src" "$out/GiaSuViet-LAN-${abi}.apk"
  mb="$(awk -v b="$(stat -c %s "$src")" 'BEGIN{printf "%.1f", b/1048576}')"
  echo "$abi: $mb MB -> $out/GiaSuViet-LAN-$abi.apk"
done
