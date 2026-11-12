# Sequence: chat 1-1 và thông báo realtime qua SignalR

Mã nguồn: `Api/Hubs/ChatHub.cs`, `Application/Chat/Messages.cs` (`SendMessageCommandHandler`), `Infrastructure/Realtime/PostCommitInterceptor.cs`, `Infrastructure/Realtime/NotificationDelivery.cs`. Tên sự kiện và payload: [../realtime-contract.md](../realtime-contract.md). Quyết định: [ADR 0008](../adr/0008-realtime-signalr-va-phat-sau-commit.md).

## 1. Gửi tin nhắn (lưu trước, phát sau commit)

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

## 2. Đã đọc và đang gõ

```mermaid
sequenceDiagram
    autonumber
    actor B as Người nhận
    participant HubC as ChatHub
    participant H as MarkConversationReadCommandHandler
    participant DB as PostgreSQL
    actor A as Người gửi

    B->>HubC: Typing(conversationId, true)
    HubC-->>A: TypingChanged (không lưu, tối đa 1 sự kiện mỗi 2 giây)
    B->>HubC: MarkRead(conversationId, upToMessageId)
    HubC->>H: Send MarkConversationReadCommand
    H->>DB: UPDATE last_read_at có điều kiện (mốc không lùi)
    alt có dòng thay đổi
        H-->>HubC: ConversationReadDto
        HubC-->>A: ConversationRead (sau commit)
    end
```

## 3. Vòng đời kết nối và token hết hạn

```mermaid
sequenceDiagram
    autonumber
    participant C as Client
    participant S as Hub
    C->>S: nối WebSocket, access_token (JWT 15 phút)
    S->>S: giới hạn số kết nối mỗi người mỗi hub, ghi presence trong bộ nhớ
    S-->>C: kết nối thành công
    Note over C,S: token hết hạn thì server đóng kết nối
    S--xC: đóng kết nối
    C->>C: làm mới token bằng refresh token, nối lại
```

Giới hạn: presence, trạng thái phòng học và limiter nằm trong bộ nhớ nên chỉ đúng với một instance; chạy nhiều instance cần Redis backplane (backlog, ghi ở [../PROGRESS.md](../PROGRESS.md)).
