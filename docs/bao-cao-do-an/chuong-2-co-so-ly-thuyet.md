# Chương 2. Cơ sở lý thuyết và công nghệ

Chương này trình bày các khái niệm và công nghệ nền tảng. Cuối mỗi mục có một đoạn ngắn "Áp dụng trong đề tài", nối lý thuyết với thiết kế ở Chương 3 và chỉ ra ADR liên quan. Số tham chiếu `[n]` trỏ tới danh mục tài liệu tham khảo (`docs/bao-cao/tai-lieu-tham-khao.md`, **[Nhóm bổ sung]** khi hoàn thiện).

## 2.1. Kiến trúc phần mềm và nền tảng .NET

### 2.1.1. Clean Architecture

Clean Architecture [20] tổ chức mã thành các vòng đồng tâm. Vòng trong cùng là **thực thể** (Entities), chứa quy tắc nghiệp vụ cốt lõi ít thay đổi nhất; tiếp theo là **ca sử dụng** (Use Cases), điều phối thực thể để hoàn thành một yêu cầu của người dùng; rồi tới **bộ chuyển đổi giao diện** (Interface Adapters) như controller, presenter, repository; ngoài cùng là **framework và trình điều khiển** (Frameworks & Drivers): CSDL, web framework, thư viện bên ngoài.

Nguyên tắc trung tâm là **quy tắc phụ thuộc** (Dependency Rule): phụ thuộc mã nguồn chỉ được hướng vào trong. Vòng trong không biết tên bất kỳ thứ gì ở vòng ngoài. Khi luồng điều khiển phải đi từ trong ra ngoài (ví dụ ca sử dụng cần lưu dữ liệu), kiến trúc dùng **nguyên lý đảo ngược phụ thuộc** (Dependency Inversion Principle): vòng trong khai báo một interface, vòng ngoài cài đặt interface đó và được "tiêm" vào lúc chạy (dependency injection). Nhờ vậy có thể kiểm thử nghiệp vụ độc lập bằng bản giả của interface và thay hạ tầng (CSDL, nhà cung cấp AI, cổng thanh toán) mà không sửa lõi. Đổi lại, số dự án và lớp trung gian tăng, nên kiến trúc này hợp với hệ thống có nhiều dịch vụ ngoài và vòng đời dài như đề tài.

**Áp dụng trong đề tài.** Backend có bốn dự án, chiều phụ thuộc là `Domain ← Application ← Infrastructure, Api`:

| Dự án | Nội dung |
|---|---|
| `Domain` | Thực thể, value object, enum, sự kiện miền; không phụ thuộc thư viện nào |
| `Application` | Use case dạng Command/Query + Handler, đối tượng truyền dữ liệu (Data Transfer Object, DTO), validator (FluentValidation), interface cho dịch vụ ngoài |
| `Infrastructure` | Entity Framework Core (EF Core) + Npgsql + pgvector, Identity, JWT, VNPay, email, lưu tệp, Ollama, Whisper.net, tác vụ nền |
| `Api` | Minimal API theo nhóm, SignalR hub, cấu hình khởi động, OpenAPI/Scalar |

Chiều phụ thuộc được kiểm bằng test kiến trúc (NetArchTest), vi phạm làm hỏng build (ADR 0001).

### 2.1.2. CQRS nhẹ và mẫu Result

CQRS (Command Query Responsibility Segregation) tách thao tác ghi (Command) khỏi thao tác đọc (Query). Đề tài không tách hai CSDL, chỉ tách ở mức mã: mỗi use case là một `record` Command hoặc Query, kèm Handler và Validator, gửi qua thư viện Mediator dùng source generator (không cần reflection lúc chạy).

Lỗi nghiệp vụ được trả về bằng kiểu `Result<T>`/`Error` thay vì ném ngoại lệ. Endpoint ánh xạ `Error` sang mã trạng thái HTTP (Hypertext Transfer Protocol) và `ProblemDetails` (RFC 9457; RFC – Request for Comments – là loạt tài liệu chuẩn của Internet Engineering Task Force – IETF) (ADR 0003). Nhờ vậy endpoint chỉ làm ba việc: nhận request, gửi lệnh, trả kết quả.

### 2.1.3. ASP.NET Core 10 và Minimal API

ASP.NET Core là framework web mã nguồn mở, đa nền tảng của .NET. Minimal API khai báo endpoint bằng hàm và gom theo nhóm (`MapGroup`). Phân quyền theo vai trò dùng `RequireAuthorization` kết hợp policy; quyền sở hữu tài nguyên được kiểm trong handler để chống lỗi truy cập trực tiếp tài nguyên không kiểm quyền (Insecure Direct Object Reference, IDOR). API được mô tả bằng OpenAPI và hiển thị qua Scalar. Client TypeScript của web được **sinh từ đặc tả OpenAPI**, nên hợp đồng giữa backend và web luôn khớp.

### 2.1.4. REST, xác thực JWT và refresh token xoay vòng

REST (Representational State Transfer) là phong cách kiến trúc cho hệ thống phân tán trên web do Fielding đề xuất [3]. Một API theo REST coi mọi thứ là **tài nguyên** có định danh thống nhất (Uniform Resource Identifier, URI) và thao tác qua giao diện thống nhất của HTTP: `GET` để đọc, `POST` để tạo, `PUT`/`PATCH` để sửa, `DELETE` để xoá; kết quả báo bằng mã trạng thái (200, 201, 400, 401, 403, 404, 409…). Ràng buộc quan trọng nhất với đề tài là **không trạng thái** (stateless): mỗi yêu cầu tự mang đủ thông tin để máy chủ xử lý, máy chủ không giữ phiên đăng nhập trong bộ nhớ. Ràng buộc này cho phép chạy nhiều instance API sau bộ cân bằng tải và là lý do dùng token thay cho phiên lưu trên máy chủ.

JSON Web Token (JWT, RFC 7519) [12] là token tự chứa gồm ba phần mã hoá base64url, nối bằng dấu chấm: **header** (thuật toán ký), **payload** (các claim như `sub` – định danh người dùng, `role`, `exp` – thời điểm hết hạn, `iat` – thời điểm phát hành) và **chữ ký**. Máy chủ kiểm chữ ký và `exp` mà không cần tra CSDL, nên xác thực nhanh. Client gửi token trong header `Authorization: Bearer <token>` theo RFC 6750 [11]. Nhược điểm là token đã phát thì không thu hồi được trước hạn, nên access token phải có hạn ngắn.

Để không bắt người dùng đăng nhập lại sau mỗi lần access token hết hạn, khung OAuth 2.0 [10] đưa ra **refresh token**: một chứng từ sống lâu hơn, chỉ dùng để đổi lấy access token mới. Vì refresh token có giá trị cao, thực hành bảo mật hiện hành của OAuth 2.0 (RFC 9700) [17] khuyến nghị **xoay vòng**: mỗi lần dùng, máy chủ phát refresh token mới và vô hiệu token cũ; nếu một token đã bị thay thế lại được gửi tới, máy chủ coi đó là dấu hiệu bị đánh cắp và thu hồi cả chuỗi token của phiên đó.

**Áp dụng trong đề tài.** Đề tài dùng ASP.NET Core Identity để băm mật khẩu, khoá tài khoản khi nhập sai và sinh mã xác nhận email.

- **Access token**: JWT có hạn 15 phút.
- **Refresh token**: chuỗi ngẫu nhiên, chỉ lưu bản băm trong CSDL. Token **xoay vòng** sau mỗi lần dùng. Các token cùng một phiên tạo thành "họ token"; khi một token cũ bị dùng lại (dấu hiệu bị đánh cắp), cả họ bị thu hồi (ADR 0002).
- **Ứng dụng di động** giữ token trong kho khoá của hệ điều hành bằng `flutter_secure_storage` (ADR 0011). Web có thể dùng cookie HttpOnly cho refresh token (ADR 0017).

## 2.2. Cơ sở dữ liệu: PostgreSQL và pgvector

### 2.2.1. PostgreSQL và Entity Framework Core

PostgreSQL là hệ quản trị CSDL quan hệ mã nguồn mở. Đề tài truy cập qua EF Core (Npgsql) và dùng thêm các tính năng sau:

- **Exclusion constraint** trên kiểu khoảng thời gian `tstzrange` [30]: CSDL đảm bảo hai buổi học của cùng một gia sư (hoặc học viên) không chồng giờ. Đây là chốt chặn cuối khi hai yêu cầu đặt lịch đồng thời cùng qua bước kiểm tra trong mã (ADR 0004).
- **Concurrency token `xmin`** để phát hiện sửa đồng thời.
- **Khoá dòng** (`FOR UPDATE`) và advisory lock cho thông báo kết quả thanh toán tức thời (Instant Payment Notification, IPN) bị gọi lặp và thao tác song song trên ví.
- **Migration là con đường duy nhất để đổi schema.** Dự án cấm `ExecuteSqlRaw` để `ALTER TABLE` lúc khởi động (lỗi của bản cũ).

Dữ liệu thời gian lưu theo giờ phối hợp quốc tế (Coordinated Universal Time, UTC) (`DateTimeOffset`) và hiển thị theo múi giờ `Asia/Ho_Chi_Minh`. Tiền dùng kiểu `decimal` (số nguyên VND), không dùng `double`.

### 2.2.2. Tìm kiếm vector với pgvector và HNSW

**Embedding** là phép biểu diễn một đoạn văn bản thành một vector số thực nhiều chiều sao cho các đoạn có nghĩa gần nhau thì vector nằm gần nhau. Ý tưởng học biểu diễn phân tán này được phổ biến từ word2vec [24], nơi vector của từ được học từ ngữ cảnh xuất hiện; các mô hình embedding câu hiện nay, như `nomic-embed-text` [25] mà đề tài dùng, dựa trên Transformer và cho một vector cố định cho cả đoạn văn. Nhờ embedding, tìm kiếm theo **nghĩa** thay cho khớp từ khoá: câu hỏi "cách tính biệt thức" vẫn tìm được đoạn ghi "Δ = b² − 4ac".

Độ gần giữa hai vector thường đo bằng **độ tương đồng cosine** [19], tức cosin của góc giữa chúng:

EQ: cos(u, v) = (u · v) / (‖u‖ · ‖v‖) = Σᵢ uᵢvᵢ / (√(Σᵢ uᵢ²) · √(Σᵢ vᵢ²)) | (2.1)

Giá trị nằm trong [−1, 1], càng gần 1 càng giống nhau; cosine bỏ qua độ dài vector nên không thiên vị đoạn văn dài. pgvector dùng **khoảng cách cosine** d(u, v) = 1 − cos(u, v), nên "gần nhất" là d nhỏ nhất.

Tìm chính xác k lân cận gần nhất phải so câu hỏi với mọi vector, chi phí O(N·d) với N vector d chiều, quá chậm khi N lớn. Vì vậy hệ thống dùng tìm **lân cận gần đúng** (Approximate Nearest Neighbor, ANN): chấp nhận đôi khi bỏ sót một kết quả để đổi lấy tốc độ. Chất lượng của ANN đo bằng **recall@k**, tỉ lệ kết quả đúng nằm trong k kết quả trả về:

EQ: Recall@k = |R ∩ Tₖ| / |R| | (2.2)

trong đó R là tập đoạn thật sự liên quan và Tₖ là k đoạn hệ thống trả về.

pgvector [28] là extension của PostgreSQL, thêm kiểu `vector` và các toán tử khoảng cách (L2, cosine, tích vô hướng). Chỉ mục HNSW (Hierarchical Navigable Small World) [18] là một đồ thị nhiều tầng: tầng trên thưa, nối các điểm xa nhau để "nhảy" nhanh tới đúng vùng; tầng dưới dày, để tinh chỉnh. Truy vấn bắt đầu ở tầng cao nhất, đi tham lam tới đỉnh gần câu hỏi nhất rồi xuống tầng dưới, nên độ phức tạp xấp xỉ logarit theo N. Hai tham số chính là số cạnh mỗi đỉnh (`m`) và kích thước danh sách ứng viên khi tìm (`ef_search`); tăng chúng thì recall cao hơn nhưng chậm và tốn bộ nhớ hơn.

**Áp dụng trong đề tài.** Embedding 768 chiều được lưu trong bảng `document_chunks`, chỉ mục HNSW `vector_cosine_ops` tạo bằng migration (ADR 0013). Vì vector nằm chung PostgreSQL, bộ lọc phân quyền ("tài liệu của ai") và truy vấn vector nằm trong cùng một câu truy vấn SQL (Structured Query Language), không cần CSDL vector riêng. Gợi ý gia sư bằng ngôn ngữ tự nhiên cũng dùng embedding hồ sơ gia sư theo cách này.

## 2.3. Giao tiếp thời gian thực: SignalR và WebRTC

### 2.3.1. SignalR

HTTP truyền thống theo mô hình yêu cầu – phản hồi: máy chủ chỉ trả lời khi client hỏi, nên không tự đẩy được tin nhắn mới hay thông báo. **WebSocket** (RFC 6455) [2] giải quyết việc này: client mở một yêu cầu HTTP có header `Upgrade: websocket`, máy chủ đồng ý bằng mã 101, từ đó cùng một kết nối TCP (Transmission Control Protocol) trở thành kênh **song công** (full-duplex) truyền các khung dữ liệu nhỏ theo cả hai chiều, chi phí mỗi tin rất thấp.

SignalR là thư viện của ASP.NET Core xây trên nền đó cho giao tiếp hai chiều thời gian thực. Nó tự chọn phương thức truyền tốt nhất mà hai bên hỗ trợ: WebSocket, Server-Sent Events hoặc long polling [23]. Lập trình viên làm việc với **hub**: client gọi phương thức của hub như gọi hàm từ xa (Remote Procedure Call, RPC), và máy chủ gọi ngược lại phương thức của client. Hub hỗ trợ **nhóm** (group) để gửi tới mọi kết nối của một phòng học, và gửi theo người dùng để một tài khoản đăng nhập trên nhiều thiết bị đều nhận được.

**Áp dụng trong đề tài.** Có các hub có kiểu `/hubs/chat`, `/hubs/notifications` và `/hubs/classroom`. Web dùng thư viện `@microsoft/signalr`, ứng dụng Flutter dùng `signalr_netcore`, và cả hai dùng chung hub. Nguyên tắc **lưu trước, phát sau commit**: handler chỉ xếp sự kiện vào hàng đợi, interceptor của EF Core phát chúng khi giao dịch commit thành công, nên không bao giờ phát sự kiện cho dữ liệu đã rollback (ADR 0008).

Trong lớp học, hub `/hubs/classroom` mang những việc sau:

- tín hiệu WebRTC;
- bảng trắng;
- đồng hồ giải lao: máy chủ giữ mốc thời gian, client tự đếm;
- cảm xúc và mức hiểu bài;
- câu hỏi và bảng xếp hạng kiểm tra nhanh.

### 2.3.2. WebRTC: P2P và mesh

WebRTC [37] truyền âm thanh, video và dữ liệu trực tiếp giữa các thiết bị theo kiểu ngang hàng (peer-to-peer, P2P), có mã hoá bắt buộc (DTLS-SRTP: Datagram Transport Layer Security – Secure Real-time Transport Protocol). Thiết lập một cuộc gọi gồm ba bước:

1. **Báo hiệu.** Hai đầu trao đổi *offer* và *answer* ở định dạng SDP (Session Description Protocol, mô tả codec, độ phân giải, khoá mã hoá) qua một kênh do ứng dụng tự cung cấp; WebRTC không quy định kênh này.
2. **Tìm đường nối.** Giao thức ICE (Interactive Connectivity Establishment) [14] thu thập các *ứng viên* địa chỉ: địa chỉ trong mạng nội bộ (host), địa chỉ công khai do máy chủ STUN (Session Traversal Utilities for NAT; NAT – Network Address Translation – là cơ chế chuyển đổi địa chỉ mạng) cho biết (server-reflexive), và địa chỉ chuyển tiếp trên máy chủ TURN (Traversal Using Relays around NAT) (relay). Hai bên thử ghép từng cặp ứng viên và chọn cặp tốt nhất nối được. TURN chỉ dùng khi hai đầu nằm sau NAT hoặc tường lửa không cho nối thẳng.
3. **Truyền media** trực tiếp giữa hai đầu qua cặp địa chỉ đã chọn.

Khi có n người cùng gọi, kiến trúc **mesh** nối từng cặp với nhau. Số kết nối và số luồng mỗi máy phải gửi tăng nhanh theo n:

EQ: C(n) = n(n − 1) / 2;   U(n) = n − 1 | (2.3)

với C(n) là tổng số kết nối P2P và U(n) là số luồng video mỗi máy phải mã hoá và tải lên. Với n = 5 có 10 kết nối và mỗi máy gửi 4 luồng; với n = 10 đã là 45 kết nối và 9 luồng, vượt khả năng tải lên của điện thoại. Kiến trúc **SFU** (Selective Forwarding Unit) khắc phục bằng cách mỗi máy chỉ gửi một luồng lên máy chủ, máy chủ chuyển tiếp cho người khác, đổi lại phải có máy chủ media.

**Áp dụng trong đề tài.**

- **Buổi 1-1** dùng kết nối P2P. Báo hiệu đi qua SignalR; client áp dụng mẫu *perfect negotiation* để xử lý hai offer đến cùng lúc (ADR 0009). Đợt 0 sửa lỗi hai thiết bị cùng tài khoản giành nhau video.
- **Lớp nhóm** (1 gia sư + tối đa 4 học viên) dùng **mesh**: mỗi cặp người tham gia có một kết nối riêng (ADR 0023). Mesh không cần máy chủ media nhưng chi phí tăng theo bình phương số người. Với 5 người, mỗi máy gửi 4 luồng video, nên giới hạn được đặt ở 5. Muốn lớp đông hơn phải dùng SFU (mục 5.2).

### 2.3.3. Server-Sent Events cho luồng AI

Câu trả lời của trợ giảng được đẩy về client dạng luồng Server-Sent Events (SSE) theo từng đoạn token. Luồng có ping giữ kết nối, tự huỷ khi client đóng và có giới hạn thời gian (ADR 0012). Ứng dụng hiển thị hiệu ứng "chạy chữ" và vẽ công thức LaTeX ngay khi đoạn văn hoàn chỉnh.

## 2.4. Ứng dụng khách: Flutter và React

### 2.4.1. Flutter

Flutter [7] là bộ công cụ giao diện đa nền tảng của Google, viết bằng Dart. Kiến trúc Flutter gồm ba tầng [6]: **framework** viết bằng Dart (widget, bố cục, cử chỉ, hoạt hoạ), **engine** viết bằng C++ chịu trách nhiệm vẽ đồ hoạ và chạy mã Dart, và **embedder** riêng cho từng nền tảng (Android, iOS, web, desktop) nối engine với hệ điều hành. Flutter tự vẽ toàn bộ giao diện bằng engine riêng, không dùng widget gốc của hệ điều hành, nên giao diện giống hệt nhau trên mọi máy và kiểm thử được bằng ảnh golden.

Giao diện Flutter là **khai báo**: mỗi widget là một mô tả bất biến của một phần màn hình, được tính lại từ trạng thái hiện tại (giao diện = f(trạng thái)). Khi trạng thái đổi, framework dựng lại cây widget, so với cây phần tử (element) đang có và chỉ cập nhật những đối tượng vẽ (render object) thực sự thay đổi. Khi phát triển, mã Dart chạy theo kiểu biên dịch tức thời (Just-In-Time, JIT) để có *hot reload*; bản phát hành được biên dịch trước (Ahead-Of-Time, AOT) ra mã máy, nên khởi động nhanh và mượt.

**Áp dụng trong đề tài** (ứng dụng "Gia Sư Việt", trọng tâm của đồ án):

| Nhu cầu | Thư viện |
|---|---|
| Trạng thái | Riverpod (riverpod_generator) |
| Điều hướng | go_router (nhánh theo vai trò học viên/gia sư) |
| HTTP | dio, có cơ chế làm mới token đơn luồng |
| Dữ liệu | freezed, json_serializable (mã sinh tự động) |
| Thời gian thực | signalr_netcore |
| Video | flutter_webrtc |
| Ghi âm lời giảng | record (PCM – Pulse-Code Modulation, 16 kHz) |
| Công thức toán | flutter_math_fork |
| Thanh toán | webview_flutter (cổng VNPay/giả lập) |
| Giao diện | Hệ thiết kế "Vở ô li" (ADR 0026): giấy kẻ ô, lề đỏ, mực tím, font Be Vietnam Pro và Patrick Hand đóng gói offline, icon Phosphor |

Kiểm thử gồm unit/widget test, ảnh golden ở 360 dp cho hai chế độ sáng/tối, contract test với API thật, và **integration_test** chạy kịch bản demo trên máy ảo Android (Đợt 13).

### 2.4.2. React và TypeScript

React [21] là thư viện JavaScript xây giao diện web từ các **component**: hàm nhận dữ liệu đầu vào (props) và trả về mô tả giao diện. Cũng như Flutter, React theo mô hình khai báo và **luồng dữ liệu một chiều**: dữ liệu đi từ component cha xuống con, thay đổi đi ngược lên qua hàm callback. Khi trạng thái đổi, React tính lại cây giao diện ảo, so với lần trước (reconciliation) và chỉ áp phần khác biệt vào cây DOM (Document Object Model) thật. Trạng thái cục bộ và tác dụng phụ được quản lý bằng *hooks* (`useState`, `useEffect`…). TypeScript bổ sung kiểu tĩnh, giúp phát hiện lỗi sai hợp đồng dữ liệu ngay lúc biên dịch.

Web dùng React 19 + TypeScript, Vite, TanStack Query (dữ liệu máy chủ), React Router, Tailwind CSS và shadcn/ui. Theo góp ý của giảng viên, web giữ mức cơ bản: trang công khai, học viên, trang tối giản cho gia sư và trang quản trị. Từ Đợt 11, web chỉ đồng bộ màu, font và logo với ứng dụng. Kiểm thử gồm Vitest, MSW (Mock Service Worker, giả lập API) và Playwright (E2E kèm kiểm tra khả năng truy cập bằng axe).

## 2.5. Trí tuệ nhân tạo chạy cục bộ

### 2.5.1. Mô hình ngôn ngữ lớn

Mô hình ngôn ngữ lớn (Large Language Model, LLM) dựa trên kiến trúc Transformer [35]. Văn bản được tách thành **token** (từ hoặc mảnh từ), mỗi token ánh xạ thành vector; các lớp **tự chú ý** (self-attention) cho mỗi token "nhìn" mọi token trước nó để tổng hợp ngữ cảnh. Mô hình sinh văn bản theo kiểu **tự hồi quy**: dự đoán phân phối xác suất của token kế tiếp, chọn một token (theo nhiệt độ lấy mẫu), nối vào chuỗi rồi lặp lại. Mô hình đủ lớn có khả năng **học trong ngữ cảnh** [1]: chỉ cần mô tả nhiệm vụ và vài ví dụ trong prompt là làm được việc mới mà không cần huấn luyện lại. Đề tài dựa vào khả năng này để dùng một mô hình chung cho trợ giảng, soạn câu hỏi, tóm tắt và đọc đề. Số token mô hình xem được cùng lúc (cửa sổ ngữ cảnh) có hạn, nên ngữ cảnh đưa vào phải chọn lọc.

Hai đại lượng quyết định trải nghiệm:

- **Thời gian tới token đầu tiên (Time To First Token, TTFT).** Phụ thuộc chủ yếu vào bước xử lý toàn bộ prompt (*prefill*), nên tăng theo số token đầu vào. Vì vậy số đoạn tài liệu RAG đưa vào prompt ảnh hưởng mạnh tới TTFT (ADR 0020).
- **Tốc độ sinh.** Phụ thuộc băng thông bộ nhớ và việc mô hình nằm hoàn toàn trên GPU hay một phần trên bộ xử lý trung tâm (Central Processing Unit, CPU). Máy dev có GPU 4 GB, nên mô hình 7B không vừa trọn GPU (ADR 0014).

### 2.5.2. Ollama, lượng tử hoá và Microsoft.Extensions.AI

Ollama [26] chạy LLM cục bộ: tải và quản lý mô hình, cung cấp API HTTP (chat, sinh văn bản, embedding) và dùng engine suy luận llama.cpp [4] chạy được trên cả GPU lẫn CPU. Mô hình được lưu ở dạng **lượng tử hoá**: thay vì lưu mỗi trọng số bằng số thực 16 bit, trọng số được nhóm theo khối và lưu bằng số nguyên 4–8 bit kèm hệ số tỉ lệ của khối. Bộ nhớ cần cho trọng số xấp xỉ:

EQ: M ≈ N × b / 8 (byte) | (2.4)

với N là số tham số và b là số bit mỗi trọng số. Mô hình 7 tỉ tham số cần khoảng 14 GB ở 16 bit nhưng chỉ khoảng 4–5 GB ở 4 bit (cộng thêm bộ nhớ cho ngữ cảnh), đổi lại sai số nhỏ về chất lượng. Đây là lý do mô hình 7B chạy được trên máy cá nhân, và cũng là lý do với GPU 4 GB một phần mô hình vẫn phải chạy trên CPU. Đề tài dùng các mô hình sau:

| Mô hình | Vai trò |
|---|---|
| `qwen2.5:7b-instruct` [38] | Chat mặc định: trợ giảng, RAG, bài ôn, gợi ý bài tập |
| `qwen2.5:3b-instruct` | Chế độ demo nhanh (`--fast`) |
| `qwen2.5vl:3b` | Đọc ảnh bài tập |
| `nomic-embed-text` [25] | Embedding 768 chiều |

Ở phía .NET, tầng Application chỉ biết tới bộ giao diện lập trình chung về AI của Microsoft (thư viện `Microsoft.Extensions.AI.Abstractions` [22]), gồm `IChatClient` và `IEmbeddingGenerator`. Cờ `AI:Provider` chọn `Ollama` (mặc định), `Fake` (cho test và CI), `Disabled` hoặc `Gemini` (mục 2.5.6). `LocalOnlyGuardHandler` chặn mọi yêu cầu HTTP tới địa chỉ khác endpoint AI đã cấu hình (ADR 0012). Trên GPU nhỏ, hệ thống chỉ giữ một mô hình chat trong bộ nhớ và dỡ mô hình thị giác ngay sau khi đọc ảnh (Đợt 10).

### 2.5.3. Retrieval-Augmented Generation (RAG)

RAG (Retrieval-Augmented Generation) [16] kết hợp truy xuất với sinh văn bản: hệ thống tìm đoạn tài liệu liên quan, đưa vào prompt, và mô hình trả lời dựa trên các đoạn đó kèm trích dẫn. So với việc chỉ dựa vào kiến thức đã học trong trọng số, RAG có ba lợi ích: câu trả lời bám vào tài liệu cụ thể của buổi học, kiểm chứng được nhờ trích dẫn, và cập nhật tài liệu không cần huấn luyện lại mô hình. Chất lượng RAG phụ thuộc chủ yếu vào bước truy xuất: nếu đoạn đúng không nằm trong top-k (recall@k thấp, công thức 2.2) thì mô hình không có gì để dựa vào. Kích thước đoạn là một đánh đổi: đoạn quá ngắn mất ngữ cảnh, đoạn quá dài làm loãng embedding và làm prompt dài, tăng thời gian tới token đầu tiên. Quy trình của đề tài (ADR 0013):

1. **Nạp tài liệu.** Trích văn bản từ PDF, DOCX hoặc ghi chú. Chia đoạn khoảng 1500 ký tự, chồng nhau 150 ký tự. Nhúng với tiền tố `search_document:` rồi lưu vào pgvector.
2. **Truy xuất.** Lọc theo quyền **trước**. Nhúng câu hỏi với tiền tố `search_query:`, lấy top-k theo khoảng cách cosine. Sau đó qua cổng xác nhận từ khoá (`LexicalGate`) để loại đoạn chỉ "gần nghĩa" mà không liên quan.
3. **Sinh có trích dẫn.** Prompt đánh số nguồn `[n]`. Máy chủ kiểm mọi `[n]` trong câu trả lời đều tồn tại. Khi không có đoạn nào đủ điều kiện, mô hình phải nói rõ "Tài liệu của bạn chưa nói về điều này."

Lời giảng do Whisper chép trong buổi học được dùng làm nguồn ngữ cảnh cho nút "Em chưa hiểu", cho tóm tắt buổi học, kiểm tra nhanh và bài ôn (ADR 0022).

### 2.5.4. Nhận dạng giọng nói với Whisper

Nhận dạng giọng nói (speech-to-text, STT) chuyển tín hiệu âm thanh thành văn bản. Whisper [33] là mô hình STT đa ngôn ngữ theo kiến trúc Transformer **mã hoá – giải mã**: âm thanh được cắt thành cửa sổ 30 giây, đổi thành phổ log-Mel; bộ mã hoá biến phổ thành chuỗi vector, bộ giải mã sinh văn bản từng token như một mô hình ngôn ngữ, có các token đặc biệt chỉ ngôn ngữ và nhiệm vụ (chép lời hay dịch). Whisper được huấn luyện **giám sát yếu** trên khoảng 680 000 giờ âm thanh có phụ đề thu thập từ Internet, nên chịu được giọng và tiếng ồn đa dạng mà không cần tinh chỉnh. Vì bộ giải mã là một mô hình ngôn ngữ, Whisper cũng có điểm yếu của mô hình ngôn ngữ: khi đầu vào im lặng hoặc nhiễu, nó có thể "bịa" ra câu trôi chảy không ai nói.

Chất lượng STT đo bằng **tỉ lệ lỗi từ** (Word Error Rate, WER) [13]. Bản chép của máy được căn với bản chép chuẩn bằng khoảng cách chỉnh sửa (Levenshtein) ở mức từ, rồi đếm số từ bị thay (S), bị xoá (D) và bị chèn thêm (I):

EQ: WER = (S + D + I) / N | (2.5)

trong đó N là số từ của bản chuẩn. WER càng thấp càng tốt và có thể lớn hơn 100% nếu máy chèn rất nhiều từ thừa. Ví dụ bản chuẩn 10 từ, máy nghe sai 1 từ và thiếu 1 từ thì WER = (1 + 1 + 0)/10 = 20%.

Đề tài dùng **Whisper.net**, bản .NET của whisper.cpp [5] (cài đặt Whisper bằng C/C++ trên nền ggml, chạy cục bộ không cần Python), chạy cho hai việc:

1. **Chép lời giảng**: ứng dụng gia sư ghi PCM 16 kHz theo từng đoạn và gửi lên máy chủ.
2. **Hỏi bằng giọng nói**: câu trả lời được đọc to bằng chức năng chuyển văn bản thành giọng nói (Text-to-Speech, TTS) của thiết bị.

Từ Đợt 15, lời giảng dùng mô hình `large-v3-turbo` kèm **câu mồi** thuật ngữ theo môn học (gợi ý cho bộ giải mã các từ như "biệt thức", "Δ") và lọc **VAD** (Voice Activity Detection) bằng Silero VAD [34] để bỏ đoạn không có giọng nói trước khi chép; WER trên 20 câu giọng thật giảm từ 58,8% xuống 7,1% (ADR 0027). Đề tài thêm hai bước hậu xử lý. Bước thứ nhất là bảng chuẩn hoá thuật ngữ toán để sửa lỗi nghe nhầm, ví dụ "đen ta" thành "Δ". Bước thứ hai là bộ lọc **câu ảo** mà Whisper hay sinh khi micro im lặng, ví dụ "Hãy đăng ký kênh…" (Đợt 10).

### 2.5.5. Đầu ra có cấu trúc và "máy tính kiểm, mô hình không tự tính"

LLM cỡ nhỏ hay tính sai số học. Đề tài tách hai việc:

- **Đầu ra có cấu trúc.** Quiz, thẻ, tóm tắt, bài ôn và gợi ý bài tập đều yêu cầu JSON theo schema, qua validator và được sửa tối đa một lần. Lỗi JSON thì trả `ai.invalid_output`, không trả dữ liệu hỏng.
- **Giải bài lời văn hai lượt và lượt đối chiếu đề.**
  1. Mô hình chỉ đặt ẩn và lập phương trình.
  2. Bộ giải viết bằng C# giải phương trình và thế lại để kiểm tra.
  3. Mô hình viết phép thế số theo từng câu dữ kiện của đề, máy chấm từng phép.

  Chỉ khi mọi bước qua thì ứng dụng mới ghi "Máy đã giải lại và kiểm tra" (ADR 0024, 0025). Nguyên tắc: **nhãn "đã kiểm" phải luôn đúng**.

### 2.5.6. Gemini: lựa chọn đám mây có cờ tường minh

Bản demo trên cloud (Render + Neon) không có máy chạy Ollama. ADR 0021 thêm `AI:Provider=Gemini`:

- Gọi Google Gemini qua điểm cuối tương thích OpenAI, vẫn đứng sau `IChatClient` và `IEmbeddingGenerator`, nên tầng nghiệp vụ không đổi.
- Embedding `gemini-embedding-001` đặt `dimensions=768`, nên schema `vector(768)` không đổi.
- Có chuỗi mô hình dự phòng cho lỗi 503/429.

Gemini **chỉ bật khi đặt biến môi trường**; mặc định vẫn là Ollama cục bộ, đúng ràng buộc "không gọi AI cloud trừ khi có cờ rõ ràng". Hệ quả được ghi rõ: khi bật Gemini, dữ liệu câu hỏi và tài liệu rời khỏi hệ thống. Vì vậy nhãn giao diện và chính sách riêng tư phải đổi theo, không còn khẳng định "không gửi dữ liệu ra ngoài".

### 2.5.7. An toàn cho ứng dụng LLM

Ứng dụng LLM có các rủi ro riêng, theo OWASP Top 10 cho LLM:

- *prompt injection*: nội dung trong tài liệu hoặc câu hỏi cố ghi đè chỉ dẫn hệ thống;
- lộ thông tin cá nhân;
- sinh nội dung không phù hợp với học sinh.

Đề tài phòng chống bằng các lớp sau:

- `AiInputGuard`: kiểm duyệt, che thông tin cá nhân, chống jailbreak.
- `AiOutputGuard`: giữ lại 40 ký tự cuối để bắt cụm bị chặn nằm vắt qua hai đoạn token.
- Nội dung người dùng được bọc trong thẻ dữ liệu.
- Hạn mức theo ngày (giờ Việt Nam) và hàng đợi sinh đồng thời (`ai.busy`).
- Câu mẫu an toàn cho nội dung tự hại.

Khả năng chống injection được đo trong bộ đánh giá (mục 4.4).

## 2.6. Thanh toán và ví escrow

### 2.6.1. VNPay và IPN

VNPay cung cấp cổng thanh toán có môi trường sandbox. Quy trình gồm ba bước:

1. Hệ thống tạo đường dẫn (Uniform Resource Locator, URL) thanh toán có chữ ký HMAC-SHA512 (Hash-based Message Authentication Code với hàm băm SHA-512, Secure Hash Algorithm).
2. Người dùng thanh toán trên cổng.
3. Cổng gọi **IPN** tới máy chủ.

IPN mới là nguồn sự thật về kết quả; return URL chỉ để hiển thị [36]. IPN có thể bị gọi lặp nên xử lý phải *idempotent*. Đề tài khoá theo dòng thanh toán và trả mã theo đặc tả. Return URL cũng chốt được giao dịch bằng đúng luồng IPN, phòng khi IPN không về (ADR 0007, 0021).

Khi không có tài khoản merchant, **cổng giả lập** chạy ngay trên API, tạo cùng định dạng URL và chữ ký. Nhờ đó luồng thanh toán chạy được hoàn toàn offline, cả trong integration test và trên máy ảo.

### 2.6.2. Escrow và ghi sổ kép

Escrow là cơ chế bên thứ ba giữ tiền tới khi điều kiện giao dịch được thoả. Đề tài hiện thực ví escrow bằng **sổ cái ghi sổ kép** (ADR 0006):

- Mỗi biến động tiền là một `journal` gồm các `entry` có tổng bằng 0.
- Số dư tài khoản người dùng không được âm (ràng buộc `CHECK`).
- Tài khoản được khoá theo thứ tự id để tránh deadlock.

Tiền của từng buổi học đi qua các trạng thái: chưa trả → giữ → chờ giải ngân (có cửa sổ khiếu nại) → đã giải ngân hoặc hoàn lại.

## 2.7. Hạ tầng, kiểm thử và CI/CD

- **Docker Compose** dựng PostgreSQL + pgvector, Ollama, Mailpit (máy chủ thư giả theo giao thức SMTP – Simple Mail Transfer Protocol), API và web. Script `infra/scripts/demo-local.sh` dựng stack demo có dữ liệu mẫu và hẹn giờ mở phòng học.
- **Testcontainers** tạo PostgreSQL thật cho integration test, tránh khác biệt giữa CSDL giả và thật.
- **Bộ đánh giá AI** (`ai/eval`) chạy câu hỏi mẫu trên Ollama thật và chấm theo ngưỡng: recall, trích dẫn hợp lệ, chống injection, đúng đáp án.
- **k6** [9] đo độ trễ API ở các phân vị p50, p95, p99.
- **GitHub Actions** chạy build, test và lint cho cả ba phần. Có workflow triển khai và phát hành tệp cài đặt Android (Android Package, APK).
- **OWASP Top 10** [27] là cơ sở của các đợt rà soát bảo mật.

Mọi dịch vụ ngoài đều nằm sau interface (`IFileStorage`, `IEmailSender`, `IPushSender`, `IPaymentGateway`, `IChatClient`) và có bản cài cục bộ, nên `docker compose up` chạy được khi không có tài khoản đám mây nào (ADR 0019).
