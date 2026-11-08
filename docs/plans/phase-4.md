# Giai đoạn 4 — Realtime: Kế hoạch triển khai

> **Cho agent thực thi:** làm tuần tự (subagent `backend-dotnet`, skill `signalr-realtime`, `ef-core-migration`, `dotnet-api-feature`). Mỗi task: test trước → code → test xanh → `dotnet csharpier check backend` sạch → commit. Giao diện web/mobile làm ở GD5/GD6; GD4 giao **API + hub + hợp đồng sự kiện** có test.

**Mục tiêu:** SignalR cho chat 1-1 (văn bản, ảnh, file), thông báo realtime (lưu DB + đẩy), bảng trắng cộng tác, phòng học video.

**Tiêu chí xong (ROADMAP):** 2 client chat được; thông báo đặt lịch realtime — integration test dùng 2 `HubConnection` thật qua `TestServer`.

**Kế hoạch tự duyệt** (uỷ quyền 2026-11-04).

## Quyết định thiết kế (đã tự duyệt)

| # | Vấn đề | Phương án chọn | Lý do / phương án bị loại |
|---|---|---|---|
| R1 | Ai được chat với ai | Học viên được mở hội thoại với **gia sư đã duyệt** (hỏi trước khi đặt). Gia sư chỉ mở hội thoại với học viên **đã có booking** với mình (trả lời thì luôn được trong hội thoại đã có). Mỗi cặp (học viên, gia sư) đúng **một** hội thoại (unique). Admin không đọc chat (trừ khi có khiếu nại — backlog). | Marketplace cần hỏi trước khi đặt; chặn gia sư spam học viên lạ. |
| R2 | Lưu trước, phát sau | Tin nhắn/thông báo lưu DB trong giao dịch; **sau khi commit** mới đẩy qua SignalR (hàng đợi "post-commit" trong `IUnitOfWork`/`IRealtimePublisher`). Client nhận kèm `id` để chống trùng; lịch sử qua REST phân trang **con trỏ** (`before=<messageId>`), vì tin mới liên tục làm lệch phân trang theo trang. | Không phát sự kiện cho dữ liệu bị rollback. Ngoại lệ có chủ đích so với quy tắc `?page=` (ghi ADR). |
| R3 | Gửi tin | Cả REST `POST /api/conversations/{id}/messages` và hub `SendMessage` gọi **cùng một Command**. Hub chỉ là cổng vào; mọi kiểm quyền ở handler. | Mobile/web dùng được REST khi socket rớt; logic một chỗ. |
| R4 | Tệp đính kèm chat | Upload trước `POST /api/conversations/{id}/attachments` (multipart, ≤ 10 MB, JPEG/PNG/WebP/GIF/PDF/DOCX/XLSX/PPTX/TXT — kiểm magic bytes; DOCX/XLSX/PPTX là ZIP kiểm thêm `[Content_Types].xml`), nhận `attachmentId`, rồi gửi tin loại `Image`/`File` tham chiếu nó. Tải qua endpoint có phân quyền (người trong hội thoại), `Content-Disposition` (ảnh `inline` + CSP sandbox, file khác `attachment`), `nosniff`. Dọn tệp mồ côi > 24h bằng job. | Như bằng cấp GD2; không phục vụ tĩnh. |
| R5 | Thông báo | Bảng `notifications` (type, title, body, data jsonb, read_at). `INotificationService.Notify(userId, type, args)` thêm entity vào DbContext hiện tại (cùng giao dịch nghiệp vụ) + đăng ký đẩy post-commit tới `Clients.User(id)` (`NotificationHub`). Nội dung tiếng Việt dựng từ resx theo `type`. Gắn vào: đặt lịch đã trả (gia sư), xác nhận/từ chối/huỷ/hết hạn (bên kia), nhắc lịch, tự hoàn thành, giải ngân, khiếu nại mở/giải quyết, rút tiền duyệt/từ chối, hồ sơ gia sư duyệt/từ chối, tin nhắn mới (chỉ khi người nhận **không** có kết nối chat đang mở — tránh trùng). Push mobile: `IPushSender` (bản cục bộ no-op; FCM ở GD6/8). | Lưu + đẩy đảm bảo không mất thông báo khi offline. |
| R6 | Hub | `ChatHub` (`/hubs/chat`), `NotificationHub` (`/hubs/notifications`), `ClassroomHub` (`/hubs/classroom`); `Hub<TClient>` có kiểu; `[Authorize]`; JWT đọc từ query `access_token` chỉ khi path bắt đầu `/hubs`. Định danh user = claim `sub` (`IUserIdProvider`). Mọi lệnh join group kiểm quyền qua handler. Rate limit tin nhắn theo user (vd. 30/10 giây) trong handler (dùng chung với REST). Giới hạn kích thước message SignalR (64 KB). | Theo skill `signalr-realtime`. |
| R7 | Trạng thái online / đã đọc | `IPresenceTracker` trong bộ nhớ (đếm kết nối theo user) — đủ cho 1 instance (Render free). `last_read_at` trên participant, sự kiện `ConversationRead`. Typing indicator chỉ phát, không lưu. Nhiều instance → Redis backplane (backlog, ghi ADR). | Không thêm hạ tầng. |
| R8 | Phòng học video | **WebRTC P2P** (1 gia sư – 1 học viên) với **signaling qua `ClassroomHub`** (relay offer/answer/ICE chỉ giữa 2 người của booking). ICE servers cấu hình `Classroom:IceServers` (mặc định STUN công khai của Google; TURN tuỳ chọn qua cấu hình — bí mật qua user-secrets). Dự phòng: `Classroom:FallbackMeetingBaseUrl` (vd. `https://meet.jit.si/`) sinh link phòng ngẫu nhiên khó đoán lưu ở `booking_sessions.meeting_url`. | Jitsi công khai nay bắt đăng nhập người tạo phòng và khó nhúng; tự host Jitsi nặng. 1-1 P2P đủ tốt, miễn phí; vẫn có link dự phòng. |
| R9 | Cửa sổ vào lớp | Vào phòng (`JoinSession`) chỉ khi là học viên/gia sư của booking `Confirmed`, buổi `Scheduled`, trong khoảng `[StartsAt − 15 phút, EndsAt + 30 phút]` (cấu hình). | Chặn truy cập trái phép và ngoài giờ. |
| R10 | Bảng trắng | Sự kiện nét vẽ (`Stroke{id, tool, color, width, points[]}` — giới hạn ≤ 2000 điểm/nét, toạ độ chuẩn hoá 0..1), `Undo(strokeId)`, `Clear`. Server giữ trạng thái theo phòng **trong bộ nhớ** (giới hạn 5000 nét/phòng) để người vào sau đồng bộ; lưu ảnh chụp JSON vào `whiteboard_snapshots` khi `Clear`/`SaveSnapshot`/hết phòng (để RAG/tóm tắt GD7 dùng). | Đủ cho 1-1; không cần CRDT. |

## Ràng buộc chung
- Như GD2/3: endpoint mỏng; IDOR (không phải thành viên → 404 với REST, `HubException` chung chung với hub); ProblemDetails; mã lỗi `chat.*`, `notification.*`, `classroom.*`; resx; UTC; migration; không log nội dung tin nhắn.
- Nội dung tin nhắn ≤ 4000 ký tự, lưu nguyên văn; client tự escape khi hiển thị (API trả text thuần).
- CORS cho hub: cùng danh sách `Cors:AllowedOrigins`, `AllowCredentials` không cần (token qua query).

---

### Task 1: Domain + persistence chat/thông báo
**Files:** `Domain/Chat/{Conversation, ConversationParticipant, Message, MessageType, ChatAttachment}.cs`, `Domain/Notifications/{Notification, NotificationType}.cs`, `Domain/Classroom/WhiteboardSnapshot.cs`; cấu hình EF + migration `Phase4Realtime` (unique cặp hội thoại, index `messages(conversation_id, sent_at desc, id)`, `notifications(user_id, read_at, created_at desc)`); `docs/erd.md`.
- [ ] Test domain (độ dài, loại tin, đính kèm thuộc hội thoại, đánh dấu đã đọc không lùi thời gian) + migration test. Commit `feat(domain): hoi thoai, tin nhan, thong bao va anh chup bang trang`.

### Task 2: Hạ tầng SignalR + phát sau commit
**Files:** `Api/Hubs/*` khung, `Program.cs` (AddSignalR, MapHub, giới hạn message), JWT query token cho `/hubs`, `IUserIdProvider` theo `sub`, `Application/Common/Realtime/{IRealtimePublisher, IPresenceTracker}`, `Infrastructure/Realtime/*` (post-commit queue gắn `IUnitOfWork`), `IntegrationTests/Infrastructure/HubClient.cs` (tạo `HubConnection` qua `TestServer`).
- [ ] Test: kết nối không token → bị từ chối; token hết hạn → từ chối; sự kiện chỉ đẩy sau commit (rollback → không đẩy). Commit `feat(realtime): ha tang SignalR, xac thuc hub va phat su kien sau commit`.

### Task 3: Chat 1-1
**Endpoints:** `GET /api/conversations?page&pageSize` (kèm đối phương, tin cuối, số chưa đọc), `POST /api/conversations` `{tutorId}` (học viên) hoặc `{studentId}` (gia sư, cần booking) → 200/201 (idempotent), `GET /api/conversations/{id}/messages?before&limit`, `POST /api/conversations/{id}/messages`, `POST /api/conversations/{id}/read`, `POST /api/conversations/{id}/attachments`, `GET /api/conversations/{id}/attachments/{attachmentId}`. Hub `ChatHub`: `SendMessage`, `Typing`, `MarkRead`; client nhận `MessageReceived`, `TypingChanged`, `ConversationRead`.
- [ ] Test (**tiêu chí xong**): 2 HubConnection (học viên + gia sư) — A gửi qua hub, B nhận `MessageReceived` đúng id/nội dung; gửi qua REST cũng đẩy tới B; người thứ ba không nhận; IDOR REST 404; gia sư mở hội thoại với học viên chưa đặt → 403/404; đính kèm giả → 400; rate limit; phân trang con trỏ không trùng/mất. Commit `feat(chat): chat 1-1 realtime co dinh kem`.

### Task 4: Thông báo
**Endpoints:** `GET /api/notifications?unreadOnly&page&pageSize`, `GET /api/notifications/unread-count`, `POST /api/notifications/{id}/read`, `POST /api/notifications/read-all`. Hub `NotificationHub` đẩy `NotificationReceived`. Gắn `INotificationService` vào các handler theo R5 (cùng giao dịch).
- [ ] Test (**tiêu chí xong**): gia sư nối `NotificationHub` → học viên đặt lịch + IPN thành công → gia sư nhận `NotificationReceived` type `BookingPaid`; gia sư confirm → học viên nhận; mọi loại trong R5 tạo đúng bản ghi; giao dịch nghiệp vụ lỗi → không có thông báo; IDOR đánh dấu đã đọc. Commit `feat(notification): thong bao realtime cho dat lich, thanh toan va rut tien`.

### Task 5: Phòng học — bảng trắng + signaling WebRTC
**Endpoints:** `GET /api/classroom/sessions/{sessionId}` (thành viên booking: thông tin buổi, đối phương, `iceServers`, `fallbackMeetingUrl`, `canJoinFrom/Until`). Hub `ClassroomHub`: `JoinSession(sessionId)` → trả trạng thái bảng trắng + ai đang trong phòng; `LeaveSession`; `DrawStroke`, `UndoStroke`, `ClearBoard`, `SaveSnapshot`; `SendSignal(type: offer|answer|ice|hangup, payload)` chuyển cho người còn lại; client nhận `PeerJoined/PeerLeft`, `StrokeDrawn`, `StrokeUndone`, `BoardCleared`, `SignalReceived`.
- [ ] Test: ngoài cửa sổ giờ/không phải thành viên/booking chưa Confirmed → từ chối; 2 client: nét vẽ của A tới B, người vào sau nhận trạng thái; signal chỉ tới đối phương; payload/nét quá lớn → từ chối; snapshot lưu DB. Commit `feat(classroom): bang trang cong tac va signaling WebRTC`.

### Task 6: Luồng end-to-end, seed, client, tài liệu
- [ ] `Flows/Phase4FlowTests`: học viên hỏi gia sư qua chat (2 HubConnection) → đặt + trả → gia sư nhận thông báo realtime → confirm → học viên nhận thông báo → cả hai vào phòng học, vẽ + trao đổi signal.
- [ ] Seed: hội thoại + tin nhắn + thông báo mẫu cho tài khoản demo. Job dọn đính kèm mồ côi.
- [ ] `npm run gen:api`; tài liệu hợp đồng sự kiện hub `docs/realtime-contract.md` (tên phương thức, payload — OpenAPI không mô tả hub); ADR `0008-realtime-signalr-va-phat-sau-commit.md`, `0009-phong-hoc-webrtc-p2p.md`; README.

### Sau các task
`qa-tester`, `code-reviewer`, `security-auditor` (xác thực hub, IDOR group, XSS qua tin nhắn/tên file, upload, DoS hub, rò rỉ thông báo); sửa Nghiêm trọng/Cao; `/check`; ☑ ROADMAP; `docs/PROGRESS.md`; PR → CI xanh → merge.

## Backlog
Redis backplane nhiều instance, FCM push (GD6/8), TURN tự host, ghi hình buổi học, chat nhóm, admin xem chat khi khiếu nại, tìm kiếm tin nhắn.
