# Chương 3. Phân tích và thiết kế hệ thống

Các sơ đồ trong chương được nhúng từ `docs/diagrams/*.md` (viết bằng Mermaid để sửa được); khi sơ đồ gốc đổi, cần cập nhật lại bản nhúng ở đây. Mỗi sơ đồ ghi nguồn mã nguồn và ADR tương ứng.

## 3.1. Phân tích yêu cầu

### 3.1.1. Tác nhân

Năm tác nhân đã nêu ở mục 1.3: khách, học viên, gia sư, quản trị và trợ giảng AI. Hệ thống ngoài tương tác duy nhất là cổng VNPay (sandbox hoặc cổng giả lập).

### 3.1.2. Yêu cầu chức năng

Yêu cầu chi tiết ở `docs/YEU-CAU.md`. Bảng dưới tóm tắt các nhóm chính và tình trạng thực hiện tại thời điểm viết (nguồn: `docs/PROGRESS.md`).

| Nhóm | Nội dung | Tình trạng |
|---|---|---|
| Xác thực | Đăng ký, đăng nhập, quên mật khẩu, JWT + refresh token xoay vòng, 3 vai trò, thu hồi access token (claim `sst`), refresh cookie HttpOnly tuỳ chọn | Đã làm; đăng nhập Google có trên backend, web và mobile (chưa thử Client ID thật); chế độ cookie mặc định tắt |
| Hồ sơ gia sư | Thông tin, môn/cấp, bằng cấp (PDF/JPEG/PNG), video giới thiệu, admin duyệt | Đã làm |
| Tìm kiếm | Lọc môn/cấp/giá/sao/hình thức/khu vực/từ khoá, 5 kiểu sắp xếp, phân trang | Đã làm |
| Đặt lịch | Đơn lẻ và định kỳ hằng tuần (tối đa 12 tuần), xác nhận/từ chối, huỷ theo chính sách 24 giờ, nhắc lịch, đánh giá | Đã làm |
| Thanh toán | VNPay sandbox + cổng giả lập, ví escrow, giải ngân, hoàn tiền, rút tiền, đối soát | Đã làm; chưa thử với tài khoản VNPay sandbox thật |
| Realtime | Chat 1-1 (văn bản, ảnh, tệp), thông báo, phòng học WebRTC, bảng trắng | Đã làm; video chưa kiểm với camera/mic thật qua NAT |
| Web | Trang công khai, học viên, gia sư, quản trị | Đã làm |
| Mobile | Đăng nhập, tìm gia sư, đặt lịch, thanh toán WebView, lịch học, chat, thông báo, trợ giảng AI | Đã làm; gia sư ở mức tối thiểu, quản trị chỉ có màn "dùng web"; chưa có FCM |
| Trợ giảng AI | Hỏi đáp streaming 3 chế độ, RAG có trích dẫn, quiz/flashcard/tóm tắt/kế hoạch, gợi ý gia sư, giọng nói, giới hạn và kiểm duyệt | Đã làm; TTFT chưa đạt mục tiêu (mục 4.5) |
| Gamification | XP, cấp độ, huy hiệu (`GET /api/gamification/me`) | Đã làm (backend, web, mobile) |
| Bài tập | Giao, nộp, AI chấm sơ bộ (chỉ tham khảo), gia sư chấm cuối | Đã làm (backend, web, mobile); chất lượng chấm của AI chưa có eval |
| Mã giảm giá | Áp khi đặt lịch, nền tảng chịu phần giảm, admin quản lý | Đã làm (backend, web, mobile); chưa thử với VNPay sandbox thật |
| Blog công khai | Danh sách, chi tiết Markdown an toàn, admin CRUD | Đã làm (web đủ; mobile chỉ đọc) |
| Quiz Battle | Đấu trắc nghiệm realtime 1-1, bảng xếp hạng, admin ngân hàng câu hỏi | Đã làm (backend, web, mobile) |
| Đa ngôn ngữ | Nhóm *Could* | Chưa làm |

### 3.1.3. Yêu cầu phi chức năng

| Yêu cầu (YEU-CAU.md) | Cách đáp ứng / trạng thái |
|---|---|
| Bảo mật theo OWASP Top 10, rate limit, CORS chặt, chống IDOR | Có (mục 3.8); báo cáo rà soát giai đoạn 8 xem mục 3.8 |
| API p95 < 300 ms (trừ AI) | Đạt trong thử nghiệm k6 trên máy dev (mục 4.6) |
| TTFT AI < 3 s | **Chưa đạt** trên máy đo (mục 4.5) |
| `docker compose up` chạy toàn bộ, có seed demo | Có seed demo; chạy bằng Docker Compose (Phụ lục) |
| Kiểm thử unit + integration + widget + E2E | Có (mục 4.4) |
| Chạy offline, không gửi dữ liệu ra ngoài | Chứng minh ở lớp (a) và (b); lớp (c) tắt Wi-Fi thật chưa làm (mục 4.7) |

## 3.2. Sơ đồ use case

```mermaid
flowchart LR
    Khach(["Khách"])
    HV(["Học viên"])
    GS(["Gia sư"])
    QT(["Quản trị"])
    AI(["Trợ giảng AI<br/>Ollama cục bộ"])
    VNP(["VNPay sandbox"])

    subgraph HT["Hệ thống TutorPlatform"]
        direction TB
        subgraph CK["Công khai"]
            UC1("Xem trang chủ")
            UC2("Tìm và lọc gia sư")
            UC3("Xem hồ sơ, đánh giá, lịch bận")
            UC4("Đăng ký, đăng nhập, quên mật khẩu")
        end
        subgraph HOC["Học tập"]
            UC5("Đặt lịch đơn lẻ hoặc định kỳ")
            UC6("Thanh toán bằng cổng hoặc ví")
            UC7("Huỷ lịch, khiếu nại buổi học")
            UC8("Đánh giá sau buổi học")
            UC9("Chat 1-1 và nhận thông báo realtime")
            UC10("Vào phòng học: video và bảng trắng")
        end
        subgraph DAY["Giảng dạy"]
            UC11("Quản lý hồ sơ, môn dạy, bằng cấp")
            UC12("Khai báo lịch rảnh hằng tuần")
            UC13("Xác nhận hoặc từ chối lịch")
            UC14("Chốt buổi: hoàn thành hoặc vắng mặt")
            UC15("Xem ví và yêu cầu rút tiền")
        end
        subgraph QTR["Quản trị"]
            UC16("Duyệt hoặc từ chối hồ sơ gia sư")
            UC17("Quản lý người dùng: khoá, mở khoá")
            UC18("Xử lý khiếu nại: giải ngân hoặc hoàn tiền")
            UC19("Duyệt rút tiền")
            UC20("Đối soát và kiểm toàn vẹn sổ cái")
            UC21("Xem tổng quan trợ giảng AI")
        end
        subgraph TG["Trợ giảng AI"]
            UC22("Hỏi đáp streaming, chế độ Gợi ý, Giải thích, Trả lời")
            UC23("Tải tài liệu buổi học và hỏi theo RAG có trích dẫn")
            UC24("Sinh quiz, flashcard, tóm tắt, kế hoạch học tập")
            UC25("Gợi ý gia sư bằng mô tả tự nhiên")
            UC26("Hỏi bằng giọng nói - Whisper")
        end
    end

    Khach --- UC1
    Khach --- UC2
    Khach --- UC3
    Khach --- UC4

    HV --- UC2
    HV --- UC5
    HV --- UC6
    HV --- UC7
    HV --- UC8
    HV --- UC9
    HV --- UC10
    HV --- UC22
    HV --- UC23
    HV --- UC24
    HV --- UC25
    HV --- UC26

    GS --- UC11
    GS --- UC12
    GS --- UC13
    GS --- UC14
    GS --- UC15
    GS --- UC9
    GS --- UC10
    GS --- UC22
    GS --- UC23

    QT --- UC16
    QT --- UC17
    QT --- UC18
    QT --- UC19
    QT --- UC20
    QT --- UC21

    UC6 -. "IPN, return URL" .- VNP
    AI --- UC22
    AI --- UC23
    AI --- UC24
    AI --- UC25
    AI --- UC26
```

*Nguồn: `docs/diagrams/use-case.md`, sơ đồ 1.*

Nguồn: `docs/diagrams/use-case.md`. Quan hệ include/extend của luồng chính:

```mermaid
flowchart LR
    Dat("Đặt lịch") -->|include| Tra("Thanh toán")
    Tra -->|include| Escrow("Giữ tiền trong ví escrow")
    Xn("Gia sư xác nhận") -->|extend| Dat
    Huy("Huỷ lịch") -->|extend| Dat
    Hoan("Hoàn thành buổi học") -->|include| Gn("Giải ngân sau cửa sổ khiếu nại")
    Kn("Khiếu nại buổi học") -->|extend| Hoan
    Dg("Đánh giá") -->|extend| Hoan
    Rag("Hỏi theo tài liệu - RAG") -->|include| Tv("Truy xuất pgvector lọc theo quyền")
    Rag -->|include| Dc("Kiểm duyệt đầu vào và đầu ra")
```

*Nguồn: `docs/diagrams/use-case.md`, sơ đồ 2.*

### Đặc tả use case chính

**UC-05. Đặt lịch học và thanh toán**

| Mục | Nội dung |
|---|---|
| Tác nhân chính | Học viên |
| Tác nhân phụ | Cổng VNPay (hoặc cổng giả lập), Gia sư |
| Tiền điều kiện | Học viên đã đăng nhập; gia sư đã được duyệt và không bị khoá; khung giờ nằm trong lịch rảnh và chưa bị chiếm |
| Hậu điều kiện | Lịch ở trạng thái `Pending` và tiền nằm trong ví escrow (thành công); hoặc lịch `Expired`/`Cancelled` và không mất tiền (thất bại) |
| Luồng chính | 1. Học viên chọn gia sư, môn, cấp, hình thức, giờ bắt đầu, thời lượng và số tuần (1 đến 12). 2. Hệ thống tạo lịch `AwaitingPayment` với từng buổi và giữ chỗ 15 phút. 3. Học viên yêu cầu thanh toán; hệ thống trả URL thanh toán. 4. Học viên thanh toán trên cổng. 5. Cổng gọi IPN; hệ thống xác thực chữ ký, số tiền, ghi sổ cái, chuyển lịch sang `Pending` và các buổi sang `Held`. 6. Gia sư nhận thông báo realtime, xác nhận lịch (`Confirmed`). |
| Luồng thay thế | 2a. Trùng giờ hoặc vượt giới hạn lịch chờ: trả 409 `booking.slot_taken` hoặc `booking.too_many_pending`. 4a. Quá 15 phút chưa trả: lịch `Expired`, nhả chỗ. 5a. Thanh toán thất bại: payment `Failed`, lịch giữ nguyên trạng thái chờ trả. 6a. Gia sư từ chối hoặc không phản hồi sau 48 giờ: hoàn 100% về ví của học viên. |
| Quy tắc nghiệp vụ | Ràng buộc exclusion chống trùng giờ (ADR 0004); IPN là nguồn sự thật và idempotent (ADR 0007); ghi sổ kép (ADR 0006) |
| Sơ đồ | `seq-dat-lich`, `seq-thanh-toan-ipn`, `state-booking` |

**UC-14. Chốt buổi học và giải ngân**

| Mục | Nội dung |
|---|---|
| Tác nhân chính | Gia sư |
| Tác nhân phụ | Học viên, Quản trị, job nền |
| Tiền điều kiện | Lịch `Confirmed`; buổi học đã qua giờ kết thúc; tiền đang `Held` |
| Hậu điều kiện | Buổi `Completed` hoặc `NoShow`; sau cửa sổ khiếu nại, gia sư nhận tiền trừ phí nền tảng |
| Luồng chính | 1. Gia sư đánh dấu hoàn thành. 2. Tiền chuyển `ReleasePending`, `release_after` = hiện tại + 24 giờ. 3. Hết cửa sổ khiếu nại, job giải ngân chuyển tiền từ escrow sang ví gia sư (90%) và doanh thu nền tảng (10%; tỉ lệ chốt lúc thanh toán). |
| Luồng thay thế | 3a. Học viên khiếu nại trong 24 giờ: buổi `Disputed`, dừng giải ngân; quản trị chọn giải ngân hoặc hoàn tiền. 1a. Gia sư bỏ quên sau 48 giờ: hệ thống tự hoàn thành, vẫn qua cửa sổ khiếu nại. |
| Sơ đồ | `seq-dat-lich` (phần 2), `state-booking` (phần 3) |

**UC-23. Hỏi trợ giảng AI theo tài liệu (RAG)**

| Mục | Nội dung |
|---|---|
| Tác nhân chính | Học viên (gia sư cũng dùng được) |
| Tác nhân phụ | Trợ giảng AI (Ollama) |
| Tiền điều kiện | Đã đăng nhập; AI đang bật; còn hạn mức ngày; tài liệu ở trạng thái `Ready` (tài liệu gắn buổi học chỉ cho phép khi booking đã thanh toán) |
| Hậu điều kiện | Tin nhắn trợ giảng được lưu cùng trích dẫn, token sử dụng và TTFT |
| Luồng chính | 1. Người dùng gửi câu hỏi, chọn chế độ Gợi ý/Giải thích/Trả lời và tuỳ chọn tài liệu. 2. Bộ lọc đầu vào kiểm duyệt và che thông tin cá nhân. 3. Hệ thống xin chỗ sinh trong hàng đợi, lọc quyền tài liệu, nhúng câu hỏi, lấy top-k đoạn từ pgvector, xác nhận từ khoá. 4. Dựng prompt theo chế độ, đánh số nguồn `[n]`. 5. Luồng SSE trả từng token qua bộ lọc đầu ra. 6. Máy chủ kiểm trích dẫn, lưu tin, cập nhật hạn mức. |
| Luồng thay thế | 2a. Ý định tự hại hoặc jailbreak: trả câu mẫu cố định, không gọi mô hình. 3a. Hàng đợi đầy: 503 `ai.busy`. 5a. Người dùng đóng kết nối: lưu `Cancelled`, nhả chỗ sinh. |
| Sơ đồ | `seq-tro-giang-rag` |

## 3.3. Kiến trúc hệ thống

### 3.3.1. Kiến trúc tổng thể

```mermaid
flowchart TB
    subgraph Client["Máy khách"]
        Web["Web<br/>React 19, Vite, TanStack Query"]
        Mob["Mobile<br/>Flutter, Riverpod, dio"]
    end

    subgraph API["Backend ASP.NET Core 10"]
        Ep["Minimal API endpoints<br/>và SignalR hubs"]
        App["Application<br/>Command, Query, Handler, Validator"]
        Infra["Infrastructure<br/>EF Core, Identity, JWT, VNPay, SMTP,<br/>lưu file, Ollama, Whisper.net"]
        Bg["Background workers<br/>nhắc lịch và hết hạn, giải ngân,<br/>nhúng tài liệu, nhúng gia sư, dọn tệp"]
    end

    DB[("PostgreSQL 17<br/>pgvector")]
    Ollama["Ollama cục bộ<br/>qwen2.5 7b, nomic-embed-text"]
    Whisper["Whisper.net<br/>ggml base"]
    Mail["SMTP<br/>Mailpit hoặc Brevo"]
    VNPay["VNPay sandbox<br/>hoặc cổng giả lập"]
    Files[("Thư mục uploads")]

    Web -->|"REST, SSE"| Ep
    Mob -->|"REST, SSE"| Ep
    Web <-->|"WebSocket SignalR"| Ep
    Mob <-->|"WebSocket SignalR"| Ep
    Web <-.->|"WebRTC P2P media"| Mob
    Ep --> App
    App --> Infra
    Bg --> App
    Infra --> DB
    Infra --> Files
    Infra -->|"IChatClient, IEmbeddingGenerator"| Ollama
    Infra --> Whisper
    Infra --> Mail
    Infra <-->|"URL thanh toán, IPN"| VNPay
```

*Nguồn: `docs/diagrams/kien-truc.md`, sơ đồ 1.*

Bốn hub: `/hubs/chat`, `/hubs/notifications`, `/hubs/classroom` và `/hubs/quiz-battle` (mục 3.5.11). Media video đi thẳng giữa hai client (ADR 0009).

### 3.3.2. Các lớp Clean Architecture

```mermaid
flowchart LR
    Api["TutorPlatform.Api<br/>endpoint nhóm, hubs, Program.cs, OpenAPI Scalar"]
    Infra["TutorPlatform.Infrastructure<br/>EF Core Npgsql pgvector, Identity, JWT,<br/>VNPay, SMTP, file, Ollama, Whisper, workers"]
    App["TutorPlatform.Application<br/>use case Mediator, DTO, FluentValidation,<br/>interface như IFileStorage, IPushSender"]
    Dom["TutorPlatform.Domain<br/>entity, enum, DomainException"]

    Api --> App
    Api --> Infra
    Infra --> App
    App --> Dom
    Infra --> Dom
```

*Nguồn: `docs/diagrams/kien-truc.md`, sơ đồ 2.*

### 3.3.3. Đường đi một request

```mermaid
flowchart LR
    C["Client"] --> M["Middleware<br/>ForwardedHeaders, rate limit,<br/>CORS, JWT, ProblemDetails"]
    M --> E["Endpoint<br/>RequireAuthorization và policy"]
    E -->|"Send Command hoặc Query"| Med["Mediator"]
    Med --> V["Validator<br/>FluentValidation"]
    V --> H["Handler<br/>kiểm quyền sở hữu, nghiệp vụ"]
    H --> D["Entity Domain<br/>quy tắc trạng thái"]
    H --> R["IAppDbContext, repository"]
    R --> P[("PostgreSQL")]
    H -->|"Result hoặc Error"| E
    E -->|"200, 4xx ProblemDetails"| C
```

*Nguồn: `docs/diagrams/kien-truc.md`, sơ đồ 3.*

### 3.3.4. Realtime: lưu trước, phát sau commit

```mermaid
flowchart LR
    H["Handler"] -->|"xếp hàng sự kiện"| Q["PostCommitActions<br/>trong AppDbContext"]
    H -->|"SaveChanges, commit"| DB[("PostgreSQL")]
    DB -->|"commit thành công"| I["PostCommitInterceptor"]
    I -->|"chạy hàng đợi"| T["IRealtimeTransport<br/>SignalR hub context"]
    T --> U["Mọi kết nối của người nhận"]
    DB -.->|"rollback hoặc lỗi"| X["bỏ hàng đợi, không phát"]
```

*Nguồn: `docs/diagrams/kien-truc.md`, sơ đồ 4.*

### 3.3.5. Trợ giảng AI cục bộ

```mermaid
flowchart TB
    Q["Câu hỏi của người dùng"] --> G1["AiInputGuard<br/>kiểm duyệt vào, che PII, chống jailbreak"]
    G1 --> QT["AiQuotaService<br/>hạn mức ngày, rate limit"]
    QT --> Gate["IAiConcurrencyGate<br/>hàng đợi sinh"]
    Gate --> RAG["RagService<br/>lọc quyền tài liệu trước,<br/>embedding câu hỏi, pgvector top-k,<br/>xác nhận từ khoá"]
    RAG --> PB["PromptBuilder<br/>chế độ Gợi ý, Giải thích, Trả lời + đoạn trích"]
    PB --> LLM["IChatClient<br/>Ollama qwen2.5 7b"]
    LLM --> OG["AiOutputGuard<br/>kiểm duyệt ra, kiểm trích dẫn"]
    OG --> SSE["Luồng SSE về client"]

    Up["Tải tài liệu PDF, DOCX, ghi chú"] --> W["DocumentIngestionWorker<br/>trích văn bản, chia đoạn,<br/>nomic-embed-text"]
    W --> CH[("document_chunks<br/>vector 768, HNSW cosine")]
    RAG --> CH
```

*Nguồn: `docs/diagrams/kien-truc.md`, sơ đồ 5.*

### 3.3.6. Triển khai

```mermaid
flowchart TB
    subgraph PC["Máy cá nhân, Windows 11"]
        Browser["Trình duyệt<br/>localhost:5173"]
        Emu["Android emulator hoặc điện thoại<br/>API qua 10.0.2.2:5080"]
        subgraph Host["Chạy trực tiếp trên máy"]
            Vite["Vite dev server :5173"]
            Api["dotnet run API :5080"]
            Ol["Ollama native :11434<br/>GPU nếu có"]
        end
        subgraph Docker["Docker Compose, infra/docker-compose.yml"]
            Pg[("postgres pgvector<br/>127.0.0.1:5432")]
            Mp["Mailpit<br/>SMTP 1025, UI 8025"]
        end
    end
    Browser --> Vite
    Browser --> Api
    Emu --> Api
    Api --> Pg
    Api --> Mp
    Api --> Ol
```

*Nguồn: `docs/diagrams/trien-khai.md`, sơ đồ 1.*

Mạng cô lập dùng để chứng minh AI hoạt động khi không có đường ra Internet:

```mermaid
flowchart LR
    subgraph Internal["Mạng Docker internal: true, không có đường ra Internet"]
        PgO[("postgres riêng")]
        OlO["Ollama CPU, model 3B mount chỉ đọc"]
        ApiO["API image infra/Dockerfile.api target offline"]
    end
    Edge["edge, chuyển tiếp TCP<br/>publish 127.0.0.1"]
    Edge --- ApiO
    ApiO --> PgO
    ApiO --> OlO
    Net(("Internet")) -. "bị chặn: curl example.com thất bại" .- ApiO
```

*Nguồn: `docs/diagrams/trien-khai.md`, sơ đồ 2.*

Bản demo công khai (phụ, **chưa được triển khai thực tế** tại thời điểm viết; chỉ có cấu hình và hướng dẫn):

```mermaid
flowchart TB
    User["Người xem"] --> CFP["Cloudflare Pages<br/>web/dist, _headers CSP, SPA fallback"]
    User --> APK["APK trên GitHub Releases"]
    CFP -->|"HTTPS REST, SSE, WSS SignalR"| Render["Render Free Web Service<br/>Docker infra/Dockerfile.api, cổng PORT"]
    APK -->|"HTTPS"| Render
    Render -->|"ConnectionStrings__Default pooled"| Neon[("Neon Free<br/>Postgres + pgvector")]
    Render -->|"SMTP 587"| Brevo["Brevo Free"]
    Render -->|"redirect, IPN"| VN["VNPay sandbox"]
    Render -->|"HTTPS + header X-Tunnel-Key"| CFT["Cloudflare Tunnel"]

    subgraph Home["Máy nhà"]
        CFD["cloudflared"] --> Caddy["Caddy<br/>401 nếu thiếu X-Tunnel-Key"]
        Caddy --> OlH["Ollama :11434"]
    end
    CFT --> CFD

    subgraph GH["GitHub Actions"]
        CI["ci.yml: build, test, lint, build image"]
        Dep["deploy.yml: migration bundle lên Neon, gọi Render deploy hook, kiểm /health"]
        Rel["release-apk.yml: tag v*, ký APK, tạo Release"]
    end
    Dep -->|"NEON_DIRECT_CONNECTION"| Neon
    Dep -->|"RENDER_DEPLOY_HOOK_URL"| Render
    Rel --> APK
```

*Nguồn: `docs/diagrams/trien-khai.md`, sơ đồ 3.*

## 3.4. Thiết kế cơ sở dữ liệu

CSDL PostgreSQL 17 + pgvector. Khoá chính `uuid`, thời gian `timestamptz` (UTC), tiền `numeric` (VND, không dùng số thực). Sơ đồ lấy từ `AppDbContextModelSnapshot.cs`, chia theo bốn cụm; chỉ ghi cột chính (`docs/diagrams/erd.md`).

### 3.4.1. Người dùng, gia sư, đặt lịch, đánh giá

```mermaid
erDiagram
    users ||--o{ user_roles : "có"
    roles ||--o{ user_roles : "gán"
    users ||--o{ refresh_tokens : "phiên"
    users ||--o| student_profiles : "hồ sơ HV"
    users ||--o| tutor_profiles : "hồ sơ GS"
    grade_levels ||--o{ student_profiles : "cấp học"
    tutor_profiles ||--o{ tutor_subjects : "dạy"
    subjects ||--o{ tutor_subjects : "môn"
    grade_levels ||--o{ tutor_subjects : "cấp"
    tutor_profiles ||--o{ tutor_certificates : "bằng cấp"
    tutor_profiles ||--o{ tutor_availabilities : "lịch rảnh"
    users ||--o{ bookings : "học viên đặt"
    tutor_profiles ||--o{ bookings : "được đặt"
    subjects ||--o{ bookings : "môn"
    grade_levels ||--o{ bookings : "cấp"
    bookings ||--|{ booking_sessions : "gồm các buổi"
    bookings ||--o| reviews : "một đánh giá"
    users ||--o{ reviews : "viết"
    tutor_profiles ||--o{ reviews : "nhận"

    users {
        uuid id PK
        string email UK
        string full_name
        bool email_confirmed
        timestamptz lockout_end
    }
    roles {
        uuid id PK
        string name UK "Student, Tutor, Admin"
    }
    user_roles {
        uuid user_id PK
        uuid role_id PK
    }
    refresh_tokens {
        uuid id PK
        uuid user_id FK
        string token_hash UK
        uuid family_id
        timestamptz expires_at
        timestamptz revoked_at
    }
    student_profiles {
        uuid id PK
        uuid user_id FK
        uuid grade_level_id FK
        string learning_goals
    }
    tutor_profiles {
        uuid id PK
        uuid user_id FK
        numeric hourly_rate
        string teaching_mode "Online, Offline, Both"
        string status "Pending, Approved, Rejected"
        numeric rating_average
        int review_count
    }
    subjects {
        uuid id PK
        string slug UK
    }
    grade_levels {
        uuid id PK
        string slug UK
    }
    tutor_subjects {
        uuid tutor_profile_id PK
        uuid subject_id PK
        uuid grade_level_id PK
    }
    tutor_certificates {
        uuid id PK
        uuid tutor_profile_id FK
        string storage_key
        string content_type
        bigint size_bytes
    }
    tutor_availabilities {
        uuid id PK
        uuid tutor_profile_id FK
        int day_of_week
        time start_time
        time end_time
    }
    bookings {
        uuid id PK
        uuid student_id FK
        uuid tutor_profile_id FK
        uuid subject_id FK
        uuid grade_level_id FK
        string status "AwaitingPayment, Pending, Confirmed, Rejected, Cancelled, Completed, Expired"
        numeric hourly_rate
        numeric total_amount
        timestamptz paid_at
        numeric platform_fee_percent
    }
    booking_sessions {
        uuid id PK
        uuid booking_id FK
        uuid tutor_profile_id FK
        timestamptz starts_at
        timestamptz ends_at
        numeric amount
        string status "Scheduled, Completed, Cancelled, NoShow"
        string payout_status "Unpaid, Held, ReleasePending, Released, Refunded, Disputed"
        timestamptz release_after
        string meeting_url
    }
    reviews {
        uuid id PK
        uuid booking_id FK
        uuid student_id FK
        uuid tutor_profile_id FK
        int rating
        string comment
    }
```

*Nguồn: `docs/diagrams/erd.md`, sơ đồ 1.*

### 3.4.2. Thanh toán, sổ cái escrow, rút tiền, khiếu nại

```mermaid
erDiagram
    users ||--o{ payments : "trả"
    bookings ||--o{ payments : "thanh toán cho"
    users ||--o{ ledger_accounts : "sở hữu"
    ledger_accounts ||--o{ ledger_entries : "ghi"
    ledger_journals ||--|{ ledger_entries : "cân bằng"
    bookings ||--o{ ledger_journals : "tham chiếu"
    payments ||--o{ ledger_journals : "tham chiếu"
    withdrawals ||--o{ ledger_journals : "tham chiếu"
    users ||--o{ withdrawals : "yêu cầu rút"
    booking_sessions ||--o{ session_disputes : "bị khiếu nại"
    users ||--o{ session_disputes : "học viên mở"

    payments {
        uuid id PK
        uuid booking_id FK
        uuid user_id FK
        string provider "VnPay, Simulated"
        string txn_ref UK
        numeric amount
        string status "Pending, Succeeded, Failed"
        timestamptz expires_at
        string provider_txn_no
        string response_code
    }
    ledger_accounts {
        uuid id PK
        uuid owner_user_id FK "null với tài khoản hệ thống"
        string type "Available, Escrow, WithdrawalHold, PlatformRevenue, GatewayClearing, PayoutClearing"
        numeric balance "user không âm - CHECK"
    }
    ledger_journals {
        uuid id PK
        string type "Deposit, DepositToWallet, WalletPayment, Refund, Release, WithdrawalRequest, WithdrawalPaid, WithdrawalReturned"
        uuid booking_id
        uuid payment_id
        uuid withdrawal_id
    }
    ledger_entries {
        uuid id PK
        uuid journal_id FK
        uuid account_id FK
        numeric amount
        numeric balance_after
    }
    withdrawals {
        uuid id PK
        uuid user_id FK
        numeric amount
        string status "Requested, Paid, Rejected"
        string bank_name
        string payout_reference
        uuid processed_by
    }
    session_disputes {
        uuid id PK
        uuid booking_id FK
        uuid session_id FK
        uuid student_id FK
        string status "Open, Released, Refunded"
        string resolution_note
        uuid resolved_by
    }
```

*Nguồn: `docs/diagrams/erd.md`, sơ đồ 2.*

### 3.4.3. Chat, thông báo, phòng học

```mermaid
erDiagram
    users ||--o{ conversations : "học viên"
    users ||--o{ conversations : "gia sư"
    conversations ||--|{ conversation_participants : "thành viên"
    users ||--o{ conversation_participants : "tham gia"
    conversations ||--o{ messages : "chứa"
    users ||--o{ messages : "gửi"
    conversations ||--o{ chat_attachments : "tệp"
    chat_attachments ||--o| messages : "gắn vào"
    users ||--o{ notifications : "nhận"
    booking_sessions ||--o{ whiteboard_snapshots : "ảnh chụp bảng"

    conversations {
        uuid id PK
        uuid student_id FK
        uuid tutor_id FK "user id của gia sư"
        timestamptz last_message_at
    }
    conversation_participants {
        uuid conversation_id PK
        uuid user_id PK
        timestamptz last_read_at
    }
    messages {
        uuid id PK
        uuid conversation_id FK
        uuid sender_id FK
        string type "Text, Image, File"
        string content
        uuid attachment_id FK
        timestamptz sent_at
    }
    chat_attachments {
        uuid id PK
        uuid conversation_id FK
        uuid uploader_id FK
        string storage_key
        string content_type
        bigint size_bytes
        timestamptz attached_at "null nếu chưa gắn - job dọn tệp mồ côi"
    }
    notifications {
        uuid id PK
        uuid user_id FK
        string type
        string title
        string body
        string data
        timestamptz read_at
        timestamptz updated_at
    }
    whiteboard_snapshots {
        uuid id PK
        uuid booking_session_id FK
        uuid created_by FK
        string reason
        int stroke_count
    }
```

*Nguồn: `docs/diagrams/erd.md`, sơ đồ 3.*

### 3.4.4. Trợ giảng AI

```mermaid
erDiagram
    users ||--o{ ai_conversations : "sở hữu"
    subjects ||--o{ ai_conversations : "môn - SetNull"
    bookings ||--o{ ai_conversations : "buổi học - SetNull"
    ai_conversations ||--o{ ai_messages : "chứa"
    users ||--o{ learning_documents : "tải lên"
    bookings ||--o{ learning_documents : "gắn buổi học - SetNull"
    learning_documents ||--o{ document_chunks : "chia đoạn"
    users ||--o{ ai_study_items : "sở hữu"
    bookings ||--o{ ai_study_items : "SetNull"
    ai_study_items ||--o{ ai_quiz_attempts : "lượt làm quiz"
    users ||--o{ ai_usage_daily : "hạn mức ngày"
    tutor_profiles ||--o| tutor_profile_embeddings : "vector gia sư"

    ai_conversations {
        uuid id PK
        uuid owner_id FK
        string title
        uuid subject_id FK
        uuid booking_id FK
        int message_count
        timestamptz last_message_at
    }
    ai_messages {
        uuid id PK
        uuid conversation_id FK
        string role
        string mode "Hint, Explain, Answer"
        string content
        string citations "JSON"
        string status "Completed, Cancelled, TimedOut, Failed, Moderated"
        string prompt_version
        string model
        int input_tokens
        int output_tokens
        bigint ttft_ms
    }
    learning_documents {
        uuid id PK
        uuid owner_id FK
        uuid booking_id FK
        string kind "Pdf, Docx, Note"
        string title
        string sha256 "unique cùng owner_id, booking_id - Phase8DocumentUniqueSha"
        string status "Pending, Processing, Ready, Failed"
        int chunk_count
        int attempts
    }
    document_chunks {
        uuid id PK
        uuid document_id FK
        uuid owner_id
        uuid booking_id
        int ordinal
        int page
        string content
        bool suspicious
        vector embedding "vector 768, HNSW cosine"
    }
    ai_study_items {
        uuid id PK
        uuid owner_id FK
        string kind "Quiz, Flashcards, Summary, StudyPlan"
        uuid booking_id FK
        string payload "JSON có schema"
        bool shared_with_booking
        string prompt_version
        string model
    }
    ai_quiz_attempts {
        uuid id PK
        uuid study_item_id FK
        uuid user_id FK
        string answers
        int score
        int total
    }
    ai_usage_daily {
        uuid user_id PK
        date day PK
        int chat
        int generate
        int transcribe
        int output_tokens
    }
    tutor_profile_embeddings {
        uuid tutor_profile_id PK
        string content_hash
        string model
        vector embedding "vector 768, HNSW cosine"
    }
```

*Nguồn: `docs/diagrams/erd.md`, sơ đồ 4.*

### 3.4.5. Các ràng buộc đáng chú ý

- `booking_sessions`: exclusion constraint chống trùng giờ của gia sư và học viên (ADR 0004).
- `bookings`, `tutor_profiles`: concurrency token `xmin`.
- `ledger_accounts.balance` của người dùng không âm (CHECK); mỗi `ledger_journals` có tổng `ledger_entries.amount` bằng 0 (ADR 0006).
- `document_chunks.embedding vector(768)` với chỉ mục HNSW cosine (ADR 0013); `learning_documents` duy nhất theo (chủ sở hữu, booking, SHA-256) để chống nạp trùng (migration `Phase8DocumentUniqueSha`).
- `refresh_tokens.token_hash` duy nhất, nhóm theo `family_id` (ADR 0002).

### 3.4.6. Gamification, bài tập, mã giảm giá, blog, Quiz Battle

Năm migration của đợt hoàn thiện (`AddGamification`, `AddAssignments`, `AddCoupons`, `AddBlogPosts`, `AddQuizBattle`) thêm 10 bảng và các cột giảm giá của `bookings`, `booking_sessions`. Tên bảng và cột dưới đây đã đối chiếu với các tệp migration.

```mermaid
erDiagram
    users ||--o{ xp_events : "nhận XP"
    users ||--o{ user_badges : "có huy hiệu"
    bookings ||--o{ assignments : "có bài tập"
    tutor_profiles ||--o{ assignments : "giao"
    users ||--o{ assignments : "giao, nộp"
    coupons ||--o{ coupon_redemptions : "lượt dùng"
    users ||--o{ coupon_redemptions : "dùng mã"
    bookings ||--o| coupon_redemptions : "tối đa một lượt"
    coupons ||--o{ bookings : "áp cho"
    users ||--o{ blog_posts : "admin viết"
    users ||--o{ quiz_battle_matches : "chủ phòng"
    quiz_battle_matches ||--|{ quiz_battle_participants : "hai ghế"
    users ||--o{ quiz_battle_participants : "chơi"
    quiz_battle_matches ||--o{ quiz_battle_answers : "đáp án từng câu"
    quiz_battle_questions ||--o{ quiz_battle_answers : "câu được hỏi"
    users ||--o{ quiz_battle_answers : "trả lời"

    xp_events {
        uuid id PK
        uuid user_id FK
        string kind "SessionCompleted, ReviewGiven, AssignmentSubmitted, AssignmentGraded, QuizBattlePlayed, QuizBattleWon"
        int points
        uuid ref_id "UK với user_id, kind khi khác null: mỗi sự kiện cộng một lần"
        numeric score "chỉ AssignmentGraded của học viên"
        timestamptz created_at
    }
    user_badges {
        uuid id PK
        uuid user_id FK
        string code "UK với user_id: first_session, first_review, first_battle_win..."
        timestamptz awarded_at
    }
    assignments {
        uuid id PK
        uuid booking_id FK
        uuid tutor_profile_id FK
        uuid tutor_user_id FK
        uuid student_id FK
        string title
        string instructions
        timestamptz due_at
        string status "Open, Submitted, Graded"
        string submission_text
        timestamptz submitted_at
        numeric ai_score "0-10, chỉ tham khảo"
        string ai_feedback
        timestamptz ai_graded_at
        numeric final_score "0-10, gia sư chấm"
        string tutor_feedback
        timestamptz graded_at
    }
    coupons {
        uuid id PK
        string code UK
        string kind "Percent, Fixed"
        numeric value
        numeric max_discount
        numeric min_order_amount
        timestamptz valid_from
        timestamptz valid_until
        int max_redemptions
        int per_user_limit
        bool is_active
        int redeemed_count "lượt đang giữ"
    }
    coupon_redemptions {
        uuid id PK
        uuid coupon_id FK
        uuid user_id FK
        uuid booking_id FK "UK: mỗi lịch một lượt"
        numeric discount_amount
        timestamptz released_at "trả lượt khi lịch huỷ hoặc hết hạn chưa trả tiền"
    }
    blog_posts {
        uuid id PK
        string slug UK
        string title
        string summary
        string body_markdown "Markdown thuần, server không render HTML"
        string cover_image_url "chỉ https"
        string status "Draft, Published"
        timestamptz published_at
        uuid author_id FK
        string tags "mảng văn bản, tối đa 5, chỉ mục GIN"
    }
    quiz_battle_questions {
        uuid id PK
        string subject_key
        string grade_level_key
        string text UK
        string options "4 lựa chọn"
        int correct_index "0..3"
        string explanation
        bool is_active
    }
    quiz_battle_matches {
        uuid id PK
        string code UK "6 ký tự"
        string subject_key "null = trộn môn"
        int question_count
        string status "Waiting, InProgress, Finished, Abandoned"
        bool is_public "phòng ghép nhanh"
        uuid host_user_id FK
        timestamptz started_at
        timestamptz finished_at
        string end_reason "Completed, OpponentDisconnected, Expired, ServerError"
    }
    quiz_battle_participants {
        uuid id PK
        uuid match_id FK
        uuid user_id FK
        int seat "1 hoặc 2, UK với match_id"
        int score
        int correct_count
        int rank
        bool is_winner
    }
    quiz_battle_answers {
        uuid id PK
        uuid match_id FK
        uuid user_id FK
        int question_index "UK với match_id, user_id"
        uuid question_id FK
        int choice "null = hết giờ"
        bool is_correct
        int points
        int elapsed_ms
    }
```

*Nguồn: `docs/diagrams/erd.md`, mục 5; chi tiết ràng buộc ở `docs/erd.md`.*

Ràng buộc bổ sung: `xp_events` duy nhất `(user_id, kind, ref_id)` chống cộng XP hai lần; `coupon_redemptions.booking_id` duy nhất, `bookings.discount_amount` và `booking_sessions.discount_amount` có CHECK trong khoảng `0..amount`; `quiz_battle_participants` duy nhất `(match_id, seat)`; `blog_posts.tags` có chỉ mục GIN. Tổng cộng có 24 EF Core migration. Năm migration mới **chưa áp lên Neon và CSDL dev**.

## 3.5. Thiết kế luồng nghiệp vụ

### 3.5.1. Đặt lịch, thanh toán, xác nhận, giải ngân

```mermaid
sequenceDiagram
    autonumber
    actor HV as Học viên
    participant API as Endpoint /api/bookings
    participant H as CreateBookingCommandHandler
    participant D as Booking (Domain)
    participant DB as PostgreSQL

    HV->>API: POST /api/bookings (tutorId, subjectId, mode, startsAt, durationMinutes, weeks)
    API->>H: Send CreateBookingCommand (sau khi validator đạt)
    H->>H: chỉ gia sư công khai (đã duyệt, không bị khoá), sai thì 404
    H->>D: Booking.Create(...) sinh 1..12 buổi
    D-->>H: Booking trạng thái AwaitingPayment, hoặc DomainException
    H->>DB: BEGIN, advisory lock theo gia sư và học viên
    H->>DB: kiểm giới hạn lịch chờ và buổi trùng
    alt vượt giới hạn hoặc trùng giờ
        H-->>API: 409 booking.too_many_pending hoặc booking.slot_taken
    else hợp lệ
        H->>DB: INSERT bookings, booking_sessions
        Note over DB: exclusion constraint là chốt cuối chống trùng giờ
        H->>DB: COMMIT
        H-->>API: BookingDto
        API-->>HV: 201 Created, giữ chỗ 15 phút
    end
    HV->>API: POST /api/bookings/{id}/payments
    API->>DB: kiểm chủ lịch, còn AwaitingPayment, chưa hết hạn
    API->>DB: INSERT payments (Pending, txnRef) hoặc dùng lại bản còn hạn
    API-->>HV: paymentUrl, txnRef, expiresAt
```

*Nguồn: `docs/diagrams/seq-dat-lich.md`, sơ đồ 1.*

```mermaid
sequenceDiagram
    autonumber
    actor HV as Học viên
    participant GW as Cổng VNPay hoặc giả lập
    participant IPN as HandlePaymentIpnCommand
    participant L as Sổ cái
    actor GS as Gia sư
    participant B as Booking (Domain)
    participant Job as Job nền giải ngân
    actor AD as Quản trị

    HV->>GW: mở paymentUrl, thanh toán
    GW->>IPN: GET /api/payments/vnpay/ipn
    IPN->>IPN: kiểm chữ ký, đúng tmnCode, đủ tham số kết quả
    IPN->>IPN: khoá dòng payment, kiểm số tiền và trạng thái Pending
    IPN->>B: MarkPaid thành Pending, các buổi thành Held
    IPN->>L: Deposit: GatewayClearing giảm, Escrow của học viên tăng
    IPN-->>GW: RspCode 00
    Note over IPN,L: nếu lịch không còn nhận tiền thì ghi DepositToWallet vào ví Available

    GS->>B: POST /api/bookings/{id}/confirm
    B-->>GS: Confirmed (409 nếu hết hạn chờ)

    GS->>B: sau giờ kết thúc, POST .../sessions/{sid}/complete
    B-->>GS: buổi Completed, tiền ReleasePending, releaseAfter = +24 giờ

    alt học viên khiếu nại trong 24 giờ
        HV->>B: POST .../sessions/{sid}/dispute
        B-->>HV: buổi Disputed, dừng giải ngân
        AD->>L: resolve release hoặc refund
    else hết cửa sổ khiếu nại
        Job->>B: ReleaseSessionPayout
        Job->>L: Release: Escrow giảm, ví gia sư tăng, PlatformRevenue nhận phí
    end
```

*Nguồn: `docs/diagrams/seq-dat-lich.md`, sơ đồ 2.*

### 3.5.2. IPN thanh toán

```mermaid
sequenceDiagram
    autonumber
    participant VN as VNPay sandbox
    participant EP as Endpoint /api/payments/vnpay/ipn
    participant H as HandlePaymentIpnCommandHandler
    participant G as IPaymentGateway
    participant DB as PostgreSQL
    participant L as ILedgerService

    VN->>EP: GET ipn?vnp_...&vnp_SecureHash=...
    Note over EP: rate limit PaymentCallback theo IP
    EP->>H: Send HandlePaymentIpnCommand(tham số)
    H->>G: VerifyCallback(tham số)
    alt sai chữ ký
        H-->>VN: RspCode 97 Invalid signature
    else chữ ký đúng nhưng không phải kết quả giao dịch
        Note over H: sai tmnCode, thiếu tham số kết quả, hoặc có tham số của request
        H-->>VN: RspCode 97
    else callback hợp lệ
        H->>DB: BEGIN
        H->>DB: SELECT payment theo txnRef FOR UPDATE
        alt không có payment hoặc khác Provider
            H-->>VN: RspCode 01 Order not found
        else số tiền lệch
            H-->>VN: RspCode 04 invalid amount
        else payment không còn Pending
            H-->>VN: RspCode 02 Order already confirmed
        else giao dịch thất bại
            H->>DB: payment.MarkFailed, COMMIT
            H-->>VN: RspCode 00
        else giao dịch thành công
            H->>DB: payment.MarkSucceeded
            H->>H: booking.MarkPaid (nếu còn nhận tiền)
            H->>DB: SaveChanges payment và booking trước khi ghi sổ
            H->>L: PostAsync Deposit (vào Escrow) hoặc DepositToWallet (vào Available)
            L->>DB: journal cân bằng, khoá tài khoản theo thứ tự id
            H->>DB: COMMIT, thông báo cho gia sư sau commit
            H-->>VN: RspCode 00 Confirm Success
        end
    end
    Note over H,VN: lỗi bất ngờ trả RspCode 99, VNPay gọi lại nên xử lý phải idempotent
```

*Nguồn: `docs/diagrams/seq-thanh-toan-ipn.md`, sơ đồ 1.*

### 3.5.3. Trạng thái của lịch, buổi học và tiền

```mermaid
stateDiagram-v2
    [*] --> AwaitingPayment : Booking.Create, giữ chỗ 15 phút
    AwaitingPayment --> Pending : MarkPaid, IPN thành công
    AwaitingPayment --> Cancelled : học viên hoặc gia sư huỷ
    AwaitingPayment --> Expired : quá hạn thanh toán hoặc buổi đầu đã tới
    Pending --> Confirmed : gia sư Confirm
    Pending --> Rejected : gia sư Reject, hoàn 100%
    Pending --> Cancelled : huỷ, hoàn 100%
    Pending --> Expired : gia sư không phản hồi sau 48 giờ, hoặc buổi đầu đã tới
    Confirmed --> Cancelled : học viên huỷ khi còn đủ 24 giờ, gia sư huỷ có lý do
    Confirmed --> Completed : mọi buổi đã được chốt
    Rejected --> [*]
    Cancelled --> [*]
    Expired --> [*]
    Completed --> [*]
```

*Nguồn: `docs/diagrams/state-booking.md`, sơ đồ 1.*

```mermaid
stateDiagram-v2
    [*] --> Scheduled : sinh cùng lịch, 1 đến 12 buổi
    Scheduled --> Completed : gia sư complete sau giờ kết thúc, hoặc hệ thống tự hoàn thành sau 48 giờ
    Scheduled --> NoShow : gia sư báo học viên vắng
    Scheduled --> Cancelled : buổi sắp tới bị huỷ cùng lịch
    Completed --> [*]
    NoShow --> [*]
    Cancelled --> [*]
```

*Nguồn: `docs/diagrams/state-booking.md`, sơ đồ 2.*

```mermaid
stateDiagram-v2
    [*] --> Unpaid : buổi mới tạo
    Unpaid --> Held : MarkPaid, tiền vào Escrow
    Held --> Refunded : từ chối, huỷ hợp lệ, hết hạn: hoàn 100% vào ví
    Held --> ReleasePending : buổi Completed hoặc NoShow, releaseAfter +24 giờ
    ReleasePending --> Released : job giải ngân, gia sư nhận trừ phí nền tảng
    ReleasePending --> Disputed : học viên khiếu nại trong cửa sổ 24 giờ
    Disputed --> Released : admin chọn release
    Disputed --> Refunded : admin chọn refund
    Released --> [*]
    Refunded --> [*]
```

*Nguồn: `docs/diagrams/state-booking.md`, sơ đồ 3.*

### 3.5.4. Chat và thông báo realtime

```mermaid
sequenceDiagram
    autonumber
    actor A as Người gửi (web hoặc mobile)
    participant HubC as ChatHub /hubs/chat
    participant H as SendMessageCommandHandler
    participant DB as PostgreSQL
    participant PC as PostCommitInterceptor
    participant HubN as NotificationHub
    actor B as Người nhận

    A->>HubC: SendMessage(conversationId, type, content, attachmentId, clientMessageId)
    Note over A,HubC: JWT qua query access_token, chỉ đọc ở đường dẫn /hubs
    HubC->>H: Send SendMessageCommand (cùng Command với REST)
    H->>H: rate limit tin nhắn theo người dùng, kiểm là thành viên
    H->>DB: BEGIN
    H->>DB: cập nhật last_message_at có điều kiện (không lùi khi gửi đồng thời)
    H->>DB: INSERT messages
    H->>H: xếp hàng MessageReceived vào PostCommitActions
    alt người nhận không có kết nối ChatHub
        H->>DB: INSERT hoặc gộp notifications NewMessage theo hội thoại
    end
    H->>DB: COMMIT
    DB-->>PC: giao dịch đã commit
    PC->>HubC: MessageReceived tới mọi kết nối của hai thành viên
    HubC-->>A: MessageReceived (xác nhận, khớp clientMessageId)
    HubC-->>B: MessageReceived
    PC->>HubN: NotificationReceived và UnreadCountChanged (nếu có thông báo mới)
    HubN-->>B: NotificationReceived
    HubC-->>A: trả MessageDto cho lời gọi
    Note over H,PC: rollback hoặc lỗi thì hàng đợi bị bỏ, không phát sự kiện cho dữ liệu chưa lưu
```

*Nguồn: `docs/diagrams/seq-signalr-chat.md`, sơ đồ 1.*

Hai sơ đồ còn lại (kết nối hub, thông báo) nằm ở `docs/diagrams/seq-signalr-chat.md`; đặc tả sự kiện ở `docs/realtime-contract.md`.

### 3.5.5. Trợ giảng AI: nạp tài liệu và hỏi đáp có RAG

```mermaid
sequenceDiagram
    autonumber
    actor U as Học viên hoặc gia sư
    participant API as POST /api/ai/documents
    participant DB as PostgreSQL
    participant W as DocumentIngestionWorker
    participant E as IEmbeddingGenerator (nomic-embed-text)

    U->>API: tải PDF, DOCX hoặc ghi chú
    API->>DB: kiểm quyền (booking đã thanh toán), hạn mức, SHA-256
    Note over API,DB: trùng (owner, booking, sha256) thì trả bản cũ, có unique index
    API->>DB: INSERT learning_documents trạng thái Pending
    API-->>U: 201
    W->>DB: nhận tài liệu Pending (thử lại theo next_attempt_at)
    W->>W: trích văn bản, TextChunker chia đoạn khoảng 1500 ký tự
    W->>E: embedding theo lô, tiền tố search_document
    E-->>W: vector 768 chiều
    W->>DB: INSERT document_chunks (embedding, HNSW cosine), trạng thái Ready
```

*Nguồn: `docs/diagrams/seq-tro-giang-rag.md`, sơ đồ 1.*

```mermaid
sequenceDiagram
    autonumber
    actor U as Người dùng
    participant EP as POST /api/ai/conversations/{id}/messages
    participant H as SendAssistantMessageCommandHandler
    participant R as RagService
    participant DB as PostgreSQL (pgvector)
    participant LLM as IChatClient (Ollama)
    participant G as AssistantGenerator

    U->>EP: nội dung, mode (Hint, Explain, Answer), documentIds tuỳ chọn
    EP->>H: Send SendAssistantMessageCommand
    H->>DB: hội thoại phải của chính mình, chưa đầy
    H->>H: AiInputGuard: chặn nội dung xấu, che PII
    alt có ý định tự hại
        H-->>U: câu trả lời an toàn cố định, không gọi model
    else jailbreak
        H-->>U: câu mẫu từ chối, không gọi model
    else bình thường
        H->>H: kiểm Ollama sẵn sàng, rồi hạn mức ngày (hoàn hạn mức nếu lỗi do máy)
        H->>H: xin chỗ ở IAiConcurrencyGate (hàng đợi sinh)
        H->>R: RetrieveAsync(userId, hội thoại, câu hỏi đã che PII)
        R->>DB: tập tài liệu đọc được và Ready, lọc quyền TRƯỚC khi tìm
        R->>LLM: embedding câu hỏi (tiền tố search_query)
        R->>DB: top-k theo khoảng cách cosine trong tập đã lọc
        R->>R: xác nhận từ khoá LexicalGate (khi bật Hybrid)
        R-->>H: các đoạn trích kèm tiêu đề, trang
        H->>DB: lưu tin nhắn người dùng
        H->>H: PromptBuilder dựng prompt theo mode, đánh số nguồn [n]
        H-->>EP: AssistantReply (luồng sinh)
        EP-->>U: SSE: meta, citations
        EP->>G: StreamAsync
        G->>LLM: GetStreamingResponseAsync
        loop từng token
            LLM-->>G: delta
            G->>G: AiOutputGuard kiểm duyệt ra
            G-->>U: SSE: delta
        end
        G->>G: kiểm trích dẫn [n] đều có thật, đo TTFT
        G->>DB: lưu tin trợ giảng (status, citations, ttft_ms, token), cập nhật hạn mức
        G-->>U: SSE: done (trích dẫn dùng, usage)
    end
    Note over U,G: người dùng đóng kết nối thì tin lưu Cancelled và nhả chỗ sinh ngay
```

*Nguồn: `docs/diagrams/seq-tro-giang-rag.md`, sơ đồ 2.*

### 3.5.6. Đăng nhập Google

Học viên hoặc gia sư bấm nút "Tiếp tục với Google" (web dùng Google Identity Services, mobile dùng `google_sign_in` 7); client gửi ID token tới `POST /api/auth/google`, backend kiểm chữ ký và `aud` rồi phát cặp JWT và refresh token như đăng nhập thường. Nút chỉ hiện khi đã cấu hình Client ID và CSP của web chỉ mở thêm nguồn Google khi cấu hình đó có. **Chưa thử với Client ID thật** (cần tạo trong Google Cloud Console, xem `docs/VIEC-CUA-TOI.md`); chỉ có test với bộ kiểm token giả.

> [Hình 3.1: Màn đăng nhập có nút "Tiếp tục với Google" (web, mobile)] — tệp: CHƯA CÓ (cần chụp, xem danh-sach-hinh-can-chen.md mục 1)

### 3.5.7. Gamification: XP, cấp độ, huy hiệu

Mỗi sự kiện học tập cộng XP đúng một lần nhờ chỉ mục duy nhất `(user_id, kind, ref_id)`: hoàn thành buổi +50, đánh giá +10, nộp bài +20, được chấm bài +15 (+30 nếu điểm từ 8), gia sư chấm bài +10, chơi Quiz Battle +10, thắng +25. Cấp = `floor(sqrt(tổng XP / 100)) + 1`. Huy hiệu (`first_session`, `five_sessions`, `first_review`, `first_submission`, `high_scorer`, `first_battle_win`, `tutor_first_session`, `tutor_ten_sessions`) được xét từ số liệu đếm trên `xp_events`. XP và huy hiệu ghi trong cùng giao dịch với sự kiện gốc nên không lệch.

![Hình 3.2](../screenshots/gamification/thanh-tich-1440-sang.png)
> [Hình 3.2: Trang thành tích: XP, cấp độ, huy hiệu (web)] — tệp: docs/screenshots/gamification/thanh-tich-1440-sang.png

### 3.5.8. Bài tập: giao, nộp, AI chấm sơ bộ, chấm cuối

Gia sư giao bài trong một lịch của mình (học viên nhận thông báo realtime), học viên nộp văn bản (tối đa 8000 ký tự, nộp lại được cho tới khi chấm), có thể gọi AI chấm sơ bộ: mô hình cục bộ trả JSON `{điểm 0-10, nhận xét}` có schema, lưu vào `ai_score`, `ai_feedback` nhưng **không đổi trạng thái** và giao diện ghi rõ chỉ để tham khảo. Điểm chốt (`final_score`, bước 0,5) luôn do gia sư nhập. Lỗi AI (tắt, ngoại tuyến, sai schema) không lưu gì. Concurrency token `xmin` chống ghi đè đồng thời.

```mermaid
sequenceDiagram
    autonumber
    actor GS as Gia sư
    actor HV as Học viên
    participant API as Endpoint
    participant H as Handler
    participant AI as IChatClient (Ollama cục bộ)
    participant DB as PostgreSQL
    participant X as XP và huy hiệu

    GS->>API: POST /api/bookings/{id}/assignments (title, instructions, dueAt)
    API->>H: kiểm gia sư sở hữu lịch (chống IDOR)
    H->>DB: INSERT assignments (Open)
    H-->>HV: thông báo realtime có bài mới

    HV->>API: PUT /api/assignments/{id}/submission (nội dung tối đa 8000 ký tự)
    API->>H: kiểm đúng học viên của bài, chưa chấm cuối
    H->>DB: UPDATE status Submitted, submitted_at
    H->>X: XP AssignmentSubmitted +20 (một lần mỗi bài)
    H-->>GS: thông báo bài đã nộp

    opt gia sư hoặc học viên gọi AI chấm sơ bộ
        GS->>API: POST /api/assignments/{id}/ai-grade
        API->>H: rate limit AI, kiểm đã nộp và chưa chấm cuối
        H->>H: AiInputGuard, hạn mức ngày
        H->>AI: prompt chấm, ép JSON có schema
        alt AI tắt hoặc ngoại tuyến
            H-->>GS: 503 ai.disabled hoặc ai.unavailable, không lưu gì
        else JSON sai schema sau khi thử lại
            H-->>GS: 502 ai.invalid_output
        else hợp lệ
            AI-->>H: điểm 0-10 và nhận xét ngắn
            H->>DB: ai_score, ai_feedback, ai_graded_at (không đổi trạng thái)
            H-->>GS: AssignmentDto kèm điểm AI tham khảo
        end
    end

    GS->>API: POST /api/assignments/{id}/grade (score 0-10 bước 0,5, feedback)
    API->>H: chỉ gia sư của bài, bài đã nộp
    H->>DB: final_score, tutor_feedback, status Graded (xmin chống ghi đè)
    H->>X: học viên +15 XP, +30 nếu điểm từ 8, gia sư +10 XP (một lần mỗi bài)
    X->>DB: INSERT xp_events (UK user_id, kind, ref_id), xét huy hiệu
    H-->>HV: thông báo đã có điểm
```

*Nguồn: `docs/diagrams/seq-bai-tap.md`.*

![Hình 3.3](../screenshots/bai-tap/giao-bai-1440-sang.png)
> [Hình 3.3: Gia sư giao bài tập cho học viên (web)] — tệp: docs/screenshots/bai-tap/giao-bai-1440-sang.png

![Hình 3.4](../screenshots/bai-tap/chi-tiet-hoc-vien-1440-sang.png)
> [Hình 3.4: Chi tiết bài tập phía học viên: bài nộp, điểm AI tham khảo, điểm chốt] — tệp: docs/screenshots/bai-tap/chi-tiet-hoc-vien-1440-sang.png

![Hình 3.5](../screenshots/bai-tap/mobile-cham-diem-gia-su-sang.png)
> [Hình 3.5: Gia sư chấm điểm trên mobile (ảnh golden từ widget test, không phải emulator)] — tệp: docs/screenshots/bai-tap/mobile-cham-diem-gia-su-sang.png

### 3.5.9. Mã giảm giá và sổ cái PromotionExpense

Quyết định ở [ADR 0016](../adr/0016-ngu-nghia-tien-cua-coupon.md): học viên trả `gross - discount`, gia sư nhận như không có mã, **nền tảng chịu phần giảm**. Phần giảm phân bổ cho từng buổi (`booking_sessions.discount_amount`) để giải ngân và hoàn tiền từng buổi vẫn đúng. Tài khoản hệ thống `PromotionExpense` (loại mới của `ledger_accounts`, được âm) ghi chi phí khuyến mãi trong đúng một journal `Release`, nên mọi journal vẫn cân bằng 0 và kiểm toàn vẹn không đổi. Học viên luôn trả tối thiểu 10.000 đồng. Áp mã nằm trong cùng giao dịch tạo lịch, khoá dòng mã (`FOR NO KEY UPDATE`) nên không vượt số lượt khi đặt song song (có test 6 yêu cầu song song, còn 2 lượt, đúng 2 thành công). Kiểm mã bị giới hạn 10 lần mỗi phút và mọi lỗi dùng chung mã `coupon.not_found` để chống dò mã.

```mermaid
sequenceDiagram
    autonumber
    actor HV as Học viên
    participant API as /api/coupons, /api/bookings
    participant V as ValidateCouponQuery
    participant H as CreateBookingCommandHandler
    participant D as Booking (Domain)
    participant DB as PostgreSQL

    HV->>API: POST /api/coupons/validate (code, tổng tiền)
    API->>V: Send ValidateCouponQuery
    V->>DB: đọc mã, kiểm bật, trong hạn, tiền tối thiểu, còn lượt
    V-->>HV: valid, discountAmount, finalAmount (không giữ lượt, 10 lần mỗi phút)
    Note over V,HV: mã không có, đã tắt, chưa tới hạn cùng trả coupon.not_found để chống dò mã

    HV->>API: POST /api/bookings (kèm couponCode)
    API->>H: Send CreateBookingCommand
    H->>DB: BEGIN, khoá lịch gia sư và học viên (advisory lock)
    H->>DB: SELECT coupons FOR NO KEY UPDATE (tuần tự hoá mọi lần giữ lượt của mã)
    H->>H: kiểm lại hiệu lực, per_user_limit, max_redemptions
    H->>D: Booking.ApplyCoupon, discount = min(tính theo gross, gross - 10.000)
    D-->>H: discount của lịch, phân bổ theo tỷ lệ cho từng buổi
    H->>DB: INSERT bookings, booking_sessions, coupon_redemptions, redeemed_count + 1
    H->>DB: COMMIT
    H-->>HV: 201, BookingDto có discountAmount, couponCode, payableAmount
```

```mermaid
sequenceDiagram
    autonumber
    actor HV as Học viên
    participant API as Thanh toán và IPN
    participant L as EscrowLedger
    participant J as Job giải ngân
    participant DB as PostgreSQL

    HV->>API: tạo thanh toán
    API->>DB: payments.amount = total - discount (số học viên thực trả)
    HV->>API: trả qua cổng, IPN thành công
    API->>L: Deposit, MarkPaid
    L->>DB: journal Deposit: GatewayClearing -(trả), Escrow học viên +(trả)
    Note over DB: Escrow giữ đúng amount - discount của từng buổi
    J->>DB: buổi hoàn thành và hết cửa sổ khiếu nại 24 giờ
    J->>L: Release buổi có mã
    L->>DB: một journal Release, tổng bằng 0
    Note over DB: Escrow học viên: -(amount - discount)<br/>Available gia sư: +(amount - phí)<br/>PlatformRevenue: +phí<br/>PromotionExpense: -discount
```

*Nguồn: `docs/diagrams/seq-ma-giam-gia.md`.*

![Hình 3.6](../screenshots/ma-giam-gia/dat-lich-co-ma-1440-sang.png)
> [Hình 3.6: Đặt lịch có áp mã giảm giá, hiển thị số phải trả (web)] — tệp: docs/screenshots/ma-giam-gia/dat-lich-co-ma-1440-sang.png

![Hình 3.7](../screenshots/ma-giam-gia/quan-tri-ma-giam-gia-1440-sang.png)
> [Hình 3.7: Quản trị mã giảm giá] — tệp: docs/screenshots/ma-giam-gia/quan-tri-ma-giam-gia-1440-sang.png

> [Hình 3.8: Trang tài chính quản trị có dòng chi khuyến mãi `promotionsFunded`] — tệp: CHƯA CÓ (cần chụp, xem danh-sach-hinh-can-chen.md mục 2)

Hạn chế: mỗi lịch một mã, mã áp cho cả lịch định kỳ (không theo từng buổi), IPN đến muộn sau khi lịch hết hạn không khôi phục lượt mã; chưa thử với VNPay sandbox thật.

### 3.5.10. Blog công khai

Admin viết bài Markdown (nháp hoặc xuất bản, tối đa 5 thẻ, ảnh bìa chỉ https); khách đọc ở `/blog` và `/blog/:slug`. Server không render HTML: web dùng `react-markdown` 10.1.0 và mobile dùng `flutter_markdown_plus` với HTML thô bị bỏ, liên kết chỉ http, https, mailto, ảnh chỉ https, không dùng WebView. Lưu ý: CSP của web mở `img-src https:` để hiện ảnh bìa từ host bất kỳ (chủ host ảnh thấy IP người xem).

![Hình 3.9](../screenshots/blog/danh-sach-1440-sang.png)
> [Hình 3.9: Danh sách bài viết blog (web)] — tệp: docs/screenshots/blog/danh-sach-1440-sang.png

![Hình 3.10](../screenshots/blog/quan-tri-1440-sang.png)
> [Hình 3.10: Quản trị blog] — tệp: docs/screenshots/blog/quan-tri-1440-sang.png

### 3.5.11. Quiz Battle: đấu trắc nghiệm realtime 1-1

Hai học viên đấu 5 câu (20 giây mỗi câu) qua hub `/hubs/quiz-battle`. Quyết định ở [ADR 0018](../adr/0018-quiz-battle.md): **server điều khiển** bằng đồng hồ server (client chỉ đếm ngược từ `deadline`), câu hỏi gửi không kèm đáp án, nhận đáp án lần đầu và trước hạn; điểm 100 cộng thưởng tốc độ tới 50. Trạng thái sống chỉ ở bộ nhớ một instance (mỗi phòng một `SemaphoreSlim`); CSDL chỉ lưu kết quả cuối trong một giao dịch (điểm, hạng, đáp án từng câu, XP, huy hiệu) và `MatchFinished` chỉ phát sau commit. Mất kết nối quá 30 giây bị xử thua và đối thủ không được cộng XP (chống farm bằng hai tài khoản). Cuộc đua vào ghế 2 do chỉ mục duy nhất `(match_id, seat)` phân xử; tối đa 3 trận mở mỗi người. Ngân hàng câu hỏi seed 60 câu tiếng Việt, admin quản lý.

```mermaid
sequenceDiagram
    autonumber
    actor A as Học viên A (chủ phòng)
    actor B as Học viên B
    participant API as REST /api/quiz-battle
    participant Hub as Hub quiz-battle
    participant E as QuizBattleEngine
    participant DB as PostgreSQL

    A->>API: POST /matches (subjectKey) hoặc /matches/quick
    API->>DB: INSERT quiz_battle_matches (Waiting, mã 6 ký tự), participant ghế 1
    API-->>A: MatchTicketDto (code)
    A->>Hub: JoinMatch
    B->>API: POST /matches/join (code)
    API->>DB: INSERT participant ghế 2 (UK match_id, seat, người thua cuộc đua nhận 409)
    API-->>B: MatchTicketDto
    B->>Hub: JoinMatch
    Hub-->>A: OpponentJoined
    A->>Hub: Ready
    B->>Hub: Ready
    Hub->>E: cả hai sẵn sàng, bắt đầu trận
    E-->>A: MatchStarted
    E-->>B: MatchStarted

    loop mỗi câu (mặc định 5 câu, 20 giây)
        E-->>A: QuestionStarted (4 lựa chọn, deadline UTC, không có đáp án)
        E-->>B: QuestionStarted
        A->>Hub: SubmitAnswer (questionIndex, choice)
        Hub->>E: nhận lần đầu và trước hạn, chấm 100 + thưởng tốc độ tới 50
        E-->>B: OpponentAnswered (không lộ lựa chọn)
        B->>Hub: SubmitAnswer
        E->>E: đóng câu khi cả hai đã trả lời hoặc hết giờ
        E-->>A: QuestionResult (đáp án đúng, giải thích, điểm)
        E-->>B: QuestionResult
    end
```

```mermaid
sequenceDiagram
    autonumber
    participant E as QuizBattleEngine
    participant C as CompleteQuizBattleMatchCommand
    participant DB as PostgreSQL
    participant Hub as Hub quiz-battle
    actor A as Học viên A
    actor B as Học viên B

    E->>C: hết câu cuối, gửi điểm và đáp án từng câu
    C->>DB: BEGIN
    C->>DB: UPDATE match Finished, participants (điểm, hạng, is_winner)
    C->>DB: INSERT quiz_battle_answers, xp_events (chơi +10, thắng +25), user_badges first_battle_win
    C->>DB: COMMIT (idempotent: trận đã kết thúc thì trả lại kết quả đã lưu)
    C-->>E: kết quả
    E->>Hub: phát sau commit
    Hub-->>A: MatchFinished
    Hub-->>B: MatchFinished
    Note over C,DB: lưu lỗi thì thử lại 3 lần rồi báo ServerError, không XP

    alt một bên mất kết nối quá 30 giây giữa trận
        E->>C: xử thua, end_reason OpponentDisconnected, trận Abandoned
        Note over C: người còn lại thắng nhưng không cộng XP và không vào bảng xếp hạng (chống farm bằng hai tài khoản)
        E->>Hub: MatchFinished cho người còn lại
    else nối lại trong 30 giây
        A->>Hub: JoinMatch lại, nhận ảnh chụp trạng thái và câu đang mở
    end
```

*Nguồn: `docs/diagrams/seq-quiz-battle.md`; hợp đồng sự kiện ở `docs/realtime-contract.md` mục 4.*

![Hình 3.11](../screenshots/quiz-battle/web-cau-hoi-1440-sang.png)
> [Hình 3.11: Màn câu hỏi của trận Quiz Battle (web)] — tệp: docs/screenshots/quiz-battle/web-cau-hoi-1440-sang.png

![Hình 3.12](../screenshots/quiz-battle/web-tong-ket-1440-sang.png)
> [Hình 3.12: Tổng kết trận (web)] — tệp: docs/screenshots/quiz-battle/web-tong-ket-1440-sang.png

![Hình 3.13](../screenshots/quiz-battle/mobile-xep-hang-sang.png)
> [Hình 3.13: Bảng xếp hạng Quiz Battle trên mobile (ảnh golden từ widget test)] — tệp: docs/screenshots/quiz-battle/mobile-xep-hang-sang.png

### 3.5.12. Trạng thái bài tập và trận Quiz Battle

```mermaid
stateDiagram-v2
    [*] --> Open : gia sư giao bài
    Open --> Submitted : học viên nộp
    Submitted --> Submitted : nộp lại, hoặc gọi AI chấm sơ bộ (chỉ ghi ai_score)
    Submitted --> Graded : gia sư chấm điểm cuối
    Graded --> [*]
```

```mermaid
stateDiagram-v2
    [*] --> Waiting : tạo phòng riêng hoặc phòng ghép nhanh
    Waiting --> InProgress : đủ hai người và cả hai Ready
    Waiting --> Abandoned : quá 15 phút (Expired)
    InProgress --> Finished : hết các câu, lưu kết quả và XP
    InProgress --> Abandoned : một bên mất kết nối quá 30 giây, hoặc API khởi động lại giữa trận
    Finished --> [*]
    Abandoned --> [*]
```

*Nguồn: `docs/diagrams/state-booking.md`, mục 5 và 6. Mã giảm giá không thêm trạng thái mới cho lịch, buổi hay tiền buổi học.*

## 3.6. Thiết kế API

- **Phong cách**: REST/JSON dưới `/api`, tài liệu OpenAPI hiển thị qua Scalar tại `/scalar`; phân trang `?page=&pageSize=` trả `PagedResult<T>`; lỗi dạng `ProblemDetails` có `code` ổn định (tiếng Anh) và `detail` tiếng Việt (ADR 0003).
- **Nhóm endpoint chính**:

| Nhóm | Ví dụ endpoint | Quyền |
|---|---|---|
| Xác thực | `/api/auth/*` (đăng ký, đăng nhập, refresh, đăng xuất, quên mật khẩu) | Công khai / người dùng |
| Gia sư công khai | `GET /api/tutors`, `GET /api/tutors/{id}` | Công khai, rate limit `public` |
| Hồ sơ gia sư | `/api/tutors/me/*` | Gia sư |
| Đặt lịch | `/api/bookings`, `.../confirm`, `.../sessions/{sid}/complete`, `.../dispute` | Học viên / gia sư theo quyền sở hữu |
| Thanh toán | `POST /api/bookings/{id}/payments`, `GET /api/payments/vnpay/ipn`, `GET /api/payments/{txnRef}` | Chủ lịch; IPN ẩn danh có kiểm chữ ký |
| Ví | `/api/wallet`, rút tiền | Chủ ví |
| Quản trị | `/api/admin/tutors/*`, `/api/admin/finance/integrity` | Admin |
| Trợ giảng AI | `/api/ai/conversations`, `POST /api/ai/conversations/{id}/messages` (SSE), `/api/ai/documents` | Chủ tài nguyên |
| Phòng học | `GET /api/classroom/sessions/{id}` | Đúng hai người của booking, trong cửa sổ giờ học |
| Gamification | `GET /api/gamification/me` | Người dùng đăng nhập |
| Bài tập | `POST /api/bookings/{id}/assignments`, `/api/assignments/{id}`, `PUT .../submission`, `POST .../ai-grade`, `POST .../grade` | Gia sư giao và chấm, học viên nộp; kiểm chủ sở hữu |
| Mã giảm giá | `POST /api/coupons/validate`; `/api/admin/coupons` | Học viên (rate limit 10 lần/phút); Admin |
| Blog | `GET /api/blog`, `/api/blog/{slug}`; `/api/admin/blog` | Công khai; Admin |
| Quiz Battle | `/api/quiz-battle/matches`, `/matches/join`, `/matches/quick`, `/leaderboard`; `/api/admin/quiz-battle/questions` | Student; Admin |
| Hub | `/hubs/chat`, `/hubs/notifications`, `/hubs/classroom`, `/hubs/quiz-battle` | JWT (quiz-battle chỉ Student) |

- **Hợp đồng sự kiện hub** ở `docs/realtime-contract.md`; hợp đồng AI ở `docs/ai-contract.md`.
- **Client sinh từ OpenAPI**: web chạy `npm run gen:api`; mobile có contract test chạy với API thật.

## 3.7. Thiết kế giao diện

Web và mobile tuân theo hệ thống thiết kế riêng của dự án (màu, font, khoảng cách, component, chuyển động) với giao diện sáng và tối; web được kiểm khả năng truy cập bằng axe (WCAG AA) trên 14 trang × 2 chủ đề (giai đoạn 5). Ảnh màn hình ở mục 4.3.

## 3.8. Thiết kế bảo mật

Các biện pháp thiết kế chính (nguồn: ADR và PROGRESS):

| Rủi ro (OWASP) | Biện pháp |
|---|---|
| Kiểm soát truy cập, IDOR | `RequireAuthorization` + policy; handler kiểm quyền sở hữu; RAG lọc quyền tài liệu **trước** khi tìm vector; tải tệp qua endpoint có phân quyền |
| Xác thực | Identity băm mật khẩu, khoá tài khoản; JWT 15 phút; refresh xoay vòng, phát hiện dùng lại; rate limit riêng cho đăng nhập và refresh |
| Sai sót mật mã/cấu hình | Khoá JWT ≥ 32 byte kiểm lúc khởi động; bí mật qua user-secrets/biến môi trường; `App:WebBaseUrl` phải https ngoài môi trường dev |
| Injection | EF Core tham số hoá; kiểm magic bytes tệp tải lên; bộ lọc prompt injection cho AI |
| Toàn vẹn thanh toán | Kiểm chữ ký HMAC, `vnp_TmnCode`, số tiền; IPN idempotent; chặn dùng URL thanh toán làm IPN giả; cổng giả lập bị khoá ngoài Development/Testing trừ khi bật cờ rõ ràng |
| Quyền riêng tư AI | Endpoint AI chỉ cục bộ (trừ cờ rõ ràng); che thông tin cá nhân; trang quản trị AI chỉ có số liệu, không có nội dung hội thoại |

| Phiên sau khi khoá tài khoản (L1) | Access token mang claim `sst` = HMAC-SHA256 của security stamp (cắt 16 byte); `JwtBearerEvents.OnTokenValidated` so với stamp hiện tại và trạng thái khoá, cache theo người dùng tối đa 60 giây, thu hồi tức thì trên cùng instance sau commit khi khoá hoặc đặt lại mật khẩu (ADR 0017, phần A) |
| Đánh cắp refresh token qua XSS (M1) | Chế độ cookie HttpOnly `tp_rt` **tuỳ chọn, mặc định tắt** (`Auth:RefreshCookie:Enabled`); chỉ cho client gửi `X-Client: web`; chống CSRF bằng header tuỳ chỉnh, kiểm `Origin` trong danh sách CORS và cookie `Path` hẹp (ADR 0017, phần B) |
| Lạm dụng mã giảm giá | Khoá dòng khi áp mã, `per_user_limit`, rate limit kiểm mã, thông báo lỗi không lộ giới hạn nội bộ (ADR 0016) |
| Gian lận Quiz Battle | Server giữ đáp án và đồng hồ, không XP cho trận bị xử thua, giới hạn trận mở và tốc độ thao tác hub (ADR 0018) |
| Nội dung người dùng nhập (blog, bài tập) | Markdown không render HTML, liên kết và ảnh chỉ giao thức an toàn; AI chấm bài đi qua cùng bộ lọc đầu vào |

Mỗi giai đoạn đều có rà soát bảo mật độc lập; kết quả từng giai đoạn nằm trong `docs/PROGRESS.md` (ví dụ: giai đoạn 3 không có mục Nghiêm trọng/Cao sau khi sửa; giai đoạn 6 có một mục Cao về thu hồi refresh token khi đăng xuất, đã sửa).

**Rà soát bảo mật giai đoạn 8** (`docs/security-audit-phase-8.md`, ngày 2026-11-12, mã đọc tại commit `1fa8837`, do subagent `security-auditor` thực hiện, chỉ đọc mã): không có mục Nghiêm trọng hay Cao; 2 mục Trung bình (một mục chưa xác minh); 13 mục Thấp. Đây là kết quả rà soát, chưa phải xác nhận các mục đã được sửa; báo cáo audit khuyến nghị sửa M1 trước khi triển khai.

- M1 (Trung bình): `appsettings.Production.json` bị `.gitignore` loại nên image dựng từ git thiếu cấu hình production; các khoá an ninh chính đã được `render.yaml` đặt lại bằng biến môi trường.
- M2 (Trung bình, chưa xác minh): `ForwardLimit=1` tin mục cuối của `X-Forwarded-For` khi chưa biết chuỗi proxy thật của Render; cần kiểm sau lần triển khai đầu.
- 13 mục Thấp gồm thiếu `Cache-Control: no-store` cho một số đường dẫn, thiếu `.dockerignore` gốc, `AllowedHosts: "*"`, thiếu HSTS ở API, APK chưa làm rối mã, image nền chưa ghim digest, Caddy chuyển tiếp mọi đường dẫn Ollama, TURN credential tĩnh (hiện chỉ có STUN), v.v.

**Hai mục L1 và M1 của rà soát toàn nhánh** (`docs/reviews/full-review.md`; không trùng với mục M1 của audit giai đoạn 8 ở trên) được xử lý ở [ADR 0017](../adr/0017-refresh-token-cookie.md). Đánh đổi cần nói thẳng: (a) phần A bật mặc định, nhưng kết nối SignalR đang mở không bị cắt khi thu hồi (chỉ kết nối mới bị từ chối) và token phát hành trước khi có claim `sst` sống tới hết 15 phút; (b) phần B tắt mặc định vì web (Cloudflare Pages) và API (Render) là hai site khác nhau, cookie bên thứ ba có thể bị Safari/Firefox chặn khiến đăng nhập hỏng im lặng; khuyến nghị dùng domain tuỳ chỉnh cùng site trước khi bật. Cookie refresh chưa thử trên trình duyệt thật. Test: `AccessTokenStatusCheckerTests`, `AccessTokenRevocationTests`, `RefreshCookieTests`.

Quét tự động (đều chạy bằng Docker): NuGet 7/7 project không có gói lỗ hổng; `npm audit --omit=dev` 0 lỗ hổng; osv-scanner trên `pubspec.lock` (162 gói) không có vấn đề; gitleaks trên 239 commit có 8 phát hiện, cả 8 là dương tính giả (giá trị giữ chỗ hoặc khoá chỉ dùng cho test); trivy trên image API: 0 CRITICAL, 0 HIGH, 17 MEDIUM ở gói hệ điều hành Ubuntu 24.04; 7 action GitHub ghim SHA đều khớp tag.

Giới hạn của lần rà soát: chưa có môi trường Render/Neon thật nên M2 và một số mục chưa kiểm được; chưa chạy DAST (ví dụ OWASP ZAP); chưa quét image web bằng trivy; gitleaks dùng bộ quy tắc mặc định.
