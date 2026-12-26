# ADR 0030 — Nhắc học viên treo máy trong phòng học

Ngày: 2026-12-25. Trạng thái: chấp nhận.

## Bối cảnh
Gia sư cần biết học viên có thật sự ngồi học hay chỉ mở máy rồi bỏ đi. Yêu cầu gồm hai dấu hiệu, gia sư tự chỉnh thời gian: (1) không có mặt trước camera, ví dụ 15 phút; (2) không tương tác trên màn hình trong thời gian quy định.

Video đi thẳng giữa các máy (WebRTC P2P, ADR 0009), server không thấy hình. Học viên thường là trẻ vị thành niên nên việc theo dõi phải tối thiểu và công khai.

## Quyết định
1. **Máy học viên tự nhận diện, chỉ gửi kết quả.** Mỗi 10 giây app lấy một khung hình từ track camera đang gọi, tìm khuôn mặt bằng ML Kit (`google_mlkit_face_detection`, mô hình đóng gói trong APK) rồi xoá khung hình. Server và gia sư chỉ nhận `{camera, cameraSeconds, idle, idleSeconds}`. Đây là **phát hiện có khuôn mặt**, không nhận dạng người, không lưu đặc trưng khuôn mặt.
2. **Mặc định tắt, học viên luôn biết.** Gia sư bật trong "Công cụ lớp", mỗi mục 1–60 phút hoặc tắt riêng. Học viên thấy dải thông báo nêu ngưỡng và cách xử lý hình.
3. **Nhắc học viên trước, báo gia sư sau.** Trước ngưỡng 60 giây (hoặc nửa ngưỡng nếu ngắn hơn) máy học viên rung và hiện lời nhắc. Nhắc thao tác tắt khi chạm bất kỳ đâu; nhắc camera chỉ tắt khi thấy khuôn mặt.
4. **Một lần thấy mặt là đếm lại từ đầu.** Học viên cúi viết bài có thể không được nhận ra trong vài khung hình; ngưỡng tính theo khoảng vắng **liên tục** nên không báo nhầm vì vậy. Tắt camera vẫn tính vào cùng một bộ đếm.
5. **Không theo dõi được thì nói rõ.** Nhận diện hỏng 3 lần liền ⇒ `unavailable`, gia sư thấy "Máy học viên không nhận diện được khuôn mặt", không phải "Đang học" và cũng không bị báo vắng. Quá 150 giây không có báo cáo ⇒ "Mất tín hiệu".
6. **Không đếm khi giải lao** (đồng hồ giải lao, ADR 0023), và trên máy đã nhường video cho thiết bị khác của chính học viên.
7. **Trạng thái trong bộ nhớ phòng** (`WhiteboardStore`), như đồng hồ giải lao và bình chọn: không migration, không lưu lịch sử vắng mặt. Báo cáo chỉ gửi tới kết nối của gia sư; học viên lớp nhóm không thấy của nhau.

8. **Báo khi học viên rời app** (mục thứ ba, bật/tắt riêng). Máy học viên báo ngay lúc app ra nền; máy gia sư chờ 10 giây rồi mới cảnh báo để bỏ qua lúc lỡ tay. App ở nền quá 30 giây tự ngắt kết nối, nên server và máy gia sư giữ lại báo cáo "rời app" cho tới khi học viên vào lại; nếu không, cảnh báo sẽ biến mất đúng lúc cần. App chỉ biết là mình đang ở nền, không biết học viên mở app nào.

## Phương án đã loại
- **Nhận diện trên máy gia sư** từ video nhận về: lớp nhóm phải xử lý 4 luồng trên một điện thoại, và mất hình vì mạng yếu sẽ bị tính là vắng mặt.
- **Gửi ảnh lên server** để nhận diện: tốn băng thông, và ảnh trẻ em rời khỏi máy.
- **Phân tích ánh mắt/độ tập trung:** kém tin cậy và xâm phạm riêng tư hơn mức cần thiết.

## Hệ quả
- Báo cáo do máy học viên gửi nên học viên sửa app có thể gửi sai. Đây là công cụ nhắc nhở, không phải bằng chứng để phạt hay trừ tiền.
- Để ảnh chân dung trước camera thì vẫn được tính là có mặt.
- "Không chạm màn hình" không có nghĩa là không học: học viên có thể ngồi nghe hoặc viết ra giấy. Bảng cài đặt có ghi chú này; gia sư nên đặt ngưỡng đủ dài. Gõ bàn phím ảo của máy không tính là chạm vào app.
- Tắt màn hình, nghe điện thoại hay mở Cài đặt cũng là rời app. Mất mạng trước khi kịp báo thì gia sư chỉ thấy học viên rời phòng.
- ML Kit xử lý hình trên máy và không gửi hình về Google, nhưng thư viện **có gửi số liệu** hiệu năng và mức sử dụng của chính nó ([điều khoản ML Kit](https://developers.google.com/ml-kit/terms)). Điều khoản yêu cầu nhà phát triển báo cho người dùng biết, nên phải nêu trong chính sách riêng tư khi phát hành.
- APK nặng thêm vì có mô hình và thư viện native của ML Kit.
- **Chưa có trên web:** học viên học bằng web không gửi tín hiệu, gia sư thấy "Chưa nhận được tín hiệu".
