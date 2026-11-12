#!/usr/bin/env bash
# Kịch bản khói cho mạng cô lập (infra/docker-compose.offline.yml). Chỉ dùng curl; không cần jq.
#   export OFFLINE_DB_PASSWORD=... OFFLINE_JWT_KEY=... OFFLINE_ADMIN_PASSWORD=... OFFLINE_DEMO_PASSWORD=...
#   docker compose -f infra/docker-compose.offline.yml up -d --build
#   bash ai/scripts/offline-smoke.sh | tee docs/screenshots/phase-7/offline-smoke.txt
# Biến: API (mặc định http://127.0.0.1:5081), OFFLINE_DEMO_PASSWORD (bắt buộc), STUDENT_EMAIL.
# Thoát khác 0 nếu một bước thất bại.
set -uo pipefail
repo="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
tmp="$(mktemp -d)"; trap 'rm -rf "$tmp"' EXIT
if command -v cygpath >/dev/null 2>&1; then tmp="$(cygpath -m "$tmp")"; fi
if command -v cygpath >/dev/null 2>&1; then repo="$(cygpath -m "$repo")"; fi   # curl/docker (bản Windows) cần đường dẫn kiểu C:/...
export MSYS_NO_PATHCONV=1
api="${API:-http://127.0.0.1:5081}"
email="${STUDENT_EMAIL:-minhanh.nguyen@demo.tutorplatform.local}"
pass="${OFFLINE_DEMO_PASSWORD:?đặt OFFLINE_DEMO_PASSWORD trong shell}"
compose=(docker compose -f "$repo/infra/docker-compose.offline.yml")
fail=0
step() { echo; echo "=== $* ==="; }
ok()   { echo "OK   $*"; }
bad()  { echo "FAIL $*"; fail=1; }
field() { grep -o "\"$1\":\"[^\"]*\"" | head -1 | cut -d'"' -f4; }

echo "Thời điểm: $(date -u +%FT%TZ)   API: $api"

step "0. Chứng minh không có Internet trong mạng nội bộ (kỳ vọng: thất bại)"
# Mọi thân JSON đi qua tệp tạm (--data-binary): đối số dòng lệnh chứa tiếng Việt bị hỏng mã hoá khi chạy bash trên Windows.
jbody() { printf '%s' "$1" > "$tmp/body.json"; echo "@$tmp/body.json"; }
for svc in api ollama postgres; do
  if "${compose[@]}" exec -T "$svc" sh -c 'command -v curl >/dev/null' 2>/dev/null; then
    out=$("${compose[@]}" exec -T "$svc" curl -sS -m 5 -o /dev/null -w '%{http_code}' https://example.com 2>&1); rc=$?
    echo "[$svc] curl -m 5 https://example.com -> exit=$rc  ($out)"
    [ "$rc" -ne 0 ] && ok "$svc không ra được Internet" || bad "$svc RA ĐƯỢC Internet"
  else
    echo "[$svc] không có curl, bỏ qua"
  fi
done
echo "[ollama] kiểm bằng ollama pull (cần registry ngoài, kỳ vọng lỗi):"
"${compose[@]}" exec -T ollama sh -c 'timeout 20 ollama pull busybox-khong-ton-tai 2>&1 | tail -2'

step "1. Chờ API sẵn sàng"
for i in $(seq 1 90); do
  st=$(curl -s -m 5 "$api/health" || true)
  [ -n "$st" ] && break; sleep 2
done
echo "GET /health -> ${st:-<không phản hồi>}"; [ -n "${st:-}" ] && ok "API sống" || { bad "API không phản hồi"; exit 1; }

step "2. Đăng nhập học viên demo"
resp=$(curl -s -m 20 -H 'Content-Type: application/json' --data-binary "$(jbody "{\"email\":\"$email\",\"password\":\"$pass\"}")" "$api/api/auth/login")
token=$(echo "$resp" | field accessToken)
[ -n "$token" ] && ok "có accessToken (${#token} ký tự)" || { bad "đăng nhập: $resp"; exit 1; }
auth=(-H "Authorization: Bearer $token")

step "3. Trạng thái AI"
status=$(curl -s -m 20 "${auth[@]}" "$api/api/ai/status"); echo "$status"
echo "$status" | grep -q '"local":true' && ok "local=true" || bad "local != true"
for i in $(seq 1 30); do
  echo "$status" | grep -q '"available":true' && break; sleep 5
  status=$(curl -s -m 20 "${auth[@]}" "$api/api/ai/status")
done
echo "$status" | grep -q '"available":true' && ok "AI sẵn sàng" || { bad "AI chưa sẵn sàng"; }
echo "$status" | grep -q '"speech":true' && ok "speech=true (Whisper nạp được)" || bad "speech=false"

step "4. Tạo hội thoại + hỏi (SSE)"
conv=$(curl -s -m 20 "${auth[@]}" -H 'Content-Type: application/json' -d '{"title":"Khoi offline"}' "$api/api/ai/conversations")
cid=$(echo "$conv" | field id); [ -n "$cid" ] && ok "hội thoại $cid" || { bad "tạo hội thoại: $conv"; exit 1; }
ask() { # $1 = JSON body
  curl -sN -m 240 "${auth[@]}" -H 'Content-Type: application/json' --data-binary "$(jbody "$1")" "$api/api/ai/conversations/$cid/messages"
}
t0=$(date +%s%N)
sse=$(ask '{"content":"Giải thích ngắn gọn vận tốc là gì?","mode":"Explain"}')
t1=$(date +%s%N)
echo "$sse" | grep -E '^(event|id):' | sort | uniq -c | head
echo "$sse" | grep -A1 '^event: done' | tail -1
echo "tổng thời gian: $(( (t1 - t0) / 1000000 )) ms"
echo "$sse" | grep -q '^event: delta' && echo "$sse" | grep -q '^event: done' && ok "SSE có delta + done" || bad "SSE thiếu delta/done"

step "5. Upload tài liệu và chờ Ready"
doc=$(curl -s -m 60 "${auth[@]}" -F "file=@$repo/ai/rag-samples/ghi-chu-buoi-hoc-vat-ly.md" "$api/api/ai/documents")
did=$(echo "$doc" | field id); [ -n "$did" ] && ok "tài liệu $did" || { bad "upload: $doc"; exit 1; }
dstat=""
for i in $(seq 1 60); do
  dstat=$(curl -s -m 20 "${auth[@]}" "$api/api/ai/documents/$did" | field status)
  [ "$dstat" = "Ready" ] || [ "$dstat" = "Failed" ] && break; sleep 3
done
echo "status=$dstat"; [ "$dstat" = "Ready" ] && ok "Ready" || bad "tài liệu không Ready"

step "6. Hỏi có trích dẫn"
sse=$(ask "{\"content\":\"Trong ghi chú buổi học, xe đạp đi 150 m trong 30 s thì có vận tốc bao nhiêu?\",\"mode\":\"Answer\",\"documentIds\":[\"$did\"]}")
echo "$sse" | grep -A1 '^event: citations' | tail -1 | cut -c1-300
answer=$(echo "$sse" | grep -A1 '^event: delta' | grep '^data:' | grep -o '"text":"[^"]*"' | cut -d'"' -f4 | tr -d '\n')
echo "Trả lời: $answer"
echo "$sse" | grep -A1 '^event: citations' | tail -1 | grep -q '"documentId"' && ok "có citations" || bad "citations rỗng"
echo "$answer" | grep -q '\[1\]' && ok "câu trả lời có [1]" || echo "CHÚ Ý: câu trả lời không có [1]"
echo "$sse" | grep -q '^event: done' && ok "done" || bad "thiếu done"

step "7. Sinh quiz từ tài liệu"
quiz=$(curl -s -m 280 "${auth[@]}" -H 'Content-Type: application/json' --data-binary "$(jbody "{\"documentIds\":[\"$did\"],\"count\":5,\"difficulty\":\"Easy\"}")" -w '\nHTTP %{http_code}' "$api/api/ai/quizzes")
echo "$quiz" | tail -1; echo "$quiz" | head -c 400; echo
echo "$quiz" | tail -1 | grep -q 'HTTP 201' && ok "quiz 201" || bad "quiz không 201"

step "8. Speech-to-text (Whisper trong tiến trình)"
stt=$(curl -s -m 120 "${auth[@]}" -F "file=@$repo/ai/eval/audio/cau-hoi-mau.wav;type=audio/wav" -w '\nHTTP %{http_code}' "$api/api/ai/transcriptions")
echo "$stt"
echo "$stt" | tail -1 | grep -q 'HTTP 200' && ok "STT 200" || bad "STT thất bại"
echo "$stt" | grep -q '"text":""' && echo "CHÚ Ý: văn bản rỗng - tệp mẫu là âm tổng hợp/không có giọng nói thật, nên chỉ chứng minh đường STT chạy offline, chưa đo độ chính xác (xem PROGRESS: giọng thật còn tồn đọng)."

echo; [ "$fail" -eq 0 ] && echo "KẾT QUẢ: ĐẠT" || echo "KẾT QUẢ: CÓ BƯỚC THẤT BẠI"
exit $fail
