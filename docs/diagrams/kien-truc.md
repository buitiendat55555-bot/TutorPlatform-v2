# Sơ đồ kiến trúc

Nguồn: [Quy ước kỹ thuật](../QUY-UOC.md), [ADR 0001](../adr/0001-monorepo-clean-architecture.md), [ADR 0003](../adr/0003-cqrs-mediator-result.md), [ADR 0008](../adr/0008-realtime-signalr-va-phat-sau-commit.md), [ADR 0012](../adr/0012-tro-giang-ai-cuc-bo.md).

## 1. Tổng thể hệ thống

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
    Google["Google Identity<br/>tuỳ chọn, cần Client ID"]
    Tunnel["Cloudflare Tunnel<br/>tuỳ chọn, chỉ bản demo công khai"]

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
    Infra -.->|"kiểm ID token"| Google
    Infra -.->|"AI:Endpoint từ xa"| Tunnel
    Tunnel -.-> Ollama
    Infra <-->|"URL thanh toán, IPN"| VNPay
```

Bốn hub: `/hubs/chat`, `/hubs/notifications`, `/hubs/classroom` (bảng trắng và signaling WebRTC) và `/hubs/quiz-battle` (đấu trắc nghiệm 1-1, chỉ học viên, xem mục 6). Media video đi thẳng giữa hai client ([ADR 0009](../adr/0009-phong-hoc-webrtc-p2p.md)).

## 2. Clean Architecture bốn lớp

Chiều phụ thuộc `Domain <- Application <- Infrastructure, Api`, giữ bằng test kiến trúc.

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

Dịch vụ ngoài tuỳ chọn (mặc định không cần): Google (đăng nhập, chỉ hiện nút khi có Client ID), Cloudflare Tunnel (đưa Ollama ở máy nhà tới backend cloud, `AI:AllowRemoteEndpoint`), Brevo thay Mailpit, VNPay sandbox thay cổng giả lập. Application chỉ tham chiếu `Microsoft.Extensions.AI.Abstractions`, không biết Ollama. Dịch vụ ngoài đều sau interface có bản cài cục bộ (`IFileStorage` ghi ổ đĩa, `IEmailSender` SMTP, `IPushSender` hiện là `NoOpPushSender`).

## 3. Đường đi một request (CQRS nhẹ)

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

## 4. Realtime: lưu trước, phát sau commit

```mermaid
flowchart LR
    H["Handler"] -->|"xếp hàng sự kiện"| Q["PostCommitActions<br/>trong AppDbContext"]
    H -->|"SaveChanges, commit"| DB[("PostgreSQL")]
    DB -->|"commit thành công"| I["PostCommitInterceptor"]
    I -->|"chạy hàng đợi"| T["IRealtimeTransport<br/>SignalR hub context"]
    T --> U["Mọi kết nối của người nhận"]
    DB -.->|"rollback hoặc lỗi"| X["bỏ hàng đợi, không phát"]
```

## 5. Trợ giảng AI cục bộ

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

Không có AI đám mây: `AI:Endpoint` phải là địa chỉ cục bộ, trừ khi bật rõ `AI:AllowRemoteEndpoint` (bản demo công khai dùng Cloudflare Tunnel, xem [trien-khai.md](trien-khai.md)).

## 6. Quiz Battle: server điều khiển, trạng thái sống trong bộ nhớ

Nguồn: [ADR 0018](../adr/0018-quiz-battle.md), [realtime-contract.md](../realtime-contract.md) mục 4. Phòng tạo và vào bằng REST (`/api/quiz-battle/*`), trận chạy qua hub; kết quả cuối ghi một lần vào PostgreSQL.

```mermaid
flowchart LR
    C1["Học viên A<br/>web hoặc mobile"] <-->|"SignalR /hubs/quiz-battle"| Hub["QuizBattleHub<br/>JoinMatch, Ready, SubmitAnswer, LeaveMatch"]
    C2["Học viên B"] <-->|"SignalR"| Hub
    C1 -->|"REST tạo phòng, vào bằng mã, ghép nhanh"| Api["Endpoint /api/quiz-battle"]
    C2 --> Api
    Hub --> Eng["QuizBattleEngine, singleton<br/>mỗi phòng một SemaphoreSlim,<br/>đồng hồ TimeProvider"]
    Eng -->|"QuestionStarted không kèm đáp án,<br/>QuestionResult, MatchFinished"| Hub
    Api --> Cmd["Command: tạo phòng, vào phòng"]
    Cmd --> DB[("PostgreSQL<br/>quiz_battle_*")]
    Eng -->|"hết trận: CompleteQuizBattleMatchCommand,<br/>một giao dịch"| Fin["Lưu kết quả, XP, huy hiệu"]
    Fin --> DB
    Fin -->|"phát sau commit"| Hub
```

Trạng thái sống chỉ ở một instance (như bảng trắng): chạy nhiều instance cần sticky session hoặc backplane, chưa làm. Khởi động lại API giữa trận thì trận đó bị đóng `Abandoned`, không XP.
