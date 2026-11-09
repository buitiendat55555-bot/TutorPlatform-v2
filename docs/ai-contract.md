# Hợp đồng API trợ giảng AI (SSE)

Nguồn sự thật cho web (`apiFetch` + bộ đọc SSE) và mobile (`dio` + `ResponseType.stream`). Quyết định: ADR 0012. Kế hoạch: `docs/plans/phase-7.md` (A4, A5, A17, A22, A23). Các mục đánh dấu **(Task n)** sẽ có khi task đó xong.

## 1. Quy ước chung
- Mọi endpoint `/api/ai/*` cần đăng nhập với vai trò **Student hoặc Tutor** (policy `AiUser`); Admin nhận 403. Lỗi dạng ProblemDetails (RFC 9457) có trường `code` (`ai.*`).
- Trợ giảng chạy hoàn toàn trên máy chủ của nền tảng (Ollama cục bộ); không có dữ liệu nào gửi ra Internet. `GET /api/ai/status` trả `local: true` để UI hiện nhãn "Chạy trên máy".
- Thời gian UTC (`DateTimeOffset`), enum là chuỗi (`"Hint"`, `"Explain"`, `"Answer"`), JSON camelCase.

## 2. Trạng thái — `GET /api/ai/status`
```json
{ "available": true, "enabled": true, "chat": true, "embeddings": true, "speech": false, "model": "qwen2.5:7b-instruct", "local": true }
```
- `available`: hỏi đáp dùng được ngay (Ollama chạy, đủ model, ngắt mạch đóng).
- `enabled=false`: tính năng bị tắt bằng cấu hình (`AI:Provider=Disabled`).
- Ollama tắt **không** làm endpoint này lỗi: trả 200 với `available=false`. UI hiện banner "Trợ giảng đang tạm nghỉ", khoá ô nhập, vẫn xem được lịch sử.
- Hạn mức còn lại (`quota`) **(Task 2)**.

## 3. Luồng trả lời (SSE)
Hỏi nhanh không lưu (tạm, Task 1): `POST /api/ai/chat` body `{ "content": "...", "mode": "Hint" | "Explain" | "Answer" }` (`mode` mặc định `Hint`; `content` 1–2000 ký tự).
Hội thoại có lưu **(Task 2)**: `POST /api/ai/conversations/{id}/messages`, body `{ content, mode, documentIds? }`.

### 3.1 Kiểm tra trước khi mở luồng
Mọi lỗi dưới đây trả **ProblemDetails** với mã HTTP đúng nghĩa (client không phải đọc luồng để biết):

| HTTP | `code` | Ý nghĩa | Header |
|---|---|---|---|
| 400 | `validation_failed` | thiếu/quá dài `content`, `mode` sai | |
| 400 | `ai.content_blocked` | nội dung vi phạm bộ lọc đầu vào **(Task 2)** | |
| 401 / 403 | | chưa đăng nhập / sai vai trò | |
| 404 | `ai.conversation_not_found` | hội thoại không tồn tại hoặc không phải của bạn **(Task 2)** | |
| 409 | `ai.generation_in_progress` | bạn đang có một lượt trả lời chạy | |
| 429 | `ai.rate_limited` | vượt giới hạn tần suất **(Task 2)** | `Retry-After` |
| 429 | `ai.quota_exceeded` | hết hạn mức ngày **(Task 2)** | |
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
| `meta` | `{ conversationId?, userMessageId?, assistantMessageId?, mode, promptVersion, model, grounded }` (id là `null` ở `/api/ai/chat`) |
| `citations` | `{ items: [{ index, documentId, title, page?, snippet }] }` — gửi trước token, `items` rỗng nếu không dùng tài liệu **(Task 3)** |
| `delta` | `{ text }` — nối vào câu trả lời |
| `done` | `{ finishReason: "stop" \| "length", citationsUsed: [1,3], usage: { inputTokens, outputTokens }, ttftMs }` |
| `error` | `{ code }` — `ai.timeout` (quá hạn chờ token đầu 60 s hoặc tổng 120 s), `ai.unavailable` (mất kết nối giữa chừng), `ai.internal` |
| `moderated` | `{ replacement }` — bộ lọc đầu ra dừng sinh; client thay phần đã hiện bằng `replacement` **(Task 2)** |

### 3.3 Huỷ
Client ngắt kết nối (web `AbortController.abort()`, mobile `CancelToken.cancel()`) ⇒ server huỷ yêu cầu tới Ollama và nhả quyền sinh. Không có sự kiện kết thúc nào được gửi khi client đã đi. Với hội thoại có lưu, phần đã sinh được giữ với trạng thái `Cancelled` **(Task 2)**.

### 3.4 Đồng thời
Cả máy chỉ sinh `AI:MaxConcurrentGenerations` (mặc định 1) lượt cùng lúc; hàng đợi tối đa `AI:QueueLimit` (3) người, chờ tối đa 10 giây rồi `503 ai.busy`. Mỗi người một lượt: lượt thứ hai khi lượt đầu chưa xong ⇒ `409 ai.generation_in_progress`.

## 4. Health
- `GET /health` — văn bản `Healthy` | `Degraded` | `Unhealthy`, luôn HTTP 200 khi chỉ AI tắt (AI báo `Degraded`, không kéo sập API).
- `GET /health/ready` — JSON `{ status, checks: [{ name, status }] }` (không lộ endpoint hay mô tả nội bộ).

## 5. Cấu hình (`AI:*`)
Xem `backend/src/TutorPlatform.Api/appsettings.json`. Tóm tắt: `Provider` (`Ollama` | `Fake` | `Disabled`; giá trị khác ⇒ app không khởi động), `Endpoint` (chỉ máy cục bộ trừ khi `AllowRemoteEndpoint=true`), `ChatModel`, `EmbeddingModel`, `ContextTokens`, `RequestTimeoutSeconds`, `FirstTokenTimeoutSeconds`, `MaxConcurrentGenerations`, `QueueLimit`, `WarmupOnStartup`, `KeepAlive`, `Quota:*`.
