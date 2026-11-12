# Đo hiệu năng API (Giai đoạn 8, Task 8)

Mục tiêu YEU-CAU: API p95 < 300 ms (trừ AI). Đo bằng k6 (`grafana/k6` qua Docker, không cần cài k6) trên bản API Release
dựng bằng Docker, CSDL riêng. Số trong bảng là số thật từ `perf/results/*.json`, không chỉnh tay.

## Cấu hình máy đo (2026-11-12)
| Mục | Giá trị |
|---|---|
| CPU | Intel Core i5-12500H (16 luồng) |
| RAM | 15,7 GB vật lý; Docker Desktop (WSL2) được cấp 7,6 GB, 16 CPU |
| GPU | NVIDIA RTX 3050 Laptop 4 GB (chỉ dùng cho kịch bản Ollama thật) |
| Docker | Engine 29.9.2, Windows 11 |
| k6 | v2.3.0 (`grafana/k6:latest`) |
| API | image `infra/Dockerfile.api` (`dotnet publish -c Release`, .NET 10), `ASPNETCORE_ENVIRONMENT=Development` (để có seed demo và cổng thanh toán giả lập; logging Serilog mức Information như cấu hình mặc định) |
| CSDL | `pgvector/pgvector:0.8.7-pg17`, cấu hình mặc định, cùng máy với API và k6 (không qua mạng thật) |

Máy dev đang chạy các thứ khác (IDE, Ollama, Postgres dev) nên đây là số "máy cá nhân", không phải máy chủ riêng; k6, API, CSDL tranh CPU
của nhau. Số trên Render Free (CPU rất thấp) sẽ khác nhiều; chưa đo.

## Kịch bản (`perf/k6/api-smoke.js`)
- 20 VU × 2 phút, mỗi vòng gọi tuần tự 8 endpoint rồi nghỉ 500 ms (khoảng 280 req/s tổng, nên đây là tải căng hơn nhiều so với 20 người dùng thật):
  1. `GET /api/tutors?subjectId&gradeLevelId&maxRate&minRating&sort&page&pageSize` (tìm có lọc, trang 1)
  2. `GET /api/tutors?q=Nguyễn&sort=price_asc&page=2` (từ khoá + trang 2)
  3. `GET /api/tutors/{id}` (hồ sơ, ngẫu nhiên trong 50 gia sư đầu)
  4. `GET /api/bookings?as=student`, 5. `GET /api/wallet`, 6. `GET /api/notifications`
  7. `GET /api/ai/conversations`, 8. `GET /api/ai/documents`
- Login đo riêng (kịch bản `login`, 1 lần/10 s, không tính vào p95 các endpoint đọc).
- Kịch bản `ai` (`AI_LOAD=chat`): 8 VU, mỗi VU gửi một câu hỏi SSE hoàn chỉnh rồi nghỉ 12 s; xoay vòng 8 tài khoản học viên demo.

## Cách chạy
Mật khẩu và khoá sinh ngẫu nhiên, chỉ nằm trong biến môi trường của shell, không ghi vào kho:
```bash
rnd() { openssl rand -hex 16; }
export POSTGRES_PASSWORD="$(rnd)" APP_JWT_KEY="$(rnd)$(rnd)"
export APP_ADMIN_PASSWORD="Aa1!$(rnd)" APP_DEMO_PASSWORD="Aa1!$(rnd)"
export POSTGRES_PORT=55432 API_PORT=55080           # cổng riêng, không đụng CSDL/API dev
DC="docker compose -p tpperf -f infra/docker-compose.yml -f infra/docker-compose.perf.yml --profile app"
$DC up -d --build postgres api                       # AI giả (Fake), giới hạn công khai nới (xem dưới)

# (tuỳ chọn) phóng to dữ liệu: 3000 gia sư, 5000 thông báo, 600 lịch, 300 hội thoại AI, 200 tài liệu cho học viên đo
docker exec -i -e PGPASSWORD="$POSTGRES_PASSWORD" tpperf-postgres-1 psql -U postgres -d tutorplatform -v ON_ERROR_STOP=1 \
  -v student_email="'minhanh.nguyen@demo.tutorplatform.local'" < perf/sql/scale-data.sql

docker run --rm --network tpperf_default -v "$PWD/perf/k6:/scripts:ro" -v "$PWD/perf/results:/results" \
  -e DEMO_PASSWORD="$APP_DEMO_PASSWORD" -e RESULT=02-scaled-data-no-ai grafana/k6:latest run /scripts/api-smoke.js
# Có AI sinh song song: thêm  -e AI_LOAD=chat -e AI_USERS=a@demo.tutorplatform.local,b@...  (khoảng 8 email để xoay vòng)
node perf/summarize.mjs perf/results/*.json          # in bảng p50/p95/p99
$DC down -v --remove-orphans                         # dọn
```
Biến của `infra/docker-compose.perf.yml`: `PERF_AI_PROVIDER` (Fake|Ollama), `PERF_FAKE_TOKEN_DELAY_MS`, `PERF_PUBLIC_LIMIT`.
Kịch bản Ollama 3B thật: ghi đè thêm `AI__Provider=Ollama`, `AI__ChatModel=qwen2.5:3b-instruct` (Ollama cài trên máy, API nối qua `host.docker.internal:11434`).

## Rate limit: điều đã nới và điều không nới
- **Đã nới (có ghi):** `RateLimiting:Public` (tìm kiếm, hồ sơ gia sư) mặc định 120 yêu cầu/phút/IP. 20 VU từ một IP vượt ngưỡng
  trong vài giây, nên các lần đo chính đặt `PERF_PUBLIC_LIMIT=1000000`. Lần chạy `05-default-rate-limit-no-ai` (30 s, giữ mặc định 120)
  là bằng chứng: 3214 / 3333 yêu cầu công khai trả 429. **p50/p95 trong tệp 05 là thời gian của phản hồi 429 (~1 ms), KHÔNG phải độ trễ truy vấn**; không dùng tệp này làm kết quả.
- **Giữ mặc định:** Auth 10/phút/IP (login đo ở 6/phút), AiChat 6/phút/người dùng (kịch bản AI dùng 8 tài khoản, ≤ 5/phút mỗi tài khoản). Các endpoint đọc có đăng nhập (bookings, wallet, notifications, ai/*) không có rate limit riêng.
- `AI:MaxConcurrentGenerations=1`, `QueueLimit=3` giữ mặc định: yêu cầu AI thừa nhận 503 `ai.busy` (đúng thiết kế, tính vào "không thành công" của luồng AI, không phải lỗi của endpoint đọc).

## Kết quả (ms: p50 / p95 / p99; mỗi endpoint 4184–4420 yêu cầu; 0 phản hồi 4xx/5xx ở các endpoint đọc trong 01–04)
Mọi lần chạy: 20 VU × 2 phút.

| Endpoint | 01 dữ liệu demo, không AI | 02 dữ liệu phóng to, không AI | 03 phóng to + AI Fake sinh (150 ms/từ) | 04 phóng to + Ollama 3B thật |
|---|---|---|---|---|
| tìm gia sư (lọc, trang 1) | 7,5 / 17,1 / 23,3 | 7,5 / 15,3 / 20,5 | 8,5 / 17,3 / 25,6 | 5,2 / 11,4 / 17,8 |
| tìm gia sư (từ khoá, trang 2) | 4,9 / 11,9 / 17,0 | 20,4 / **34,1** / 44,6 | 22,7 / 38,4 / 49,0 | 14,3 / 28,0 / 38,7 |
| hồ sơ gia sư | 5,8 / 12,2 / 17,0 | 5,9 / 12,6 / 16,2 | 6,1 / 11,7 / 16,0 | 3,9 / 8,6 / 12,6 |
| `/api/bookings` | 7,2 / 13,2 / 17,3 | 10,0 / 16,4 / 20,9 | 10,1 / 15,4 / 20,2 | 7,5 / 13,6 / 22,5 |
| `/api/wallet` | 2,3 / 5,6 / 7,7 | 2,5 / 6,8 / 9,5 | 2,7 / 6,8 / 10,1 | 1,6 / 4,4 / 8,0 |
| `/api/notifications` | 3,2 / 6,6 / 9,2 | 6,2 / 11,0 / 14,4 | 6,5 / 11,1 / 14,6 | 4,6 / 8,8 / 15,1 |
| `/api/ai/conversations` | 2,1 / 4,7 / 6,9 | 3,2 / 7,7 / 10,7 | 3,5 / 7,9 / 10,6 | 2,4 / 5,5 / 9,1 |
| `/api/ai/documents` | 4,7 / 8,2 / 11,4 | 5,6 / 10,4 / 13,5 | 5,9 / 10,8 / 14,3 | 4,8 / 8,9 / 14,2 |
| login (đo riêng, gồm băm mật khẩu Identity) | 65,0 / 82,5 / 88,8 | 61,9 / 88,7 / 97,1 | 61,2 / 93,3 / 108,7 | 60,1 / 97,1 / 111,0 |
| luồng AI trọn vẹn (SSE, tổng thời gian) | - | - | 12 826 / 13 228 / 13 738 (32 ok, 23 bị 503 busy) | 6 545 / 14 529 / 17 778 (37 ok, 20 bị 503 busy) |
| thông lượng | 293 req/s | 282 req/s | 231 req/s | 259 req/s |

Dữ liệu "phóng to" (`perf/sql/scale-data.sql`): 3012 gia sư đã duyệt, 6030 cặp môn/cấp, 5017 thông báo, 611 lịch đặt, ≥ 300 hội thoại AI, 206 tài liệu của học viên đo (demo gốc: 12 gia sư đã duyệt).

## Kết luận
- **Đạt:** mọi endpoint đọc có p95 ≤ 38,4 ms và p99 ≤ 49,0 ms, thấp hơn ngưỡng 300 ms hơn 7 lần, kể cả khi AI đang sinh (Fake 150 ms/từ và Ollama 3B thật trên GPU). Không có yêu cầu đọc nào lỗi.
- **p95 khi AI chạy:** so với lần 02 (không AI), p95 tăng tối đa ~4 ms (tìm từ khoá trang 2: 34,1 → 38,4 ms) ở lần Fake; ở lần Ollama 3B p95 không tăng (thậm chí thấp hơn, nguyên nhân chưa xác định, khả năng cao là nhiễu từ tải nền khác trên máy dùng chung). Chênh lệch giữa các lần chạy cỡ ±30% là nhiễu, không đọc thành "AI làm API nhanh hơn".
- **Không cần index mới:** không endpoint nào vượt 300 ms nên không có EXPLAIN ANALYZE bắt buộc và không thêm migration. Điểm chậm nhất là tìm từ khoá (`q=`) với 3000 gia sư (p95 34 ms); nếu lên hàng chục nghìn gia sư cần xem lại chỉ mục tìm chuỗi (vd. pg_trgm), chưa cần cho quy mô đồ án.
- **Hạn chế khi đọc số:** (1) k6, API, CSDL cùng một máy; (2) dữ liệu phóng to là tổng hợp và mọi VU dùng chung một học viên nên dữ liệu nằm nóng trong cache; (3) chưa đo ghi (đặt lịch, thanh toán) và SignalR; (4) chưa đo trên Render Free/Neon (độ trễ mạng, CPU thấp, ngủ đông), số ở đó sẽ tệ hơn, cần đo lại sau khi triển khai; (5) k6 đo tổng thời gian cả luồng AI, không đo TTFT (mục tiêu TTFT < 3 s vẫn chưa đạt trên GPU 4 GB, xem ADR 0014); (6) chỉ 20 VU, chưa tìm điểm bão hoà; (7) ở lần AI, 20–23 yêu cầu AI bị 503 `ai.busy` do hàng đợi sinh 1 luồng + 3 chờ: đúng thiết kế bảo vệ, nhưng nghĩa là 8 người hỏi cùng lúc sẽ có người bị từ chối.
