---
name: signalr-realtime
description: Mẫu triển khai SignalR cho chat, thông báo, bảng trắng, streaming AI - phía server .NET, web React và Flutter. Dùng khi làm tính năng realtime.
---
# SignalR

- Hubs trong `TutorPlatform.Api/Hubs`: `ChatHub`, `NotificationHub`, `ClassroomHub` (bảng trắng), `AssistantHub` (stream AI). Map tại `/hubs/<ten>`; `[Authorize]`.
- JWT cho WebSocket: đọc `access_token` từ query string trong `JwtBearerEvents.OnMessageReceived` khi path bắt đầu `/hubs`.
- Dùng hub có kiểu: `Hub<IChatClientContract>`; gửi theo user (`Clients.User(id)`) hoặc group (`conversation:{id}`, `classroom:{bookingId}`), kiểm tra quyền trước khi `Groups.AddToGroupAsync`.
- Tin nhắn lưu DB trước rồi mới broadcast; client nhận kèm `id` để chống trùng; hỗ trợ tải lịch sử qua REST có phân trang.
- Gửi thông báo từ Application layer qua interface `INotifier` (Infrastructure cài bằng `IHubContext`).
- Web: `@microsoft/signalr`, tự reconnect, token factory lấy token mới nhất.
- Flutter: gói `signalr_netcore`, `accessTokenFactory`, reconnect, ngắt khi app vào background.
- Test: integration test dùng `HubConnectionBuilder` với `WithUrl(server.BaseAddress, o => o.HttpMessageHandlerFactory = _ => server.CreateHandler())`.
