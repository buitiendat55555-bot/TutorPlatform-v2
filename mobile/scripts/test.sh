#!/usr/bin/env bash
# Chạy `flutter test` an toàn trên máy dev Windows (Đợt 8, xem docs/BAO-CAO-DOT-8.md mục "Test mobile treo"):
#  - giới hạn TỔNG thời gian (mặc định 15 phút, đặt MOBILE_TEST_TIMEOUT=giây để đổi);
#  - quá hạn thì giết CẢ CÂY tiến trình Windows (flutter tool + frontend_server + flutter_tester). `timeout` của bash
#    chỉ giết tiến trình con trực tiếp ⇒ lần treo Đợt 7 để lại dart/dartvm/dartaotruntime mồ côi hàng giờ;
#  - log đầy đủ từng test ra tệp (mặc định build/test-log.txt) thay vì nuốt qua `| tail`, để thấy treo ở đâu;
#  - cảnh báo nếu đã có `flutter test` khác (hoặc mồ côi) đang chạy.
# Dùng: mobile/scripts/test.sh [tham số của flutter test...]
set -uo pipefail
cd "$(dirname "$0")/.."
limit="${MOBILE_TEST_TIMEOUT:-900}"
log="${MOBILE_TEST_LOG:-build/test-log.txt}"
mkdir -p "$(dirname "$log")"

if command -v ps >/dev/null && ps -W 2>/dev/null | grep -qi 'dartaotruntime'; then
  echo "CẢNH BÁO: đang có dartaotruntime (trình biên dịch của flutter test/analyze khác, có thể mồ côi):" >&2
  ps -W | grep -i 'dart-sdk' >&2
  echo "Nếu không có lệnh flutter nào khác đang chạy: taskkill //F //PID <pid> cho từng dòng trên." >&2
fi

flutter test --reporter expanded "$@" >"$log" 2>&1 &
pid=$!
winpid="$(cat "/proc/$pid/winpid" 2>/dev/null || true)"
start=$SECONDS
while kill -0 "$pid" 2>/dev/null; do
  if (( SECONDS - start > limit )); then
    echo "QUÁ ${limit}s: dừng cả cây tiến trình. Dòng log cuối:" >&2
    tail -5 "$log" >&2
    [[ -n "$winpid" ]] && taskkill //T //F //PID "$winpid" >/dev/null 2>&1
    kill "$pid" 2>/dev/null
    exit 124
  fi
  sleep 2
done
wait "$pid"
code=$?
tail -1 "$log"
exit "$code"
