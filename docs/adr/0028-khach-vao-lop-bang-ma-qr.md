# ADR 0028 — Khách vào lớp học thử bằng mã QR, không cần tài khoản

- Trạng thái: Chấp nhận
- Ngày: 2026-12-19
- Liên quan: ADR 0023 (lớp nhóm), `docs/realtime-contract.md` mục 3, `docs/BAO-CAO-DOT-16.md`

## Bối cảnh
Lúc bảo vệ, hội đồng cần tự tay thử lớp học trên điện thoại của mình mà không phải đăng ký tài khoản. Họ cần xem lớp, thả cảm xúc và
chơi kiểm tra nhanh (kiểu Kahoot) cùng học viên. Khách không được chạm vào dữ liệu khác của hệ thống.

## Quyết định
1. **Lời mời trong bộ nhớ** (`IGuestInviteStore`, singleton), giống kiểm tra nhanh. Không thêm bảng, không có migration.
   - Chỉ gia sư của buổi tạo được lời mời, và chỉ trong cửa sổ vào lớp.
   - Mã gồm 6 chữ số ngẫu nhiên (`RandomNumberGenerator`).
   - Hạn mặc định 30 phút (tối đa 120 phút), không quá giờ đóng phòng.
   - Tối đa 10 khách (cho phép tới 30).
   - Tạo lại thì có mã mới và khách cũ bị mời ra. Thu hồi (`DELETE`) thì khách nhận `GuestSessionEnded`.
2. **Token khách ≠ JWT.** `POST /api/classroom/guest/join {code, name}` không cần đăng nhập.
   - Endpoint dùng chung rate limit theo IP với nhóm đăng nhập.
   - Mã sai, hết hạn hay đã thu hồi đều trả cùng một lỗi 404, để không lộ mã nào đang tồn tại. Đủ khách thì trả 409.
   - Kết quả là token ngẫu nhiên 256 bit. Server chỉ giữ **băm SHA-256** của token, nên token không mở được `/api/*` hay hub có đăng nhập.
3. **Hub riêng** `/hubs/classroom-guest?guest=<token>` (`[AllowAnonymous]`).
   - Token được kiểm khi nối và ở **mọi** lời gọi, nên hết hạn hay bị thu hồi là bị chặn ngay.
   - Hub chỉ có 4 phương thức: `Join`, `GetLiveQuiz`, `SendReaction` (`understood`/`slow_down`), `AnswerLiveQuiz`.
   - Không có bảng trắng, tín hiệu WebRTC hay lời giảng, tức là khách **không nhận video/âm thanh**.
   - Sự kiện có tên riêng (`GuestLiveQuizStarted`, `GuestLiveQuizScoresChanged`, `GuestLiveQuizEnded`, `GuestSessionEnded`), để mỗi tên sự kiện thuộc đúng một hub (test hợp đồng realtime).
4. **Kiểm tra nhanh nhận khách.** `LiveQuizRun.AddGuest` đưa khách lên bảng xếp hạng với tên "Tên (khách)".
   - Khách đang xem lúc bắt đầu được thêm sẵn. Khách vào giữa chừng được thêm khi nối hoặc khi trả lời.
   - Điểm tính theo tốc độ như học viên. Đáp án chỉ lộ khi câu đã đóng.
5. **Trang web công khai** `/khach/:code`: form "nhãn vở" (mã + tên), rồi màn chờ, cảm xúc, kiểm tra nhanh (đếm ngược, đáp án A–D có hình riêng, bảng xếp hạng trực tiếp, pháo giấy và con dấu "Top 3!").
   - Phiên lưu trong `sessionStorage` của tab, nên tải lại trang không mất phiên.
6. **App gia sư** có mục "Mời khách (mã QR)" trong menu công cụ lớp.
   - Mục này mở bảng có mã QR (`qr_flutter`, nền giấy trắng cả khi giao diện tối để máy ảnh quét chắc) và mã 6 số. Danh sách khách tự cập nhật mỗi 5 giây.
   - Gia sư đổi mã hoặc kết thúc mời được từ bảng này.
   - Khách thả cảm xúc thì gia sư thấy thông báo ngắn.

## Hệ quả
- (+) Không đổi schema, không thêm bảng, nên không phải áp migration lên Neon.
- (+) Bề mặt tấn công nhỏ: 1 endpoint ẩn danh có rate limit, 1 hub với 4 phương thức. Có test bảo mật cho từng nhánh: IDOR (học viên 403, người ngoài 404), mã sai, hết hạn, thu hồi, đủ khách, tên có ký tự điều khiển hay ký tự đảo chiều, token khách gọi API (401), token bịa nối hub.
- (−) Khởi động lại API thì mọi lời mời mất, gia sư phải bấm "Mời khách" lại. Chạy nhiều instance API thì cần chuyển kho sang Redis/DB (hiện Render chạy 1 instance).
- (−) Token nằm trong query string của hub. Trình duyệt bắt buộc như vậy với WebSocket, và JWT của hub thường cũng đi qua query. Log request của Serilog chỉ ghi path, không ghi query. Token sống tối đa 2 giờ và chỉ dùng được cho một buổi.
- (−) Link trong QR là `App:WebBaseUrl` + `/khach/{mã}`. Khi demo LAN, `WebBaseUrl` phải là IP LAN của máy chạy web để điện thoại mở được.

## Cập nhật Đợt 17 (2026-12-19): lời mời lưu bền

- Migration `AddGuestInvites`: bảng `guest_invites` + `guest_invite_guests` (chỉ băm SHA-256 của token, không giữ token gốc).
- Kho trong bộ nhớ vẫn là nơi đọc (hub khách, xác thực token, kiểm tra nhanh) để không đổi đường đi nóng; handler **ghi** xuống DB khi tạo lời mời (lời mời cũ của buổi bị thu hồi), thu hồi, và khi khách vào.
- `GuestInviteRestorer` (hosted service) nạp lại lời mời còn hạn, chưa thu hồi lúc API khởi động ⇒ khởi động lại API thì mã QR và khách đang xem vẫn dùng được. Lỗi CSDL lúc nạp chỉ ghi cảnh báo, API vẫn chạy.
- Mã 6 số duy nhất trong các lời mời chưa thu hồi (unique có điều kiện `revoked_at IS NULL`); lời mời hết hạn trùng mã bị thu hồi khi lưu lời mời mới.
- Kiểm tra nhanh (kiểu Kahoot) vẫn chỉ nằm trong bộ nhớ (một buổi demo, ngắn); chạy nhiều instance vẫn cần kho chung.
- Test: `Invite_SurvivesApiRestart_TokenStillWorks_RevokeIsPersisted` (integration), `Restore_ReloadsInviteAndGuests_SkipsExpired` (unit).
