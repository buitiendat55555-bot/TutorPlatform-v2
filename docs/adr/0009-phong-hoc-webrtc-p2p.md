# ADR 0009 — Phòng học: WebRTC P2P, signaling qua SignalR, bảng trắng trong bộ nhớ + ảnh chụp

- Trạng thái: Chấp nhận
- Ngày: 2026-11-05
- Giai đoạn: 4 (Realtime) — quyết định R8, R9, R10 trong `docs/plans/phase-4.md`

## Bối cảnh
YEU-CAU mục *Should* có "phòng học trực tuyến: video call (WebRTC/Jitsi nhúng), bảng trắng cộng tác (SignalR)". Buổi học luôn là 1 gia sư – 1 học viên. Hạ tầng phải miễn phí, không thêm dịch vụ tự host, và chỉ đúng hai người của booking được vào phòng, đúng giờ học.

## Quyết định
1. **Video WebRTC P2P, signaling qua `/hubs/classroom` (R8).** Server không xử lý media; chỉ chuyển tiếp `SendSignal({type: offer|answer|ice|hangup, payload ≤ 16 KB})` tới **đối phương** trong phòng (sự kiện `SignalReceived` kèm `fromUserId`). ICE servers lấy từ cấu hình `Classroom:IceServers` và trả cho client qua `GET /api/classroom/sessions/{id}` (`iceServers`): mặc định STUN công khai `stun:stun.l.google.com:19302`; TURN tuỳ chọn — URL ở cấu hình, `Username`/`Credential` chỉ qua user-secrets/biến môi trường.
2. **Link dự phòng.** `Classroom:FallbackMeetingBaseUrl` (mặc định `https://meet.jit.si/`) + id ngẫu nhiên 128 bit, sinh một lần và lưu ở `booking_sessions.meeting_url` (`fallbackMeetingUrl`) — mở trong tab mới khi P2P không nối được (NAT đối xứng, mạng công ty chặn UDP). Bỏ trống cấu hình ⇒ `null`.
3. **Kiểm quyền theo kết nối + cửa sổ giờ (R9).** `JoinSession` chỉ nhận học viên/gia sư của booking `Confirmed`, buổi `Scheduled`, trong `[startsAt − Classroom:JoinBeforeMinutes, endsAt + Classroom:JoinAfterMinutes]` (15/30 phút). Server ghi nhớ kết nối nào ở phòng nào; mọi phương thức khác (`DrawStroke`, `UndoStroke`, `ClearBoard`, `SaveSnapshot`, `SendSignal`) chỉ chạy khi `sessionId` khớp phòng chính kết nối đã join — không tin `sessionId` client gửi. Người ngoài nhận `classroom.session_not_found` (REST 404) như buổi không tồn tại (chống IDOR). Tần suất theo kết nối: vẽ ≤ `Classroom:DrawEventsPerSecond` (60), signal ≤ `Classroom:SignalEventsPerSecond` (50).
4. **Bảng trắng trong bộ nhớ + ảnh chụp (R10).** `WhiteboardStore` (singleton) giữ danh sách nét theo phòng: `Stroke{id, tool, color, width, points[] (toạ độ chuẩn hoá 0..1, ≤ 2000 điểm), text?}`, giới hạn 5000 nét/200 000 điểm mỗi phòng. Người vào sau nhận toàn bộ trạng thái trong kết quả `JoinSession`. Nét vẽ phát cho người kia (không vọng lại người vẽ); undo/xoá theo `id`. Ảnh chụp JSON (`{"version":1,"strokes":[...]}`) lưu bảng `whiteboard_snapshots` khi `SaveSnapshot`, trước `ClearBoard`, và khi người cuối rời phòng/phòng bị dọn vì quá giờ (nếu còn thay đổi chưa lưu) — dùng cho tóm tắt buổi học/RAG ở giai đoạn 7.

## Vì sao không nhúng Jitsi công khai (meet.jit.si)
- Từ 2023 meet.jit.si yêu cầu người tạo phòng đăng nhập (Google/GitHub/Facebook) và giới hạn nhúng iframe trên trang bên thứ ba (hiện cảnh báo, ngắt sau vài phút) — trải nghiệm demo không ổn định, không kiểm soát được.
- Không kiểm được quyền vào phòng: ai biết tên phòng là vào được; không gắn được với booking/cửa sổ giờ.
- Tự host Jitsi (JVB, Prosody, Jicofo) cần VPS nhiều RAM, mở cổng UDP — không có gói miễn phí phù hợp (Render Free không nhận UDP).
- Với 1-1, WebRTC P2P đủ chất lượng và băng thông không đi qua server. Jitsi chỉ giữ vai trò **link dự phòng** mở ngoài.

## Phương án đã loại
- **SFU (LiveKit/mediasoup) tự host**: cần cho nhóm > 2 người; vượt nhu cầu và hạ tầng miễn phí.
- **CRDT (Yjs) cho bảng trắng**: giải xung đột chỉnh sửa đồng thời phức tạp; bảng trắng chỉ thêm/xoá nét theo id nên "nét là bất biến + thứ tự server" là đủ.
- **Lưu mọi nét vào DB ngay**: ghi CSDL mỗi sự kiện vẽ (tới 60/giây) tốn kém mà không cần; ảnh chụp theo mốc đủ cho mục đích xem lại/AI.
- **TURN công khai miễn phí mặc định**: các TURN "free" công khai không ổn định và chuyển tiếp media qua bên thứ ba; để tuỳ chọn cấu hình (vd. Metered/Cloudflare Calls free tier, hoặc coturn tự host — Backlog).

## Hệ quả
- Không có TURN ⇒ một tỉ lệ mạng không nối P2P được; người dùng dùng link dự phòng. Ghi trong README.
- Trạng thái bảng trắng và thành viên phòng chỉ nằm trong một instance; khởi động lại API mất phần chưa chụp. Nhiều instance cần sticky session + backplane (xem ADR 0008).
- Không ghi hình buổi học (Backlog).

## Nguồn tài liệu
- WebRTC — signaling và ICE/STUN/TURN: https://developer.mozilla.org/docs/Web/API/WebRTC_API/Connectivity và https://webrtc.org/getting-started/peer-connections
- `RTCPeerConnection` `iceServers`: https://developer.mozilla.org/docs/Web/API/RTCPeerConnection/RTCPeerConnection
- Thông báo của Jitsi về yêu cầu đăng nhập trên meet.jit.si (2023) và hướng dẫn tự host: https://jitsi.github.io/handbook/docs/devops-guide/
