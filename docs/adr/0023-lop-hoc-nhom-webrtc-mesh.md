# ADR 0023 — Lớp học nhóm (1 gia sư + tối đa 4 học viên) trên WebRTC mesh

- Trạng thái: Chấp nhận (chưa thử trên điện thoại thật với 3–5 máy — xem "Rủi ro")
- Ngày: 2026-11-28
- Liên quan: ADR 0009 (phòng học P2P 1-1), 0022 (lời giảng, "Em chưa hiểu"); `docs/HUONG-DAN-THU-LOP-HOC.md` mục 4

## Bối cảnh
Thầy hướng dẫn yêu cầu phòng học có **1 gia sư + ít nhất 2–3 học viên cùng lúc**. Trước đợt này mỗi phòng gắn với một buổi
của booking 1-1 (đúng 2 người). Hạ tầng miễn phí, không có máy chủ media; quy mô đồ án nhỏ.

## Quyết định
1. **Aggregate riêng `GroupClass`** (bảng `group_classes` + `group_class_enrollments`), không mở rộng `Booking`: gia sư (hồ sơ
   đã duyệt, dạy môn đó) mở lớp 2–4 chỗ, 30–180 phút; học viên đặt/huỷ chỗ tới giờ bắt đầu; gia sư huỷ lớp tới giờ kết thúc
   (học viên nhận thông báo `GroupClassCancelled`). Concurrency token `xmin` trên lớp + đánh dấu lớp "đã sửa" khi thêm/đổi
   chỗ ⇒ hai người tranh chỗ cuối cùng thì người sau nhận 409, không vượt sức chứa (có test song song).
2. **Chống trùng lịch hai chiều**: mở lớp nhóm kiểm buổi 1-1 + lớp nhóm khác của gia sư; đặt lịch 1-1 cũng kiểm lớp nhóm của
   gia sư (và của học viên). Dùng chung khoá `pg_advisory_xact_lock("booking:tutor:{id}")` nên hai luồng không chen nhau.
   Đặt chỗ kiểm học viên không trùng buổi khác của mình.
3. **Học phí chỉ hiển thị** (`pricePerStudent`, VND nguyên). Thanh toán/escrow lớp nhóm **chưa làm** — ghi rõ trên app và báo
   cáo. **Đã chốt 2026-11-29: hướng phát triển** — làm thật cần chia escrow theo học viên và chính sách hoàn tiền khi lớp không đủ người.
4. **Phòng học dùng id lớp làm id phòng**, đi qua đúng REST `/api/classroom/sessions/{id}` và hub `/hubs/classroom` của buổi 1-1
   (`ClassroomAccess` thử buổi 1-1 trước, rồi lớp nhóm). Thành viên = gia sư + học viên đang giữ chỗ; người khác ⇒ 404.
   `whiteboard_snapshots` và `lecture_segments` thêm cột `group_class_id` (nullable, FK) và ràng buộc
   `num_nonnulls(booking_session_id, group_class_id) = 1`.
5. **WebRTC mesh ≤ 5 người** (mỗi máy tối đa 4 phiên P2P). Server chỉ chuyển tín hiệu: `SendSignal` có thêm `toUserId` ⇒ chỉ tới
   kết nối giữ video của người đó; không có `toUserId` giữ hành vi 1-1. Ai nhường khi va chạm offer: gia sư không nhường, học
   viên nhường gia sư, giữa hai học viên người có id lớn hơn nhường (hai bên tự tính ra cùng kết quả).
   App: `GroupCallController` giữ **một `VideoCallController` cho mỗi người khác** (tái dùng nguyên logic perfect negotiation
   đã có test) và chia sẻ một luồng camera/micro (`ownsLocalMedia: false`).
6. **Đổi thiết bị giữ video** (Đợt 0) tổng quát cho nhóm: máy bị thay nhận `hangup(displaced)` "từ" từng người trong phòng.
7. **Tương tác nhiều học viên**: cảm xúc tới mọi người; gia sư thấy **từng học viên giơ tay** và hạ đúng người bằng hub method
   mới `LowerHandOf(sessionId, studentId)` (`ReactionReceived.targetUserId`); thanh mức hiểu bài gộp cả lớp. Đồng hồ giải lao
   dùng chung không đổi.
8. **"Em chưa hiểu" lớp nhóm**: không có booking nên dùng **hội thoại trợ giảng riêng không gắn booking** (app nhận lại theo
   tiêu đề "Lớp nhóm: …"); server kiểm người gọi là thành viên lớp, lấy lời giảng của phòng nhóm. Lớp nhóm chưa có tài liệu
   buổi học (RAG) ở đợt này.
9. **Tóm tắt tự động**: job nền tạo cho **từng học viên** đang giữ chỗ (hạn mức của chính họ), nguồn = bảng trắng + lời giảng
   của lớp; nhận ra đã tạo bằng tiêu đề "Tóm tắt: <tên lớp>" sau giờ kết thúc.
10. **Web chỉ báo "học trên ứng dụng"** khi mở phòng lớp nhóm (web là bản tối giản theo góp ý của thầy).

## Phương án đã loại / hoãn
- **SFU (LiveKit/mediasoup)**: cần máy chủ media chạy liên tục (không có gói miễn phí phù hợp Render 512 MB) — để dành khi lớp
  > 5 người. Với 5 người, mỗi máy gửi 4 luồng: 720p ~1,5 Mbps/luồng ⇒ ~6 Mbps tải lên; app không giới hạn độ phân giải ở đợt
  này (việc cần đo trên máy thật).
- **Mở rộng `Booking` cho nhiều học viên**: đụng ví escrow, khiếu nại, đánh giá, bài tập (đều giả định 1 học viên) ⇒ rủi ro cao.
- **Danh sách bạn cùng lớp cho học viên**: API chỉ trả số chỗ; tên học viên chỉ gia sư của lớp thấy (riêng tư). Trong phòng thì
  ai cũng thấy tên người đang có mặt (như mọi lớp học trực tuyến).

## Rủi ro và việc cần kiểm
- **Chưa thử mesh 3–5 điện thoại thật**: CPU/pin khi mã hoá 4 luồng, Wi-Fi yếu. Test tự động dùng cổng WebRTC giả.
- Không có TURN mặc định: mạng chặn UDP thì từng cặp có thể không nối được (dải "mất video" + Jitsi dự phòng không có cho lớp
  nhóm vì không có booking để lưu link).
- Học viên huỷ chỗ khi đang trong phòng (chỉ được trước giờ học nên ít gặp) vẫn ở trong phòng tới khi rời.

## Hệ quả
- Migration `AddGroupClasses` (2 bảng mới, 2 cột + 2 check constraint), **chưa áp dụng lên Neon**.
- API mới `/api/group-classes` (7 endpoint), hub thêm `LowerHandOf`, `SignalRequest.toUserId`, `ReactionReceived.targetUserId`,
  `ClassroomSessionDto.isGroup/groupTitle/capacity/members`. Client web sinh từ OpenAPI cần `npm run gen:api` khi chạy API.
- Seed demo thêm 1 lớp nhóm sắp diễn ra (gia sư Lan + học viên Gia Bảo, Khánh Linh).
