# ADR 0019 — Dịch vụ ngoài bật bằng cấu hình, mặc định cục bộ

- Trạng thái: Chấp nhận (mã đã viết và test bằng HTTP giả; chưa chạy với dịch vụ thật vì chưa có khoá)
- Ngày: 2026-11-23
- Giai đoạn: 8. Bổ sung cho ADR 0015 (triển khai miễn phí).

## Bối cảnh
Bản demo cần Cloudinary (tệp không mất khi Render khởi động lại), FCM (push mobile), TURN (WebRTC qua NAT khó) và Brevo (email thật). Nhưng `docker compose up` phải chạy được khi không có tài khoản cloud nào, và đồ án không có khoá để thử các dịch vụ này trong lúc phát triển.

## Quyết định
1. Mỗi dịch vụ nằm sau interface đã có (`IFileStorage`, `IPushSender`, `IEmailSender`) hoặc một cấu hình (`ClassroomSettings`). Bản cục bộ (đĩa, no-op, Mailpit, STUN) là mặc định.
2. Bật bằng biến môi trường: `Storage__Provider=Cloudinary` + `CLOUDINARY_URL`; `Push__Provider=Fcm` + `Fcm__ServiceAccountJson|Path`; `Classroom__Turn__Urls/SharedSecret`; `Smtp__*` trỏ máy chủ từ xa.
3. Cấu hình sai khi đã bật ⇒ API **không khởi động** (validator options + `ValidateOnStart`, giống VNPay/AI); thông báo lỗi không chứa giá trị bí mật. Không âm thầm quay về bản cục bộ vì sẽ che lỗi vận hành (vd. tệp ghi lên đĩa tạm của Render rồi mất).
4. Không thêm SDK nặng: Cloudinary gọi REST bằng `HttpClient` (chữ ký SHA-1 theo tài liệu), FCM dùng HTTP v1 với JWT RS256 tự ký bằng `System.Security.Cryptography`, TURN dùng công thức TURN REST API (HMAC-SHA1) có sẵn trong BCL.
5. Test chỉ dùng `HttpMessageHandler` giả: kiểm chữ ký, URL, xử lý 4xx/5xx/lỗi mạng, không lộ secret.

## Hệ quả theo từng dịch vụ
- **Cloudinary**: mọi tệp lên `raw` + `type=authenticated`, không có URL công khai; API tải về qua URL ký rồi phát lại bằng endpoint có phân quyền như cũ (giữ nguyên hợp đồng `IFileStorage`, khoá `{category}/{guid}{ext}`). Tệp cũ trên đĩa không được tự chuyển. Có rủi ro công thức chữ ký URL tải về sai chi tiết vì chưa thử thật.
- **FCM**: bảng `device_tokens` (token duy nhất theo SHA-256 vì token dài tới 4096 ký tự vượt giới hạn index); token đổi chủ khi thiết bị đăng nhập tài khoản khác; tối đa 20 thiết bị/người; push gửi sau commit, lỗi FCM chỉ ghi log, token bị FCM báo NOT_FOUND/UNREGISTERED thì xoá.
- **TURN**: credential riêng từng người, hết hạn ≤ 1 giờ, chỉ phát trong `GET /api/classroom/sessions/{id}` (đã kiểm quyền thành viên buổi). HMAC-SHA1 là bắt buộc của giao thức (coturn), nên có `#pragma` giải thích; secret không dùng để băm mật khẩu. Dịch vụ TURN thuê có API credential riêng không khớp cơ chế này.
- **Brevo**: máy chủ từ xa bắt buộc User/Password/From thật và STARTTLS bắt buộc (không hạ cấp); hàng đợi thêm thử lại tối đa 3 lần cho lỗi tạm thời; endpoint admin gửi email thử tới chính mình để kiểm.

## Đã cân nhắc
- Dùng SDK Cloudinary/Firebase Admin: tiện hơn nhưng thêm phụ thuộc lớn và khó kiểm bằng HTTP giả. Từ chối.
- Tự động quay về bản cục bộ khi cấu hình thiếu: dễ vận hành hơn nhưng che lỗi. Từ chối (mục 3).
- URL công khai cho tệp Cloudinary: nhanh hơn nhưng bằng cấp/tài liệu là dữ liệu riêng tư. Từ chối.
