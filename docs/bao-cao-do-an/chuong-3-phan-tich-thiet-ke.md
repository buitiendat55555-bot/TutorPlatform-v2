# Chương 3. Phân tích và thiết kế hệ thống

Chương này trình bày tác nhân và use case, mô hình dữ liệu, kiến trúc và các luồng xử lý chính. Mọi sơ đồ viết bằng Mermaid; tên bảng, lớp, phương thức hub và endpoint lấy đúng từ mã nguồn tại nhánh `feat/lop-hoc-tuong-tac`.

Bản phân tích đầy đủ hơn của giai đoạn nền tảng, gồm đặc tả từng use case, ERD đủ cột và 12 luồng nghiệp vụ, nằm ở `docs/bao-cao/chuong-3-phan-tich-thiet-ke.md`, `docs/diagrams/` và `docs/erd.md`. Chương này tập trung vào phần trọng tâm theo góp ý của giảng viên: **ứng dụng di động, lớp học và trợ giảng AI**.

## 3.1. Phân tích yêu cầu

### 3.1.1. Tác nhân

| Tác nhân | Vai trò | Kênh chính |
|---|---|---|
| Khách | Xem trang chủ, tìm và xem hồ sơ gia sư, đăng ký | App, web |
| Học viên | Đặt lịch, thanh toán, vào lớp, phản hồi trong lớp, dùng trợ giảng, ôn tập, học tập trung | App |
| Gia sư | Hồ sơ, lịch rảnh, xác nhận lịch, dạy 1-1 và nhóm, ghi lời giảng, giải lao, kiểm tra nhanh, rút tiền | App, web tối giản |
| Quản trị | Duyệt gia sư, người dùng, giao dịch, khiếu nại, doanh thu | Web |
| Trợ giảng AI | Tác nhân hệ thống: Ollama (chat, thị giác, embedding) và Whisper chạy cục bộ | — |
| VNPay | Hệ thống ngoài: cổng thanh toán (sandbox hoặc cổng giả lập) | — |

### 3.1.2. Yêu cầu chức năng

Danh sách đầy đủ theo MoSCoW ở `docs/YEU-CAU.md`. Bảng dưới gom theo nhóm và ghi trạng thái thật.

| Nhóm | Chức năng | Trạng thái |
|---|---|---|
| Tài khoản | Đăng ký, đăng nhập email và Google, JWT + refresh xoay vòng, quên mật khẩu | Đã làm |
| Gia sư | Hồ sơ, bằng cấp, duyệt; tìm/lọc/sắp xếp/phân trang; lịch rảnh | Đã làm |
| Đặt lịch | Đơn lẻ và định kỳ, chống trùng ở CSDL, huỷ theo chính sách, đánh giá, nhắc lịch | Đã làm |
| Thanh toán | VNPay sandbox và cổng giả lập, ví escrow sổ kép, giải ngân, hoàn tiền, rút tiền, mã giảm giá | Đã làm; VNPay thật chưa khai IPN |
| Thời gian thực | Chat 1-1 (văn bản, ảnh, tệp), thông báo, bảng trắng | Đã làm |
| Lớp học | Video 1-1; lớp nhóm tối đa 5 người; giải lao đồng bộ; cảm xúc và mức hiểu bài; lời giảng Whisper; "Em chưa hiểu"; kiểm tra nhanh; tóm tắt và bài ôn | Đã làm |
| Lớp mở cho khách | Khách vào lớp học thử bằng mã QR, không cần tài khoản; kiểm tra nhanh kiểu Kahoot; hỏi đáp ẩn danh kiểu Slido (thả tim, gia sư đánh dấu đã trả lời hoặc ẩn); màn trình chiếu `/trinh-chieu/<mã>` cho máy chiếu | Đã làm (Đợt 16–17) |
| Trợ giảng AI | Hỏi đáp streaming 3 chế độ; RAG có trích dẫn; quiz/flashcard/kế hoạch; gợi ý gia sư; chụp bài tập + gợi ý từng bước có máy kiểm; hỏi bằng giọng nói | Đã làm |
| Tự học | Thẻ ôn Leitner, học tập trung 25 phút, XP, huy hiệu, Quiz Battle | Đã làm |
| Quản trị | Duyệt gia sư, người dùng, giao dịch, khiếu nại, thống kê | Đã làm (web) |

### 3.1.3. Yêu cầu phi chức năng

| Yêu cầu | Chỉ tiêu | Kết quả đo (Chương 4) |
|---|---|---|
| Hiệu năng API | p95 < 300 ms (trừ AI) | p95 ≤ 38,4 ms (k6, 20 VU) |
| AI | Token đầu tiên < 3 s | 3B: 1,80 s; 7B: 4,60 s (GPU 4 GB, chưa đạt với 7B) |
| Riêng tư | AI chạy offline, không gửi dữ liệu ra ngoài | Đạt ở chế độ mặc định; Gemini chỉ khi bật cờ |
| Bảo mật | OWASP Top 10, rate limit, chống IDOR, không commit bí mật | `/security-review` Đợt 9: không có lỗ hổng cao/trung bình |
| Khả năng chạy | `docker compose up` là chạy; có seed demo | Đạt (`demo-local.sh`) |
| Kiểm thử | Unit, integration, widget, E2E | Mục 4.3 |

## 3.2. Sơ đồ use case

Mermaid không có loại sơ đồ use case riêng nên dùng `flowchart`. Hình bo tròn là tác nhân, hình chữ nhật bo góc là use case. Sơ đồ đầy đủ của giai đoạn nền tảng (36 use case) ở `docs/diagrams/use-case.md`.

```mermaid
flowchart LR
    HV(["Học viên"])
    GS(["Gia sư"])
    QT(["Quản trị"])
    AI(["Trợ giảng AI<br/>Ollama + Whisper cục bộ"])
    VNP(["VNPay / cổng giả lập"])

    subgraph HT["Ứng dụng Gia Sư Việt"]
        direction TB
        subgraph HOC["Tìm và đặt"]
            U1("Gợi ý gia sư bằng mô tả tự nhiên")
            U2("Tìm, lọc, xem hồ sơ gia sư")
            U3("Đặt lịch và thanh toán")
        end
        subgraph LOP["Lớp học trực tuyến"]
            U4("Vào lớp 1-1 / lớp nhóm: video, bảng trắng")
            U5("Ghi lời giảng")
            U6("Đặt đồng hồ giải lao")
            U7("Thả cảm xúc, báo mức hiểu bài")
            U8("Bấm 'Em chưa hiểu'")
            U9("Mở kiểm tra nhanh")
            U10("Trả lời kiểm tra nhanh")
        end
        subgraph TG["Trợ giảng và ôn tập"]
            U11("Hỏi trợ giảng (RAG, 3 chế độ)")
            U12("Chụp bài tập, xin gợi ý từng bước")
            U13("Hỏi bằng giọng nói")
            U14("Tạo bài ôn từ buổi học")
            U15("Ôn thẻ Leitner")
            U16("Học tập trung 25 phút")
        end
        subgraph QTR["Quản trị"]
            U17("Duyệt gia sư, xử lý khiếu nại, đối soát")
        end
    end

    HV --- U1 & U2 & U3 & U4 & U7 & U8 & U10 & U11 & U12 & U13 & U14 & U15 & U16
    GS --- U4 & U5 & U6 & U9 & U14
    QT --- U17
    U3 -.-> VNP
    U1 -.-> AI
    U5 -.-> AI
    U8 -.-> AI
    U9 -.-> AI
    U11 -.-> AI
    U12 -.-> AI
    U13 -.-> AI
    U14 -.-> AI
```

**Đặc tả rút gọn use case "Bấm 'Em chưa hiểu'" (U8).**

| Mục | Nội dung |
|---|---|
| Tác nhân | Học viên (chính), Trợ giảng AI (phụ) |
| Tiền điều kiện | Đang trong buổi học đã thanh toán; gia sư đang bật ghi lời giảng |
| Luồng chính | 1. Học viên bấm "Em chưa hiểu" và gõ chỗ chưa rõ. 2. Hệ thống lấy lời giảng đã chép trong 3 phút gần nhất (≤ 2 400 ký tự). 3. Trợ giảng giải thích lại bằng cách khác, streaming về app. 4. Độc lập với bước trên, học viên có thể thả cảm xúc "Đã hiểu" hoặc "Chậm lại"; gia sư thấy tổng hợp trên thanh mức hiểu bài. |
| Luồng phụ | Chưa có lời giảng (micro im lặng, gia sư chưa bật ghi): app báo rõ lý do thay vì trả lời chung chung (sửa ở Đợt 10) |
| Hậu điều kiện | Câu hỏi lưu vào lịch sử hội thoại; lời giảng **không** lưu kèm |

## 3.3. Thiết kế cơ sở dữ liệu

CSDL có 56 bảng (kể cả bảng Identity), tạo bằng 31 migration EF Core (từ `InitialSchema` đến `AddGuestInvites`). Migration cuối (Đợt 17) chỉ thêm hai bảng `guest_invites` và `guest_invite_guests`, để lời mời khách không mất khi khởi động lại API. Sơ đồ dưới chỉ giữ các thực thể của luồng đặt lịch, thanh toán, lớp học và trợ giảng. Cột lấy đúng từ các lớp trong `TutorPlatform.Domain`. Phần chính giữ hai sơ đồ của luồng đặt lịch, thanh toán và sổ cái ví; hai sơ đồ lớp nhóm – lời giảng và trợ giảng AI – tự học ở Phụ lục B (mục B.7). ERD đầy đủ ở `docs/diagrams/erd.md`.

```mermaid
erDiagram
    users ||--o| tutor_profiles : "là gia sư"
    users ||--o{ bookings : "đặt (học viên)"
    tutor_profiles ||--o{ bookings : "nhận"
    bookings ||--|{ booking_sessions : "gồm"
    bookings ||--o{ payments : "thanh toán"
    ledger_journals ||--|{ ledger_entries : "gồm"
    ledger_accounts ||--o{ ledger_entries : "ghi vào"
    booking_sessions ||--o{ lecture_segments : "lời giảng"
    group_classes ||--o{ lecture_segments : "lời giảng"
    group_classes ||--o{ group_class_enrollments : "học viên"
    tutor_profiles ||--o{ group_classes : "mở lớp"
    learning_documents ||--|{ document_chunks : "chia đoạn"
    users ||--o{ ai_conversations : "hỏi"
    ai_conversations ||--|{ ai_messages : "gồm"
    users ||--o{ ai_study_items : "thẻ, quiz, tóm tắt, bài ôn"
    users ||--o{ focus_sessions : "học tập trung"

    bookings {
        uuid id PK
        uuid student_id FK
        uuid tutor_profile_id FK
        string type "Single | Recurring"
        string status "AwaitingPayment, Pending, Confirmed..."
        decimal total_amount
        decimal discount_amount
        timestamptz paid_at
    }
    booking_sessions {
        uuid id PK
        uuid booking_id FK
        timestamptz starts_at
        timestamptz ends_at "EXCLUDE tstzrange chống trùng"
        decimal amount
        string status
        string payout_status "Unpaid, Held, ReleasePending, Released, Refunded, Disputed"
        timestamptz release_after
    }
    payments {
        uuid id PK
        uuid booking_id FK
        string provider "VnPay | Simulated"
        string txn_ref UK
        decimal amount
        string status
        timestamptz expires_at
    }
    ledger_journals {
        uuid id PK
        string type "Deposit, WalletPayment, Release, Refund, Withdrawal..."
        timestamptz created_at
    }
    ledger_entries {
        uuid id PK
        uuid journal_id FK
        uuid account_id FK
        decimal amount "tổng trong journal = 0"
        decimal balance_after
    }
    group_classes {
        uuid id PK
        uuid tutor_profile_id FK
        string title
        timestamptz starts_at
        int capacity "tối đa 4 học viên"
        decimal price_per_student
    }
    lecture_segments {
        uuid id PK
        uuid booking_session_id FK "hoặc group_class_id"
        uuid speaker_user_id
        timestamptz started_at
        text text "Whisper + chuẩn hoá thuật ngữ"
    }
    document_chunks {
        uuid id PK
        uuid document_id FK
        uuid owner_id
        int ordinal
        text content
        vector embedding "768 chiều, HNSW cosine"
    }
    focus_sessions {
        uuid id PK
        uuid user_id FK
        int duration_seconds
        string status "Running, Completed, Wilted"
        int xp_awarded
    }
```

**Ràng buộc đáng chú ý.**

1. `booking_sessions` có exclusion constraint `tstzrange` theo gia sư và theo học viên, chống đặt trùng giờ kể cả khi có yêu cầu đồng thời (ADR 0004).
2. Mỗi `ledger_journals` có tổng `ledger_entries.amount` bằng 0. Số dư tài khoản người dùng có CHECK ≥ 0 (ADR 0006).
3. `payments.txn_ref` là duy nhất, nên IPN lặp không ghi sổ hai lần.

Trạng thái kiểm tra nhanh, đồng hồ giải lao và hàng đợi bài ôn được giữ **trong bộ nhớ** của tiến trình API (`LiveQuizStore`…). Cách này đơn giản và đủ cho một instance, nhưng là hạn chế khi mở rộng (mục 5.2).

## 3.4. Kiến trúc hệ thống

### 3.4.1. Kiến trúc tổng thể

```mermaid
flowchart TB
    subgraph CL["Ứng dụng khách"]
        APP["App Flutter (Android)<br/>Riverpod · go_router · dio<br/>signalr_netcore · flutter_webrtc · record"]
        WEB["Web React (cơ bản)<br/>TanStack Query · client sinh từ OpenAPI"]
    end

    subgraph API["ASP.NET Core 10 — TutorPlatform.Api"]
        EP["Minimal API endpoints<br/>RequireAuthorization + policy<br/>ProblemDetails · rate limit"]
        HUB["SignalR hubs<br/>/hubs/chat · /hubs/notifications · /hubs/classroom"]
        SSE["SSE: luồng trả lời AI"]
    end

    subgraph APPL["TutorPlatform.Application"]
        MED["Mediator: Command/Query + Handler<br/>FluentValidation · Result&lt;T&gt;"]
        AIS["Trợ giảng: RAG, bài ôn, kiểm tra nhanh,<br/>gợi ý bài tập + bộ giải C#"]
    end

    DOM["TutorPlatform.Domain<br/>entity · value object · sự kiện miền"]

    subgraph INF["TutorPlatform.Infrastructure"]
        EF["EF Core + Npgsql + pgvector"]
        PAY["IPaymentGateway: VNPay / Simulated"]
        AIC["IChatClient · IEmbeddingGenerator<br/>LocalOnlyGuardHandler"]
        STT["Whisper.net"]
        FS["IFileStorage · IEmailSender · IPushSender"]
    end

    PG[("PostgreSQL 17 + pgvector")]
    OL["Ollama cục bộ<br/>qwen2.5 7B/3B · qwen2.5vl:3b · nomic-embed-text"]
    VN["VNPay sandbox"]
    TURN["STUN/TURN"]

    APP & WEB -->|HTTPS + JWT| EP
    APP & WEB <-->|WebSocket| HUB
    APP & WEB -->|SSE| SSE
    APP <-.->|WebRTC media P2P / mesh| APP
    APP -.-> TURN
    EP & HUB & SSE --> MED
    MED --> AIS
    MED --> DOM
    MED -.->|interface| INF
    EF --> PG
    AIC --> OL
    PAY --> VN
```

### 3.4.2. Các quyết định kiến trúc chính

| Quyết định | Lý do | ADR |
|---|---|---|
| Monorepo, Clean Architecture 4 lớp | Nghiệp vụ độc lập framework, test được | 0001 |
| CQRS nhẹ + `Result<T>` | Endpoint mỏng, lỗi nghiệp vụ tường minh | 0003 |
| Exclusion constraint chống trùng lịch | Đúng cả khi đồng thời | 0004 |
| Sổ cái ghi sổ kép cho ví escrow | Số dư luôn khớp tổng bút toán | 0006 |
| Phát sự kiện realtime sau commit | Không phát dữ liệu đã rollback | 0008 |
| WebRTC P2P (1-1), mesh (nhóm ≤ 5) | Không cần máy chủ media | 0009, 0023 |
| AI cục bộ sau `IChatClient` | Riêng tư; đổi nhà cung cấp không sửa nghiệp vụ | 0012, 0021 |
| RAG trên pgvector | Một CSDL cho quan hệ và vector, lọc quyền trong cùng câu SQL | 0013 |
| Máy kiểm đáp án trước khi ghi "đã kiểm" | Mô hình nhỏ hay tính sai | 0024, 0025 |
| Nhận diện "Vở ô li" | Giao diện gần gũi học sinh Việt Nam, khác biệt | 0026 |
| Whisper large-v3-turbo + câu mồi theo môn + lọc VAD | Lời giảng chép đúng thuật ngữ, bỏ đoạn im lặng | 0027 |
| Khách vào lớp bằng mã QR, chỉ giữ băm SHA-256 của vé | Hội đồng thử ngay trên điện thoại, không cần tài khoản; lộ CSDL không lộ vé | 0028 |

## 3.5. Sơ đồ tuần tự

### 3.5.1. Lớp học: lời giảng, "Em chưa hiểu", giải lao, kiểm tra nhanh

Các phương thức hub lấy từ `Api/Hubs/ClassroomHub.cs`. Endpoint lấy từ `Api/Endpoints/ClassroomEndpoints.cs` và `docs/ai-contract.md`.

```mermaid
sequenceDiagram
    autonumber
    actor GS as Gia sư (app)
    actor HV as Học viên (app)
    participant HUB as /hubs/classroom
    participant API as API (endpoint + handler)
    participant W as Whisper.net
    participant DB as PostgreSQL
    participant LLM as Ollama (qwen2.5)

    GS->>HUB: JoinSession(sessionId)
    HV->>HUB: JoinSession(sessionId)
    HUB-->>GS: ClassroomJoinedDto (iceServers, trạng thái lớp)
    GS->>HUB: SendSignal(offer / answer / ICE)
    HUB-->>HV: chuyển tín hiệu, sau đó media đi P2P

    rect rgb(240, 248, 240)
    Note over GS,DB: Ghi lời giảng
    GS->>HUB: SetLectureRecording(true)
    loop mỗi đoạn vài giây
        GS->>API: POST /api/classroom/sessions/{id}/lecture/chunks (PCM 16 kHz)
        API->>API: bỏ đoạn gần như im lặng
        API->>W: chép lời (tiếng Việt)
        W-->>API: văn bản
        API->>API: lọc câu ảo, chuẩn hoá thuật ngữ toán
        API->>DB: INSERT lecture_segments
        API-->>HUB: phát đoạn lời giảng mới sau commit
    end
    end

    rect rgb(248, 244, 236)
    Note over HV,LLM: Em chưa hiểu
    HV->>API: POST /api/ai/conversations/{id}/messages {lectureSessionId}
    API->>DB: lời giảng 3 phút gần nhất (≤ 2 400 ký tự)
    API->>LLM: prompt + thẻ <loi_giang> (dữ liệu, không phải chỉ dẫn)
    LLM-->>HV: SSE: giải thích lại từng đoạn
    HV->>HUB: SendReaction("understood" | "slow_down")
    HUB-->>GS: thanh mức hiểu bài cập nhật
    end

    rect rgb(236, 244, 250)
    Note over GS,HV: Giải lao đồng bộ
    GS->>HUB: SetBreakTimer(học 25 phút / nghỉ 5 phút)
    HUB-->>HV: BreakTimerDto (mốc thời gian máy chủ), app tự đếm, reo chuông khi hết
    end

    rect rgb(250, 240, 245)
    Note over GS,LLM: Kiểm tra nhanh
    GS->>API: POST /api/classroom/sessions/{id}/live-quiz
    API->>DB: khoảng 10 phút lời giảng gần nhất
    API->>LLM: soạn 3 câu trắc nghiệm (JSON schema)
    LLM-->>API: câu hỏi, validator kiểm, sửa tối đa 1 lần
    API-->>HUB: phát câu 1 cho cả lớp
    HV->>HUB: AnswerLiveQuiz(câu, đáp án)
    HUB-->>GS: bảng xếp hạng realtime
    GS->>HUB: StopLiveQuiz
    HUB-->>HV: kết quả + con dấu "Giỏi lắm!"
    end
```

### 3.5.2. Trợ giảng: hỏi có RAG và gợi ý bài tập có máy kiểm

```mermaid
sequenceDiagram
    autonumber
    actor U as Học viên
    participant EP as API
    participant G as AiInputGuard / AiOutputGuard
    participant R as RagService
    participant DB as PostgreSQL + pgvector
    participant LLM as Ollama
    participant S as Bộ giải C#

    U->>EP: POST /api/ai/conversations/{id}/messages (mode Gợi ý/Giải thích/Đáp án)
    EP->>G: kiểm duyệt, che PII, chống jailbreak
    EP->>EP: hạn mức ngày, xin chỗ ở hàng đợi sinh
    EP->>R: RetrieveAsync
    R->>DB: tài liệu được phép (lọc quyền TRƯỚC)
    R->>LLM: embedding câu hỏi (search_query:)
    R->>DB: top-k cosine (HNSW), rồi LexicalGate
    R-->>EP: đoạn trích [1..k]
    EP->>LLM: prompt đánh số nguồn
    loop token
        LLM-->>G: delta
        G-->>U: SSE delta (đã kiểm duyệt ra)
    end
    EP->>EP: kiểm mọi [n] đều tồn tại

    Note over U,S: Chụp bài tập lời văn
    U->>EP: ảnh đề hoặc đề gõ tay
    EP->>LLM: qwen2.5vl:3b đọc ảnh, rồi dỡ model thị giác
    EP->>LLM: lượt 1: đặt ẩn, lập phương trình (JSON)
    EP->>S: giải và thế lại
    EP->>LLM: lượt đối chiếu đề: phép thế số cho từng câu dữ kiện
    EP->>S: chấm từng phép thế
    alt mọi bước qua
        EP-->>U: gợi ý từng bước + nhãn "Máy đã giải lại và kiểm tra"
    else thiếu số liệu / sai
        EP-->>U: gợi ý không mang nhãn, nhắc học viên tự thế số kiểm tra
    end
```

### 3.5.3. Thanh toán: VNPay, IPN và ví escrow

```mermaid
sequenceDiagram
    autonumber
    actor HV as Học viên (app)
    participant API as API
    participant WV as WebView trong app
    participant VN as VNPay / cổng giả lập
    participant DB as PostgreSQL
    participant L as ILedgerService

    HV->>API: POST /api/bookings (giữ chỗ 15 phút, AwaitingPayment)
    alt trả bằng ví đủ số dư
        HV->>API: POST /api/bookings/{id}/pay-with-wallet
        API->>L: chuyển Available, Escrow (journal cân bằng)
        API-->>HV: Thanh toán thành công
    else cổng thanh toán
        HV->>API: POST /api/bookings/{id}/payments
        API-->>HV: paymentUrl (ký HMAC-SHA512)
        HV->>WV: mở URL (chỉ host VNPay hoặc cùng origin API)
        WV->>VN: thanh toán
        VN->>API: IPN (nguồn sự thật)
        API->>DB: SELECT payment FOR UPDATE, kiểm chữ ký, số tiền, trạng thái
        API->>L: Deposit vào Escrow, booking.MarkPaid
        API->>DB: COMMIT, thông báo gia sư sau commit
        VN-->>WV: chuyển về /payments/result
        WV-->>HV: app chặn trang đó, tự hỏi GET /api/payments/{txnRef}
    end
    Note over API,L: Sau buổi học: ReleasePending, hết cửa sổ khiếu nại thì Release cho gia sư.<br/>Huỷ hợp lệ: Refund về ví học viên.
```

Ứng dụng **không tin** tham số `status` trên URL trả về. App chỉ tin kết quả đọc từ API, vì kết quả đó đã được IPN hoặc return URL chốt bằng cùng một luồng có kiểm chữ ký.

## 3.6. Thiết kế giao diện ứng dụng

Nhận diện **"Vở ô li"** (ADR 0026, Đợt 11–12) lấy cảm hứng từ cuốn vở của học sinh Việt Nam:

- nền giấy kẻ ô có lề đỏ; chế độ tối là "bảng đen";
- lời nhắn viết tay mực tím (Patrick Hand); xanh bảng làm màu chính, vàng mai làm điểm nhấn;
- một họ chữ Be Vietnam Pro;
- thẻ và nút có "mép dày" thay cho bóng mờ;
- đồ vật giấy làm điểm nhớ: lịch bloc, vé học có đường xé, thẻ ghi nhớ lật 3D, con dấu "lời phê" và pháo giấy.

Mọi token màu, chữ và khoảng cách nằm ở `mobile/lib/core/theme/`. Font và minh hoạ đóng gói offline. Giao diện được kiểm bằng 332 ảnh golden (360 dp, sáng/tối, chữ phóng 1.3). Web chỉ đồng bộ màu, font và logo.

## 3.7. Thiết kế bảo mật

| Rủi ro (OWASP) | Biện pháp |
|---|---|
| A01 Kiểm soát truy cập | `RequireAuthorization` + policy theo vai trò; handler kiểm quyền sở hữu (chống IDOR); hub kiểm người trong buổi học |
| A02 Mật mã | Mật khẩu băm bằng Identity; refresh token chỉ lưu băm; HMAC-SHA512 cho thanh toán |
| A03 Injection | EF Core tham số hoá; prompt bọc dữ liệu người dùng trong thẻ; `AiInputGuard` |
| A04 Thiết kế | Exclusion constraint, sổ kép, IPN idempotent |
| A05 Cấu hình | Bí mật qua user-secrets và biến môi trường, không commit; CORS chặt; Production chặn cờ demo |
| A07 Xác thực | JWT 15 phút, refresh xoay vòng phát hiện dùng lại; thu hồi khi khoá tài khoản |
| A10 SSRF | `LocalOnlyGuardHandler` chỉ cho AI gọi endpoint đã cấu hình |
| Ứng dụng di động | Token trong kho khoá hệ điều hành; WebView thanh toán chỉ mở host cho phép; bản release bắt buộc HTTPS. Ngoại lệ duy nhất là bản thử LAN (cờ `LAN_TEST`, package `.lan`): chỉ cho HTTP thường tới IPv4 nội bộ đã khai báo lúc build (Đợt 13) |
