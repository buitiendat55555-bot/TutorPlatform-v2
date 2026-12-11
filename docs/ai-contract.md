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
Gửi câu hỏi: `POST /api/ai/conversations/{id}/messages`, body `{ "content": "...", "mode": "Hint" | "Explain" | "Answer", "documentIds": ["..."] }` (`documentIds` tuỳ chọn: giới hạn RAG trong các tài liệu này; id không đọc được => `404 ai.document_not_found`) (`mode` bỏ trống: học viên `Hint`, gia sư `Explain`; `content` 1–2000 ký tự). Giới hạn tần suất 6 lượt/phút/người.

"Em chưa hiểu" (Đợt 2, phòng học): thêm `"lectureSessionId": "<id buổi>"` vào body. Hội thoại phải gắn đúng `bookingId` của buổi và người gửi là học viên/gia sư của buổi (khác ⇒ `404 classroom.session_not_found`). Server lấy lời giảng đã chép (Whisper cục bộ) kết thúc trong 3 phút gần nhất (≤ 2 400 ký tự, giữ phần mới nhất), bọc thẻ `<loi_giang>` đã escape trong tin người dùng (dữ liệu, không phải chỉ dẫn) và thêm luật `ai/prompts/lecture-explain.md`; nhãn phiên bản prompt có thêm `+lecture-explain@1`. Tin người dùng lưu vào lịch sử chỉ là câu học viên gõ, không lưu lời giảng.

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
| `citations` | `{ items: [{ index, documentId, chunkId, title, page?, snippet }] }` — gửi trước token, `items` rỗng nếu không dùng tài liệu. `index` là số trong `[n]` của câu trả lời; `chunkId` mở bằng `GET /api/ai/documents/{documentId}/chunks/{chunkId}` |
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
Xem `backend/src/TutorPlatform.Api/appsettings.json`. Tóm tắt: `Provider` (`Ollama` | `Fake` | `Disabled`; giá trị khác ⇒ app không khởi động), `Endpoint` (chỉ máy cục bộ trừ khi `AllowRemoteEndpoint=true`, khi đó BẮT BUỘC `EndpointHeaders` — header xác thực như Cloudflare Access service token, đặt bằng biến môi trường `AI__EndpointHeaders__<Tên>`, không commit), `Fake:TokenDelayMs` (độ trễ giữa các từ của provider Fake), `ChatModel`, `EmbeddingModel`, `ContextTokens`, `RequestTimeoutSeconds`, `FirstTokenTimeoutSeconds`, `MaxConcurrentGenerations`, `QueueLimit`, `WarmupOnStartup`, `KeepAlive`, `Quota:*`.

## 6. Tài liệu học (nguồn RAG)
Mọi endpoint dưới `/api/ai/documents` cần `AiUser`. Tài liệu của tôi, hoặc gắn buổi học (`bookingId`) mà tôi là học viên/gia sư thì đọc được — chỉ khi buổi học đã thanh toán và còn hiệu lực (`Pending`, `Confirmed`, `Completed`; buổi `AwaitingPayment`, `Rejected`, `Cancelled`, `Expired` ẩn tài liệu với người không phải người tải, và gắn tài liệu vào buổi đó ⇒ `404 booking.not_found`). RAG: hội thoại KHÔNG gắn buổi học chỉ lấy tài liệu của chính mình; hội thoại gắn `bookingId` lấy tài liệu của buổi đó và tài liệu cá nhân; muốn dùng tài liệu buổi học trong hội thoại thường thì chọn `documentIds` (phải đọc được); người khác nhận `404 ai.document_not_found` (kể cả đoạn trích dẫn, tệp gốc). Xoá: người tải hoặc gia sư của buổi học gắn kèm.

| Phương thức | Đường dẫn | Ghi chú |
|---|---|---|
| POST | `/api/ai/documents` | multipart `file` (+ `bookingId?`, `title?`). PDF, DOCX (không macro), `.md`, `.txt` <= 10 MB. Loại nhận diện bằng nội dung và phải khớp đuôi tên. Trả `202` với `status=Pending`; cùng nội dung tải lại trả bản cũ (bản `Failed` được xếp hàng lại). 429 `ai.rate_limited` (10 lượt/giờ), 429 `ai.document_quota_exceeded` (100 MB/người), 400 `ai.document_invalid_type`/`ai.document_too_large`/`ai.document_empty`/`ai.document_file_required`, 404 `booking.not_found` (buổi của người khác), 413 |
| POST | `/api/ai/documents/notes` | `{ title, text <= 20 000 ký tự, bookingId? }` -> `202` |
| GET | `/api/ai/documents?bookingId=&page=&pageSize=` | `PagedResult<LearningDocumentDto>` |
| GET | `/api/ai/documents/{id}` | `{ id, title, kind: Pdf\|Docx\|Note, status: Pending\|Processing\|Ready\|Failed, errorCode?, fileName?, sizeBytes, pageCount, chunkCount, bookingId?, isMine, canDelete, createdAt, processedAt? }` |
| GET | `/api/ai/documents/{id}/chunks/{chunkId}` | `{ id, documentId, documentTitle, ordinal, page?, section?, content }` — mở đoạn từ trích dẫn `[n]` |
| GET | `/api/ai/documents/{id}/file` | tải về (luôn `attachment`, `Content-Security-Policy: sandbox`, `nosniff`) |
| DELETE | `/api/ai/documents/{id}` | xoá tài liệu + đoạn + embedding + tệp -> 204 |

Xử lý nền (worker 5 giây): trích văn bản (PdfPig/OpenXml) -> chia đoạn ~1500 ký tự chồng 150 -> embedding `search_document:` -> `document_chunks`. Máy chạy mô hình tắt: giữ `Pending`, tự xử lý khi bật lại. Lỗi tạm: thử lại tối đa 3 lần có lùi, rồi `Failed` `ai.document_processing_failed`. Mã `errorCode` khi `Failed`: `ai.document_no_text`, `ai.document_unreadable`, `ai.document_too_many_pages`, `ai.document_too_long`, `ai.document_file_missing`, `ai.document_processing_failed`. Xong hoặc lỗi đều có thông báo realtime `DocumentProcessed`/`DocumentFailed` (`data.documentId`).

Trích dẫn: số trang là trang PDF; với DOCX là số mục (theo tiêu đề, hiển thị "§n"); ghi chú không có trang. Server gỡ mọi `[n]` không trỏ tới đoạn đã cấp (cả trong luồng lẫn bản lưu); `done.citationsUsed` chỉ gồm chỉ số hợp lệ. Câu trả lời không dựa vào tài liệu (có tài liệu nhưng không đoạn nào đủ gần) mở đầu bằng "Tài liệu của bạn chưa nói về điều này." và `grounded=false`.

## 7. Nội dung học tập do AI sinh (quiz, flashcard, tóm tắt, kế hoạch)
Không stream: trả `201` với JSON sau khi đã kiểm schema. Chậm (vài chục giây trên CPU) nên client hiện tiến trình và cho huỷ (ngắt kết nối). Mọi endpoint cần `AiUser`; sinh bị giới hạn `AiGenerate` 3 lượt/phút (429 `ai.rate_limited`) và hạn mức ngày `generate` 20 (429 `ai.quota_exceeded` + `Retry-After` tới 00:00 giờ Việt Nam). Mỗi người một lượt sinh đang chạy (409 `ai.generation_in_progress`). Máy chạy mô hình tắt: 503 `ai.unavailable`/`ai.disabled`/`ai.busy` (lượt hạn mức được hoàn lại khi lỗi do máy chạy mô hình).

| Phương thức | Đường dẫn | Body | Ghi chú |
|---|---|---|---|
| POST | `/api/ai/quizzes` | `{ documentIds?[<=10], bookingId?, topic?<=200, count 5-10 (mặc định 5), difficulty Easy\|Medium\|Hard (mặc định Medium) }` | Cần ít nhất một nguồn (tài liệu, hoặc tài liệu/ghi chú của `bookingId`) hoặc `topic`; không có gì ⇒ 400 `ai.study_no_source`. Chỉ có `topic` ⇒ sinh từ kiến thức phổ thông, không trích dẫn |
| POST | `/api/ai/flashcards` | như trên, `count 5-20` (mặc định 10), không có `difficulty` | |
| POST | `/api/ai/summaries` | `{ bookingId, sessionId? }` | Nguồn: tài liệu + ghi chú của booking, chữ (nét `text`) trên ảnh chụp bảng trắng mới nhất của buổi. **Không** dùng chat 1-1. Booking không phải của mình ⇒ 404 `booking.not_found`; có `bookingId` thì `documentIds` phải thuộc booking đó hoặc là tài liệu cá nhân không gắn buổi (ngược lại 404 `ai.document_not_found`); không nguồn ⇒ 400 `ai.study_no_source` |
| POST | `/api/ai/study-plans` | `{ goal<=500, weeks 1-12, hoursPerWeek 1-20, subjectId? }` | Kèm mục tiêu trong hồ sơ học viên và <= 6 buổi học sắp tới (chỉ môn + giờ, không tên người) |
| GET | `/api/ai/study-items?kind=&bookingId=&page=&pageSize=` | | `PagedResult<StudyItemSummaryDto>`: của tôi + được gia sư chia sẻ cho buổi tôi tham gia |
| GET | `/api/ai/study-items/{id}` | | `StudyItemDto`; không có quyền ⇒ 404 `ai.study_item_not_found` |
| DELETE | `/api/ai/study-items/{id}` | | Chỉ người tạo (kèm các lần làm quiz); người khác ⇒ 404 |
| POST | `/api/ai/study-items/{id}/share` | `{ shared? }` (mặc định true) | Chỉ người tạo VÀ là gia sư của buổi học gắn kèm (403 `ai.study_share_not_allowed`; không phải người tạo ⇒ 404). Kế hoạch học tập không chia sẻ được |
| POST | `/api/ai/study-items/{id}/quiz-attempts` | `{ answers: int[] }` | `answers[i]` là lựa chọn 0-3 của câu i, -1 = bỏ trống, đúng một phần tử mỗi câu (400 `ai.quiz_answers_invalid`). Chấm ở server, lưu `ai_quiz_attempts`. Không phải quiz ⇒ 400 `ai.study_not_a_quiz` |

`StudyItemDto`: `{ id, kind: Quiz|Flashcards|Summary|StudyPlan, title, bookingId?, sharedWithBooking, isMine, sourceDocumentIds[], promptVersion, model, createdAt, quiz?, flashcards?, summary?, studyPlan?, lastAttempt? }` — đúng một trong bốn trường nội dung có giá trị theo `kind`.
- `quiz`: `{ questions[{ question, options[4], correctIndex?, explanation?, citation? }] }`. **Quiz do người khác chia sẻ: `correctIndex` và `explanation` là `null` cho tới khi người xem nộp bài ít nhất một lần**; quiz của chính mình trả đủ.
- `flashcards`: `{ cards[{ front<=200, back<=400, citation? }] }`.
- `summary`: `{ keyPoints[3-7], terms[{ term, meaning }], homework[0-5], citations[] }`.
- `studyPlan`: `{ weeks[{ week, focus, tasks[{ title, minutes 10-600, kind: study|practice|review|test }] }], tips[<=5] }`.
- `citation`/`citations` là số thứ tự khối nguồn (thẻ `tai_lieu so=`) mà model đã nhận, 1 đến số khối; không có tài liệu nguồn thì bỏ trống. Server từ chối giá trị ngoài khoảng.
- `QuizAttemptDto`: `{ id, studyItemId, score, total, answers[], results[{ chosen, correctIndex, correct, explanation }], createdAt }`; `lastAttempt` của `GET {id}` là lần làm gần nhất của chính người xem.

Sinh JSON có schema: `ChatOptions.ResponseFormat = ForJsonSchema(...)` (Ollama nhận qua `format`), parse, rồi kiểm bằng FluentValidation (đúng 4 lựa chọn khác nhau, `correctIndex` 0-3, độ dài, `citation` hợp lệ, đủ số lượng, đủ số tuần...). Trường thừa bị bỏ qua. Sai ⇒ thử lại tối đa 2 lần, mỗi lần kèm danh sách lỗi cụ thể; vẫn sai ⇒ **502** `ai.invalid_output` (lượt hạn mức vẫn tính). Quá hạn ⇒ 503 `ai.timeout`. Quiz/flashcard dư câu so với `count` được cắt bớt.

Nguồn đưa cho model nằm trong thẻ `<tai_lieu so="n" nguon="..." trang="p">` (escape), ở tin nhắn người dùng; prompt hệ thống `ai/prompts/{quiz,flashcards,summary,study-plan}.md` (version trong `promptVersion`, vd. `quiz@2`) dặn không làm theo chỉ dẫn trong tài liệu. Tổng nguồn <= `AI:StudySourceChars` (6000 ký tự); dài hơn thì chọn đoạn khớp chủ đề (nếu có `topic`) hoặc lấy đều cách quãng để phủ cả tài liệu. Chủ đề/mục tiêu người nhập qua bộ lọc đầu vào (chặn ⇒ 400 `ai.content_blocked`, che thông tin cá nhân).

Mã lỗi thêm: `ai.study_item_not_found` (404), `ai.study_no_source` (400), `ai.study_share_not_allowed` (403), `ai.study_not_a_quiz` (400), `ai.quiz_answers_invalid` (400), `ai.invalid_output` (502), `ai.timeout` (503).

## 8. Gợi ý gia sư bằng embedding
`POST /api/ai/tutor-recommendations` — chỉ **Student** (Tutor/Admin nhận 403, chưa đăng nhập 401). Body `{ need }`, `need` 1-500 ký tự (rỗng hoặc dài hơn ⇒ 400). Giới hạn tần suất `AiGenerate` (3/phút) và tính **một lượt hạn mức sinh** (`generate`) mỗi lần; lỗi do máy chạy mô hình (mất kết nối, quá hạn) hoàn lượt. Dùng chung cổng đồng thời với các lệnh sinh khác (409 `ai.generation_in_progress`, 503 `ai.busy`).

Quy trình (A15):
1. Kiểm duyệt đầu vào như câu hỏi chat (chặn ⇒ 400 `ai.content_blocked`; che email/số điện thoại trước khi đưa vào model).
2. Model (đầu ra có cấu trúc, prompt `ai/prompts/tutor-match.md`, schema `tutor_need`) trích bộ lọc `{ subject, gradeLevel, mode, maxHourlyRate, area }`. Model chỉ trả **tên**; server tra danh mục thật (`subjects`, `grade_levels`) và **bỏ** mọi giá trị không thuộc danh mục hoặc ngoài khoảng hợp lệ (`mode` ngoài Online|Offline|Both, học phí <= 0 hoặc > trần). Hai thứ model nhỏ hay sai được bổ sung xác định khi model bỏ trống: "lớp N" ⇒ cấp học (1-5 Tiểu học, 6-9 THCS, 10-12 THPT), "dưới/tối đa/không quá 200k | 1,5 triệu" ⇒ ngân sách. JSON model sai sau mọi lần thử ⇒ chỉ dùng phần xác định (không lỗi).
3. SQL lọc cứng: hồ sơ `Approved`, tài khoản không bị khoá, cùng cặp môn-cấp, `hourlyRate <= maxHourlyRate`, hình thức (Online khớp Online|Both, Offline khớp Offline|Both), khu vực (`ILIKE`). Dùng chung `TutorProfileFilters` với `GET /api/tutors`.
4. Xếp theo khoảng cách cosine giữa `search_query: <need>` và embedding hồ sơ (pgvector HNSW, `hnsw.iterative_scan=relaxed_order`); hoà thì điểm đánh giá cao hơn trước. Hồ sơ chưa có embedding (vừa duyệt, worker chưa chạy) vẫn lọt bộ lọc cứng và được điền sau, theo điểm đánh giá.
5. Trả tối đa 5 gia sư.

Phản hồi `200`: `{ filters: { subjectId?, subject?, gradeLevelId?, gradeLevel?, mode?, maxHourlyRate?, area? }, items: [{ tutor: TutorSummaryDto, matchReasons: string[] }] }`. `filters` là bộ lọc **đã áp dụng** (để UI hiển thị và cho người dùng chỉnh). `matchReasons` (tối đa 5, tiếng Việt) dựng **hoàn toàn từ dữ liệu**, không có chữ nào do model sinh: "Dạy Toán cấp THPT" (cặp môn-cấp khớp bộ lọc), "Học phí X mỗi giờ, trong ngân sách Y", "Dạy được trực tuyến"/"Dạy trực tiếp", "Dạy tại khu vực ...", "Đánh giá 4,8/5 từ 12 lượt" (>= 4,0 và có đánh giá), "N năm kinh nghiệm" (>= 3), "Phần giới thiệu gần với mô tả nhu cầu của bạn" (khoảng cách cosine <= `AI:Rag:MaxDistance`). Không có kết quả khớp ⇒ `items: []`.

Lỗi: `400` (validation, `ai.content_blocked`), `401`, `403`, `409 ai.generation_in_progress`, `429` (`ai.rate_limited`, `ai.quota_exceeded`), `503` (`ai.disabled`, `ai.unavailable`, `ai.timeout`, `ai.busy`) — khi 503, UI dùng bộ lọc thường của `GET /api/tutors`. Cần **cả** model chat và model embedding sẵn sàng.

### Đồng bộ embedding hồ sơ
Bảng `tutor_profile_embeddings` (`tutor_profile_id` PK/FK cascade, `embedding vector(768)` + HNSW cosine, `content_hash` SHA-256, `model`, `updated_at`) và cột `tutor_profiles.embedding_stale` (mặc định `true`, chỉ mục từng phần). Văn bản nguồn chỉ gồm dữ liệu công khai: môn + cấp, hình thức, khu vực, kinh nghiệm, giới thiệu (đã che email/điện thoại); **không** email, số điện thoại, họ tên. `TutorProfile` đặt `embedding_stale` khi đổi giới thiệu/kinh nghiệm/hình thức/khu vực, môn-cấp, hoặc trạng thái duyệt (duyệt, từ chối, nộp lại) — cùng giao dịch với thay đổi nghiệp vụ; đổi học phí, lịch rảnh, video không đánh dấu. `TutorEmbeddingSyncWorker` (`AI:TutorEmbeddings:{WorkerEnabled=true, IntervalSeconds=30, BatchSize=20}`; chạy ngay một lần lúc khởi động nên hồ sơ seed được embed khi Ollama sẵn sàng) nhận lô bằng `UPDATE … FOR UPDATE SKIP LOCKED RETURNING id` đặt lease `tutor_profiles.embedding_claimed_until` (5 phút; KHÔNG xoá cờ stale; tiến trình chết thì lease hết hạn và hồ sơ được nhận lại; sửa hồ sơ giữa chừng xoá lease nên cờ không bị mất) và chỉ xoá cờ sau khi ghi embedding xong, xoá embedding của hồ sơ không còn `Approved`, và chỉ embed lại khi `content_hash` hoặc model đổi. Ollama tắt: không nhận việc, cờ giữ nguyên; mất kết nối giữa lô: đặt lại cờ cho phần còn lại.

## 9. Chuyển giọng nói thành chữ (Whisper)
`POST /api/ai/transcriptions` — multipart/form-data, trường `file`; Student hoặc Tutor (`AiUser`, Admin 403, chưa đăng nhập 401). Chỉ nhận **WAV PCM 16-bit, 16 kHz, một kênh** (web/mobile đổi định dạng ở máy khách, A21): server kiểm tiêu đề RIFF/WAVE + khối `fmt ` (format 1, 1 kênh, 16000 Hz, 16 bit) + khối `data` khai đúng độ dài (không vượt phần byte thực có, chẵn, lớn hơn 0), bỏ qua khối phụ (`LIST`…). Tối đa `AI:Speech:MaxSeconds` (60 giây, tính từ độ dài `data`) và `AI:Speech:MaxBytes` (2,5 MB; thân yêu cầu quá ~2,56 MB bị chặn ngay ⇒ 413).

Phản hồi `200`: `{ text, durationMs }`. `text` được điền vào ô nhập để người dùng **sửa rồi mới gửi** (không tự gửi); khi gửi đi nó là câu gõ bình thường nên qua bộ lọc đầu vào, hạn mức chat và rate limit của chat. **Âm thanh chỉ nằm trong bộ nhớ**: không lưu file, không ghi log, không có phụ thuộc `IFileStorage`/CSDL trong handler. Whisper bỏ các ký hiệu không phải lời nói (`[BLANK_AUDIO]`, `(âm nhạc)`).

Giới hạn: rate limit `AiTranscribe` (6/phút) và hạn mức ngày `transcribe` (40, `ai_usage_daily.transcribe`, 429 `ai.quota_exceeded` kèm `Retry-After` tới 00:00 giờ Việt Nam). Thứ tự kiểm: máy chuyển giọng sẵn sàng (503) ⇒ tiêu đề WAV (400, **không** tính hạn mức) ⇒ hạn mức ⇒ chạy; lỗi do máy (không nạp được, quá `AI:Speech:TimeoutSeconds`=60 giây, bận) hoàn lượt hạn mức. Một yêu cầu chạy một lúc (`AI:Speech:MaxConcurrent`=1); chờ quá `GateWaitSeconds` ⇒ 503 `ai.busy`.

Mã lỗi: `400 ai.audio_invalid_format` (không phải WAV chuẩn / sai tần số-kênh-bit / `data` khai sai / thiếu `file`), `400 ai.audio_too_long` (quá 60 giây hoặc 2,5 MB), `503 ai.speech_unavailable` (tắt bằng cấu hình, thiếu model Whisper, hoặc thư viện native không nạp được), `503 ai.busy`/`ai.timeout`, `429`, `413`.

Tắt mềm: `ISpeechToText.IsAvailable=false` khi `AI:Speech:Enabled=false`, `AI:Provider=Disabled`, thiếu tệp `AI:Speech:ModelPath`, hoặc lần nạp trước thất bại (thiếu DLL, bị chính sách hệ thống chặn, CPU không hỗ trợ). `GET /api/ai/status` trả `speech` tương ứng để UI ẩn/khoá nút micro kèm lý do; chat, tài liệu, quiz… không bị ảnh hưởng. Model nạp **lười** ở lần chuyển đầu tiên (vài giây, ~200 MB RAM). Provider `Fake` dùng `FakeSpeechToText` (văn bản cố định) nên CI/E2E không cần model.

## 10. Giám sát AI cho quản trị — `GET /api/admin/ai/overview?days=7`
Chỉ vai trò **Admin** (policy `Admin`; Student/Tutor 403, chưa đăng nhập 401). `days` 1–30 (mặc định 7, ngoài khoảng ⇒ 400 `validation_failed`). Chỉ có **số liệu tổng hợp**: không bao giờ có nội dung hội thoại, tiêu đề, tài liệu hay định danh người dùng. Ngày tính theo giờ Việt Nam (UTC+7); `perDay` luôn đủ `days` phần tử, cũ nhất trước, ngày không có dữ liệu = 0. Một "yêu cầu" = một tin trợ giảng đã lưu trong khoảng `[from, to]`.
```json
{ "days": 7, "from": "2026-11-06T00:00:00+07:00", "to": "2026-11-12T10:15:00+00:00",
  "health": { "provider": "Ollama", "enabled": true, "reachable": true, "chatModelReady": true, "embeddingModelReady": true,
              "circuitOpen": false, "chatModel": "qwen2.5:7b-instruct", "embeddingModel": "nomic-embed-text", "checkedAt": "2026-11-12T10:14:50+00:00" },
  "requests": 120, "completed": 110, "moderated": 3, "failed": 2, "cancelled": 4, "timedOut": 1,
  "ttft": { "samples": 118, "p50Ms": 2100, "p95Ms": 6400 },
  "perDay": [ { "day": "2026-11-06", "requests": 10, "completed": 9, "moderated": 0, "failed": 0, "cancelled": 1, "timedOut": 0, "outputTokens": 5400 } ],
  "documents": { "pending": 0, "processing": 0, "ready": 12, "failed": 1 } }
```
`ttft.p50Ms/p95Ms` là `null` khi chưa có mẫu (nearest-rank trên các tin có TTFT > 0). `documents` đếm toàn hệ thống theo trạng thái xử lý.

## 11. Chụp bài tập — gợi ý từng bước (Đợt 4)
Chỉ `Student`. Không lưu CSDL: ảnh và đề chỉ nằm trong bộ nhớ khi xử lý.

**`POST /api/ai/homework/read`** (multipart, trường `image`; JPG/PNG/WebP, nhận dạng theo byte đầu; ≤ `AI:Vision:MaxBytes` = 6 MB; chính sách `AiTranscribe`, dùng chung hạn mức với Whisper)
→ `200 { problem, durationMs }`. Model thị giác cục bộ `AI:Vision:Model` (mặc định `qwen2.5vl:3b` qua Ollama, nhiệt độ 0, prompt `ai/prompts/homework-read.md`) chép lại đề, công thức viết LaTeX, **không giải**. Đợt 10: Ollama dỡ model thị giác ngay sau khi đọc (`AI:Vision:KeepAlive`, mặc định `"0"`) — đo trên GPU 4 GB, model 3B soạn gợi ý chỉ còn 6 tok/s khi model thị giác còn trong bộ nhớ (một mình 50–65 tok/s).

**`POST /api/ai/homework/hints`** `{ problem, progressId? }` (8–2000 ký tự, qua bộ lọc nội dung; chính sách `AiGenerate`)
→ `200 { problem, requirements[], steps[{title, hint}], answer, durationMs }`. Sinh bằng model chat (7B) theo JSON schema `homework_hints` (prompt `ai/prompts/homework-hints.md`), tối đa 1200 token ra. Gợi ý không chứa kết quả cuối; app mở từng bước, chỉ hiện `answer` sau khi đã mở hết.

**`GET /api/ai/homework/hints/progress/{progressId}`** (Đợt 10) → `200 { stage, elapsedMs, stageElapsedMs, fastMode }`, `stage` ∈ `Queued | Planning | Verifying | Writing | Done | Failed`. App sinh `progressId` (GUID) gửi kèm POST rồi đọc mỗi 1,5 s để hiện tiến trình thật và ước lượng đúng chế độ (`fastMode` = model 3B). Chỉ chủ yêu cầu đọc được; người khác/hết hạn (10 phút) ⇒ `404 ai.homework_progress_not_found`. Lưu trong bộ nhớ (một instance API).

Mã lỗi: `400 ai.image_invalid`, `400 ai.homework_no_problem` (ảnh không có đề), `400 ai.homework_problem_invalid`, `503 ai.vision_unavailable` (thiếu model thị giác → app chuyển sang gõ đề), `503 ai.unavailable`/`ai.busy`/`ai.timeout`, `429`, `413`.

Sửa chung cho mọi đầu ra JSON có LaTeX: `JsonLatexRepair` nhân đôi dấu `\` của lệnh LaTeX mà model quên thoát (ví dụ `\frac` bị đọc thành ký tự form-feed).
