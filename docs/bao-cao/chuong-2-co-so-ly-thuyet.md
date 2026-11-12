# Chương 2. Cơ sở lý thuyết và công nghệ sử dụng

Chương này trình bày các khái niệm và công nghệ nền tảng. Với mỗi mục, phần cuối nêu ngắn gọn cách đề tài áp dụng (kèm ADR liên quan) để người đọc nối lý thuyết với thiết kế ở Chương 3.

## 2.1. Kiến trúc phần mềm

### 2.1.1. Clean Architecture

Clean Architecture [1] tổ chức mã thành các vòng đồng tâm, trong đó phụ thuộc mã nguồn chỉ hướng vào trong: quy tắc nghiệp vụ không biết gì về cơ sở dữ liệu, giao diện hay framework. Đề tài dùng bốn lớp với chiều phụ thuộc `Domain <- Application <- Infrastructure, Api`:

- `Domain`: thực thể, enum, ngoại lệ miền; không phụ thuộc thư viện nào.
- `Application`: các use case dưới dạng Command/Query và Handler, DTO, validator, interface cho dịch vụ ngoài.
- `Infrastructure`: EF Core, Identity, JWT, VNPay, SMTP, lưu tệp, Ollama, Whisper.net, background worker.
- `Api`: Minimal API endpoint, SignalR hub, cấu hình khởi động.

Chiều phụ thuộc được giữ bằng test kiến trúc (NetArchTest) nên vi phạm làm hỏng build (ADR 0001).

### 2.1.2. CQRS nhẹ và mẫu Result

CQRS tách thao tác ghi (Command) khỏi thao tác đọc (Query). Đề tài không tách hai CSDL mà chỉ tách ở mức mã: mỗi use case là một `record` Command hoặc Query cùng Handler và Validator, gửi qua thư viện Mediator dựa trên source generator (không reflection lúc chạy). Lỗi nghiệp vụ trả về bằng kiểu `Result`/`Error` thay vì ném ngoại lệ, và endpoint ánh xạ sang mã HTTP cùng `ProblemDetails` (ADR 0003). Nhờ vậy endpoint chỉ nhận request, gửi lệnh và trả kết quả, đúng quy tắc của dự án.

## 2.2. Nền tảng backend

### 2.2.1. ASP.NET Core và Minimal API

ASP.NET Core 10 là framework web mã nguồn mở của .NET. Minimal API cho phép khai báo endpoint gọn bằng hàm, gom theo nhóm; kết hợp với `RequireAuthorization` và policy để phân quyền theo vai trò. API được mô tả bằng OpenAPI và hiển thị qua Scalar; client TypeScript của web được sinh từ đặc tả này nên hợp đồng giữa backend và web luôn khớp.

### 2.2.2. Xác thực: Identity, JWT và refresh token xoay vòng

JSON Web Token (JWT) [2] là chuẩn token tự chứa, có chữ ký, dùng để truyền các claim giữa các bên. Đề tài dùng ASP.NET Core Identity để băm mật khẩu, khoá tài khoản khi nhập sai và sinh token xác nhận. Access token JWT có hạn 15 phút; refresh token là chuỗi mờ, lưu băm trong CSDL và **xoay vòng** mỗi lần dùng, có khái niệm "họ token" để thu hồi cả họ khi phát hiện dùng lại token cũ (ADR 0002). Web giữ access token trong bộ nhớ và refresh token trong `localStorage` (ADR 0010); mobile giữ refresh token trong kho khoá của hệ điều hành bằng `flutter_secure_storage` (ADR 0011).

### 2.2.3. Truy cập dữ liệu: Entity Framework Core và PostgreSQL

PostgreSQL là hệ quản trị CSDL quan hệ mã nguồn mở. Đề tài dùng ba tính năng đáng chú ý:

- **Exclusion constraint** với kiểu khoảng thời gian: ràng buộc ở mức CSDL rằng hai buổi học của cùng một gia sư (hoặc học viên) không được chồng giờ. Đây là chốt chặn cuối cùng ngay cả khi hai giao dịch đồng thời cùng qua được bước kiểm tra trong mã (ADR 0004) [8].
- **Concurrency token `xmin`** để phát hiện sửa đồng thời trên đặt lịch và hồ sơ gia sư.
- **Mức cô lập giao dịch** và khoá dòng (`FOR UPDATE`, advisory lock) để xử lý callback thanh toán lặp và thao tác song song trên ví.

Mọi thay đổi schema đi qua EF Core migration; dự án cấm sửa schema bằng SQL thô lúc khởi động. Tại thời điểm viết, kho có 18 migration (từ `InitialSchema` đến `Phase8DocumentUniqueSha`).

### 2.2.4. Tìm kiếm vector với pgvector và HNSW

pgvector [9] là extension của PostgreSQL bổ sung kiểu `vector` và các toán tử khoảng cách (L2, cosine, tích vô hướng). Để tìm lân cận gần đúng nhanh, pgvector hỗ trợ chỉ mục HNSW (Hierarchical Navigable Small World) [10], một đồ thị nhiều tầng cho phép tìm k lân cận gần nhất với độ phức tạp xấp xỉ logarit. Đề tài lưu embedding 768 chiều trong bảng `document_chunks` với chỉ mục HNSW `vector_cosine_ops` (m = 16, ef_construction = 64), tạo bằng migration (ADR 0013). Vì dùng chung PostgreSQL nên bộ lọc phân quyền (tài liệu của ai) và truy vấn vector nằm trong cùng một câu lệnh, không cần CSDL vector riêng.

## 2.3. Giao tiếp thời gian thực

### 2.3.1. SignalR

SignalR là thư viện của ASP.NET Core cho giao tiếp hai chiều thời gian thực, tự chọn phương thức truyền tốt nhất (WebSocket, SSE hoặc long polling) [11]. Đề tài có ba hub có kiểu: `/hubs/chat`, `/hubs/notifications`, `/hubs/classroom`. Nguyên tắc quan trọng là **lưu trước, phát sau commit**: handler chỉ xếp sự kiện vào hàng đợi; một interceptor của EF Core chạy hàng đợi khi giao dịch commit thành công, nên không bao giờ phát sự kiện cho dữ liệu bị rollback (ADR 0008). Web và mobile (qua `signalr_netcore`) dùng chung hub.

### 2.3.2. WebRTC

WebRTC [12] cho phép truyền video, âm thanh và dữ liệu trực tiếp giữa hai trình duyệt hoặc ứng dụng (ngang hàng, P2P). Hai đầu cần trao đổi thông tin kết nối (offer, answer, ứng viên ICE) qua một kênh báo hiệu (signaling) do ứng dụng cung cấp; đề tài dùng chính SignalR hub `/hubs/classroom` làm kênh này, còn luồng media đi thẳng giữa hai client nên máy chủ không xử lý video. Phía client áp dụng mẫu "perfect negotiation" để xử lý xung đột offer đồng thời (ADR 0009).

### 2.3.3. Server-Sent Events cho luồng AI

Câu trả lời của trợ giảng AI được đẩy về client dưới dạng luồng SSE (từng đoạn token), có ping giữ kết nối, huỷ khi client đóng và giới hạn thời gian (ADR 0012).

## 2.4. Ứng dụng khách

### 2.4.1. React và TypeScript

Web dùng React 19 với TypeScript, Vite làm công cụ build, TanStack Query để quản lý dữ liệu từ máy chủ, React Router để định tuyến, Tailwind CSS cùng shadcn/ui cho giao diện [13]. Kiểm thử gồm Vitest (đơn vị), MSW (giả lập API) và Playwright (E2E, kèm kiểm tra khả năng truy cập bằng axe).

### 2.4.2. Flutter

Flutter [14] là bộ công cụ giao diện đa nền tảng của Google, dùng ngôn ngữ Dart. Ứng dụng mobile dùng Riverpod quản lý trạng thái, go_router điều hướng, dio gọi HTTP (kèm cơ chế làm mới token đơn luồng), và mã sinh tự động bằng freezed/json_serializable. Kiểm thử dùng widget test và contract test chạy với API thật.

## 2.5. Mô hình ngôn ngữ lớn chạy cục bộ

### 2.5.1. Mô hình ngôn ngữ lớn và kiến trúc Transformer

Mô hình ngôn ngữ lớn (LLM) dựa trên kiến trúc Transformer [3], dự đoán token kế tiếp từ ngữ cảnh. Thời gian chờ token đầu tiên (TTFT) phụ thuộc chủ yếu vào bước xử lý toàn bộ prompt (prefill), nên tỉ lệ thuận với số token đầu vào; tốc độ sinh các token sau phụ thuộc băng thông bộ nhớ và việc mô hình nằm trên GPU hay CPU. Đây là lý do TTFT trong Chương 4 phụ thuộc mạnh vào số đoạn tài liệu RAG đưa vào prompt.

### 2.5.2. Ollama, lượng tử hoá và Microsoft.Extensions.AI

Ollama là phần mềm chạy LLM cục bộ, cung cấp API HTTP, tự quản lý mô hình ở định dạng lượng tử hoá (giảm độ chính xác trọng số để mô hình vừa bộ nhớ). Đề tài dùng mô hình chat `qwen2.5:7b-instruct` (họ Qwen2.5 [4]) làm mặc định và `nomic-embed-text` [5] cho embedding.

Phía .NET, Application chỉ phụ thuộc `Microsoft.Extensions.AI.Abstractions` với `IChatClient` và `IEmbeddingGenerator`; thư viện OllamaSharp cài hai interface này ở Infrastructure. Cờ cấu hình `AI:Provider` nhận `Ollama`, `Fake` (cho test và CI) hoặc `Disabled`; giá trị khác làm ứng dụng dừng khi khởi động. Endpoint AI phải là địa chỉ cục bộ trừ khi bật cờ cho phép rõ ràng (ADR 0012). Cách tách này giúp đổi nhà cung cấp mà không động tới nghiệp vụ và giúp chạy test không cần GPU.

### 2.5.3. Retrieval-Augmented Generation (RAG)

RAG [6] kết hợp truy xuất thông tin với sinh văn bản: thay vì chỉ dựa vào tri thức đã học, hệ thống tìm các đoạn tài liệu liên quan tới câu hỏi rồi đưa vào prompt để mô hình trả lời dựa trên chúng và trích dẫn nguồn. Quy trình của đề tài (ADR 0013):

1. **Nạp tài liệu**: trích văn bản (PDF, DOCX, ghi chú), chia đoạn khoảng 1500 ký tự chồng 150 ký tự, nhúng bằng `nomic-embed-text` với tiền tố bắt buộc `search_document:` rồi lưu vào pgvector.
2. **Truy xuất**: lọc theo quyền truy cập **trước**, nhúng câu hỏi với tiền tố `search_query:`, lấy top-k theo khoảng cách cosine, sau đó xác nhận bằng từ khoá (lai ngữ nghĩa và từ vựng) để loại đoạn không liên quan.
3. **Sinh có trích dẫn**: prompt đánh số nguồn `[n]`; máy chủ kiểm tra mọi `[n]` trong câu trả lời đều tồn tại, chống trích dẫn bịa.

### 2.5.4. Nhận dạng giọng nói với Whisper

Whisper [7] là mô hình nhận dạng giọng nói đa ngôn ngữ huấn luyện bằng giám sát yếu trên lượng dữ liệu âm thanh lớn. Đề tài dùng Whisper.net (bản gắn kết .NET của whisper.cpp) với mô hình ggml `base`, chạy cục bộ để chuyển câu hỏi bằng giọng nói thành văn bản.

### 2.5.5. An toàn cho ứng dụng LLM

Ứng dụng LLM có các rủi ro riêng như prompt injection (nội dung trong tài liệu hoặc câu hỏi cố ghi đè chỉ dẫn hệ thống), lộ thông tin cá nhân và sinh nội dung không phù hợp. Đề tài đặt bộ lọc đầu vào (`AiInputGuard`: kiểm duyệt, che thông tin cá nhân, chống jailbreak) và đầu ra (`AiOutputGuard`), giới hạn tốc độ và hạn mức ngày theo người dùng, và đo khả năng chống injection trong bộ đánh giá (mục 4.5).

## 2.6. Thanh toán và ví escrow

### 2.6.1. VNPay và IPN

VNPay cung cấp cổng thanh toán với môi trường sandbox. Quy trình: hệ thống tạo URL thanh toán có chữ ký HMAC-SHA512; người dùng thanh toán trên cổng; cổng gọi **IPN** (Instant Payment Notification) tới máy chủ, đây mới là nguồn sự thật về kết quả, trong khi return URL chỉ để hiển thị cho người dùng [15]. IPN có thể được gọi lặp nên xử lý phải idempotent và trả các mã `00/01/02/04/97/99` theo đặc tả. Vì mọi lời gọi tới handler IPN được khoá theo dòng thanh toán, hai IPN song song cùng mã giao dịch chạy tuần tự (ADR 0007).

### 2.6.2. Escrow và ghi sổ kép

Escrow là cơ chế bên thứ ba giữ tiền cho tới khi điều kiện giao dịch được thoả. Đề tài hiện thực ví escrow bằng **sổ cái ghi sổ kép**: mỗi biến động tiền là một `journal` gồm các `entry` có tổng bằng 0, số dư tài khoản của người dùng không âm (ràng buộc CHECK), tài khoản được khoá theo thứ tự id để tránh deadlock (ADR 0006). Tiền chảy qua các trạng thái của từng buổi học: chưa trả, giữ, chờ giải ngân, đã giải ngân hoặc hoàn lại (xem sơ đồ trạng thái ở Chương 3).

## 2.7. Hạ tầng và chất lượng

- **Docker và Docker Compose**: dựng PostgreSQL + pgvector, Mailpit (SMTP giả), Ollama; có thêm cấu hình mạng cô lập `internal: true` để chứng minh AI chạy khi không có Internet.
- **Testcontainers**: tạo PostgreSQL thật cho integration test, tránh khác biệt giữa CSDL giả lập và thật.
- **k6**: công cụ kiểm thử tải, dùng để đo độ trễ API ở các phân vị p50, p95, p99.
- **OWASP Top 10** [16]: danh mục rủi ro bảo mật web phổ biến, là cơ sở của các đợt rà soát bảo mật.
- **GitHub Actions**: CI chạy build, test và lint cho cả ba phần.

Các thành phần dịch vụ ngoài đều nằm sau interface (`IFileStorage`, `IEmailSender`, `IPushSender`, `IPaymentGateway`) và có bản cài cục bộ, để dự án chạy được khi không có tài khoản đám mây nào.

> Các số tham chiếu `[n]` trỏ tới `tai-lieu-tham-khao.md`.
