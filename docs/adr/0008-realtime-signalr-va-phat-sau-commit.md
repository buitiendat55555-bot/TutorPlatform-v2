# ADR 0008 — Realtime bằng SignalR, lưu trước phát sau, hub dùng chung Command

- Trạng thái: Chấp nhận
- Ngày: 2026-11-05
- Giai đoạn: 4 (Realtime) — quyết định R2, R3, R5, R6, R7 trong `docs/plans/phase-4.md`

## Bối cảnh
Giai đoạn 4 thêm chat 1-1, thông báo realtime và phòng học cho cả web React lẫn app Flutter. Yêu cầu: không mất tin/thông báo khi người nhận offline, không phát sự kiện cho dữ liệu bị rollback, logic phân quyền không bị nhân đôi giữa REST và socket, và chạy được trên một instance Render Free mà không thêm hạ tầng (Redis, message broker).

## Quyết định
1. **SignalR, ba hub có kiểu (R6).** `/hubs/chat`, `/hubs/notifications`, `/hubs/classroom`, đều `Hub<TClient>` và `[Authorize]`. JWT gửi qua header `Authorization` hoặc query `access_token` — query chỉ được đọc khi đường dẫn bắt đầu bằng `/hubs` (trình duyệt không đặt được header cho WebSocket/SSE). `IUserIdProvider` lấy claim `sub`. `CloseOnAuthenticationExpiration = true`: token 15 phút hết hạn thì server đóng kết nối, client nối lại bằng token mới. Message ≤ 64 KB, keep-alive 15 s, timeout client 30 s. Tên phương thức/sự kiện/payload ghi trong [`docs/realtime-contract.md`](../realtime-contract.md) vì OpenAPI không mô tả hub.
2. **Lưu trước, phát sau commit (R2, R5).** Handler không gọi `IHubContext` trực tiếp mà gọi `IRealtimePublisher` (Application) — chỉ **xếp hàng** sự kiện vào `PostCommitActions` của `AppDbContext`. `PostCommitInterceptor` (EF `DbTransactionInterceptor` + `ISaveChangesInterceptor`) chạy hàng đợi khi giao dịch commit (giao dịch tường minh của `EfUnitOfWork` hoặc SaveChanges không có giao dịch), và **bỏ** hàng đợi khi rollback/commit lỗi/SaveChanges lỗi. Thông báo là bản ghi `notifications` thêm vào cùng DbContext của nghiệp vụ (`INotificationService.Notify`) rồi mới đẩy `NotificationReceived` + `UnreadCountChanged`; offline thì đọc lại qua REST. Sự kiện mang `id` để client chống trùng.
3. **Hub chỉ là cổng vào, gọi chung Command (R3).** `ChatHub.SendMessage` và `POST /api/conversations/{id}/messages` cùng gửi `SendMessageCommand`; tương tự đánh dấu đã đọc. Mọi kiểm quyền (thành viên hội thoại, IDOR), validator, rate limit tin nhắn (`Chat:MessagePermitLimit`/`Chat:MessageWindowSeconds`, mặc định 30 tin/10 giây theo người dùng — áp chung cho REST và hub) nằm trong handler. Lỗi nghiệp vụ trên hub đổi thành `HubException` chỉ chứa mã lỗi; REST trả `ProblemDetails` cùng mã. Mobile/web vẫn gửi được qua REST khi socket rớt.
4. **Presence trong bộ nhớ (R7).** `InMemoryPresenceTracker` (singleton) đếm số kết nối theo (hub, user). Dùng để chỉ tạo thông báo `NewMessage` khi người nhận **không** mở kết nối chat (tránh báo trùng), và gộp nhiều tin cùng hội thoại vào một thông báo chưa đọc. `last_read_at` trên `conversation_participants` (chỉ tiến lên) + sự kiện `ConversationRead`; typing chỉ phát, không lưu.
5. **Phân trang con trỏ cho tin nhắn — ngoại lệ có chủ đích của quy tắc `?page=&pageSize=`.** `GET /api/conversations/{id}/messages?before=<messageId>&limit=` trả `{items, nextBefore}` theo index `(conversation_id, sent_at DESC, id DESC)`. Tin mới đến liên tục làm phân trang theo số trang bị lệch (trùng/sót tin khi cuộn lên) và `OFFSET` chậm dần với hội thoại dài; con trỏ ổn định và O(log n). Các danh sách khác (hội thoại, thông báo, giao dịch...) vẫn dùng `PagedResult<T>` với `?page=&pageSize=` theo CLAUDE.md.

## Phương án đã loại
- **Gọi `IHubContext` ngay trong handler**: client có thể nhận tin rồi giao dịch rollback (tin "ma"); Application phụ thuộc ASP.NET.
- **Outbox bảng + worker phát lại**: đảm bảo "ít nhất một lần" kể cả khi tiến trình chết giữa commit và phát, nhưng thêm bảng, worker, độ trễ. Với chat/thông báo, mất một sự kiện realtime hiếm hoi không mất dữ liệu (đã lưu DB, client đồng bộ lại qua REST khi nối lại) nên chưa đáng.
- **Logic gửi tin riêng trong hub**: hai đường kiểm quyền khác nhau là nguồn lỗi IDOR.
- **Phân trang theo trang cho tin nhắn**: lý do ở mục 5.
- **Redis backplane ngay từ đầu**: Render Free chỉ một instance; Redis miễn phí thêm một dịch vụ ngoài phải cấu hình mà chưa cần.

## Hệ quả
- **Chỉ đúng với một instance.** Presence, nhóm SignalR và trạng thái phòng học nằm trong bộ nhớ tiến trình; scale ra nhiều instance cần Redis backplane (`AddStackExchangeRedis`) và chuyển presence sang Redis — ghi ở Backlog. Khởi động lại API làm mất presence (client tự nối lại nên tự phục hồi).
- Có khe hở nhỏ "commit xong nhưng tiến trình chết trước khi phát" ⇒ client không nhận realtime nhưng dữ liệu vẫn đúng qua REST.
- Test tích hợp dùng `HubConnection` thật qua TestServer (long polling) — `HubClient` trong test; luồng trọn vẹn ở `Flows/Phase4FlowTests`.

## Nguồn tài liệu
- ASP.NET Core SignalR — xác thực và phân quyền (token qua query string cho WebSocket/SSE, `CloseOnAuthenticationExpiration`): https://learn.microsoft.com/aspnet/core/signalr/authn-and-authz
- Hub có kiểu `Hub<T>`, `IUserIdProvider`, cấu hình `MaximumReceiveMessageSize`/`KeepAliveInterval`: https://learn.microsoft.com/aspnet/core/signalr/hubs và https://learn.microsoft.com/aspnet/core/signalr/configuration
- Scale-out bằng Redis backplane: https://learn.microsoft.com/aspnet/core/signalr/redis-backplane
- EF Core interceptors (`DbTransactionInterceptor`, `ISaveChangesInterceptor`): https://learn.microsoft.com/ef/core/logging-events-diagnostics/interceptors
