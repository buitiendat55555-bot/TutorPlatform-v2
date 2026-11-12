# Sơ đồ kiến trúc

Nguồn: [CLAUDE.md](../../CLAUDE.md), [ADR 0001](../adr/0001-monorepo-clean-architecture.md), [ADR 0003](../adr/0003-cqrs-mediator-result.md), [ADR 0008](../adr/0008-realtime-signalr-va-phat-sau-commit.md), [ADR 0012](../adr/0012-tro-giang-ai-cuc-bo.md).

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

Ba hub: `/hubs/chat`, `/hubs/notifications`, `/hubs/classroom` (bảng trắng và signaling WebRTC). Media video đi thẳng giữa hai client ([ADR 0009](../adr/0009-phong-hoc-webrtc-p2p.md)).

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

Application chỉ tham chiếu `Microsoft.Extensions.AI.Abstractions`, không biết Ollama. Dịch vụ ngoài đều sau interface có bản cài cục bộ (`IFileStorage` ghi ổ đĩa, `IEmailSender` SMTP, `IPushSender` hiện là `NoOpPushSender`).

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
