# Hợp đồng API trợ giảng AI (SSE)

Nguồn sự thật cho web (`apiFetch` + bộ đọc SSE) và mobile (`dio` + `ResponseType.stream`). Quyết định: ADR 0012. Kế hoạch: `docs/plans/phase-7.md` (A4, A5, A17, A22, A23). Các mục đánh dấu **(Task n)** sẽ có khi task đó xong.

## 1. Quy ước chung
- Mọi endpoint `/api/ai/*` cần đăng nhập với vai trò **Student hoặc Tutor** (policy `AiUser`); Admin nhận 403. Lỗi dạng ProblemDetails (RFC 9457) có trường `code` (`ai.*`).
- Trợ giảng chạy hoàn toàn trên máy chủ của nền tảng (Ollama cục bộ); không có dữ liệu nào gửi ra Internet. `GET /api/ai/status` trả `local: true` để UI hiện nhãn "Chạy trên máy".
- Thời gian UTC (`DateTimeOffset`), enum là chuỗi (`"Hint"`, `"Explain"`, `"Answer"`), JSON camelCase.

## 2. Trạng thái — `GET /api/ai/status`
```json
{ "available": true, "enabled": true, "chat": true, "embeddings": true, "speech": false, "model": "qwen2.5:7b-instruct", "local": true,
  "quota": { "chatLimit": 80, "chatRemaining": 72, "generateLimit": 20, "generateRemaining": 20, "transcribeLimit": 40, "transcribeRemaining": 40, "outputTokenLimit": 60000, "outputTokensRemaining": 58000, "resetsAt": "2026-11-10T17:00:00+00:00" } }
```
- `available`: hỏi đáp dùng được ngay (Ollama chạy, đủ model, ngắt mạch đóng).
- `enabled=false`: tính năng bị tắt bằng cấu hình (`AI:Provider=Disabled`).
- Ollama tắt **không** làm endpoint này lỗi: trả 200 với `available=false`. UI hiện banner "Trợ giảng đang tạm nghỉ", khoá ô nhập, vẫn xem được lịch sử.
- `quota`: hạn mức còn lại hôm nay (ngày theo giờ Việt Nam, đặt lại lúc 00:00 giờ VN = `resetsAt`). Hết lượt chat hoặc hết token đầu ra ⇒ `429 ai.quota_exceeded` kèm `Retry-After` tới `resetsAt`. Lượt lỗi do máy chạy mô hình (chưa có token nào) được hoàn lại.

## 2b. Cuộc trò chuyện
Riêng tư: chỉ chủ sở hữu thấy (kể cả Admin cũng không đọc); người khác nhận `404 ai.conversation_not_found`.

| Phương thức | Đường dẫn | Ghi chú |
|---|---|---|
| GET | `/api/ai/conversations?page=&pageSize=` | `PagedResult`, mới hoạt động nhất trước |
| POST | `/api/ai/conversations` | `{ title?, subjectId?, bookingId? }` → 201; `bookingId` phải là buổi của chính mình (`404 booking.not_found`); tối đa 100 cuộc (`409 ai.conversation_limit`); `title` rỗng cho tới câu hỏi đầu (khi đó lấy 60 ký tự đầu) |
| GET | `/api/ai/conversations/{id}` | |
| PATCH | `/api/ai/conversations/{id}` | `{ title }` 1–120 ký tự |
| DELETE | `/api/ai/conversations/{id}` | xoá cứng kèm mọi tin → 204 |
| GET | `/api/ai/conversations/{id}/messages?before=&limit=` | con trỏ, mới nhất trước; `{ items, nextBefore }`; mỗi tin có `role`, `mode`, `content`, `status` (`Completed`, `Cancelled`, `TimedOut`, `Failed`, `Moderated`), `citations`, `promptVersion`, `model`, `ttftMs` |
| POST | `/api/ai/conversations/{id}/messages` | SSE, xem mục 3; tối đa 200 tin mỗi cuộc (`409 ai.conversation_full`) |

Kiểm duyệt: câu hỏi chứa cụm trong danh sách chặn ⇒ `400 ai.content_blocked` (không gọi model, không lưu). Dấu hiệu tự hại ⇒ vẫn `200` với luồng gồm câu mẫu an toàn (nêu tổng đài 111), không qua model, không trừ hạn mức, chạy cả khi Ollama tắt. Thông tin cá nhân (email, số điện thoại, CCCD, số 9–16 chữ số) bị che thành `[đã ẩn]` trước khi gửi cho model; bản lưu giữ nguyên văn câu của chính người dùng. Đầu ra bị chặn giữa chừng ⇒ sự kiện `moderated`, tin lưu với `status=Moderated` và nội dung là câu thay thế.

## 3. Luồng trả lời (SSE)
Gửi câu hỏi: `POST /api/ai/conversations/{id}/messages`, body `{ "content": "...", "mode": "Hint" | "Explain" | "Answer" }` (`mode` bỏ trống: học viên `Hint`, gia sư `Explain`; `content` 1–2000 ký tự). Giới hạn tần suất 6 lượt/phút/người.

### 3.1 Kiểm tra trước khi mở luồng
Mọi lỗi dưới đây trả **ProblemDetails** với mã HTTP đúng nghĩa (client không phải đọc luồng để biết):

| HTTP | `code` | Ý nghĩa | Header |
|---|---|---|---|
| 400 | `validation_failed` | thiếu/quá dài `content`, `mode` sai | |
| 400 | `ai.content_blocked` | nội dung vi phạm bộ lọc đầu vào | |
| 401 / 403 | | chưa đăng nhập / sai vai trò | |
| 404 | `ai.conversation_not_found` | hội thoại không tồn tại hoặc không phải của bạn | |
| 409 | `ai.generation_in_progress` | bạn đang có một lượt trả lời chạy | |
| 429 | `ai.rate_limited` | vượt giới hạn tần suất | `Retry-After` |
| 429 | `ai.quota_exceeded` | hết hạn mức ngày | |
| 503 | `ai.disabled` | AI bị tắt bằng cấu hình | |
| 503 | `ai.unavailable` | máy chạy mô hình chưa bật/thiếu model/ngắt mạch mở | `Retry-After: 30` |
| 503 | `ai.busy` | hàng đợi sinh đầy hoặc chờ quá 10 giây | `Retry-After: 10` |

### 3.2 Luồng thành công
`200 OK`, `Content-Type: text/event-stream; charset=utf-8`, `Cache-Control: no-cache, no-store`, `X-Accel-Buffering: no`, không nén. Mỗi sự kiện:
```
id: <số nguyên tăng dần từ 1>
event: <tên>
data: <JSON một dòng>

```
Dòng bắt đầu bằng `:` là comment (`: ping` mỗi 15 giây khi chờ token đầu để proxy không cắt kết nối) — client bỏ qua.

Thứ tự: `meta` → `citations` → nhiều `delta` → **một** sự kiện kết thúc (`done` | `error` | `moderated`).

| Sự kiện | Dữ liệu |
|---|---|
| `meta` | `{ conversationId?, userMessageId?, assistantMessageId?, mode, promptVersion, model, grounded }` |
| `citations` | `{ items: [{ index, documentId, title, page?, snippet }] }` — gửi trước token, `items` rỗng nếu không dùng tài liệu **(Task 3)** |
| `delta` | `{ text }` — nối vào câu trả lời |
| `done` | `{ finishReason: "stop" \| "length", citationsUsed: [1,3], usage: { inputTokens, outputTokens }, ttftMs }` |
| `error` | `{ code }` — `ai.timeout` (quá hạn chờ token đầu 60 s hoặc tổng 120 s), `ai.unavailable` (mất kết nối giữa chừng), `ai.internal` |
| `moderated` | `{ replacement }` — bộ lọc đầu ra dừng sinh; client thay phần đã hiện bằng `replacement` |

### 3.3 Huỷ
Client ngắt kết nối (web `AbortController.abort()`, mobile `CancelToken.cancel()`) ⇒ server huỷ yêu cầu tới Ollama và nhả quyền sinh. Không có sự kiện kết thúc nào được gửi khi client đã đi. Với hội thoại có lưu, phần đã sinh được giữ với trạng thái `Cancelled`.

### 3.4 Đồng thời
Cả máy chỉ sinh `AI:MaxConcurrentGenerations` (mặc định 1) lượt cùng lúc; hàng đợi tối đa `AI:QueueLimit` (3) người, chờ tối đa 10 giây rồi `503 ai.busy`. Mỗi người một lượt: lượt thứ hai khi lượt đầu chưa xong ⇒ `409 ai.generation_in_progress`.

## 4. Health
- `GET /health` — văn bản `Healthy` | `Degraded` | `Unhealthy`, luôn HTTP 200 khi chỉ AI tắt (AI báo `Degraded`, không kéo sập API).
- `GET /health/ready` — JSON `{ status, checks: [{ name, status }] }` (không lộ endpoint hay mô tả nội bộ).

## 5. Cấu hình (`AI:*`)
Xem `backend/src/TutorPlatform.Api/appsettings.json`. Tóm tắt: `Provider` (`Ollama` | `Fake` | `Disabled`; giá trị khác ⇒ app không khởi động), `Endpoint` (chỉ máy cục bộ trừ khi `AllowRemoteEndpoint=true`), `ChatModel`, `EmbeddingModel`, `ContextTokens`, `RequestTimeoutSeconds`, `FirstTokenTimeoutSeconds`, `MaxConcurrentGenerations`, `QueueLimit`, `WarmupOnStartup`, `KeepAlive`, `Quota:*`.
