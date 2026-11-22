# ADR 0002 — Xác thực: Identity + JWT + refresh token xoay vòng

- Trạng thái: Chấp nhận
- Ngày: 2026-11-04
- Giai đoạn: 1 (Nền backend)

## Bối cảnh
Hệ thống có ba loại client dùng chung một API: web React (Cloudflare Pages, khác domain với API trên Render), ứng dụng Flutter, và các công cụ thử nghiệm (Scalar, curl). Yêu cầu (`docs/YEU-CAU.md`): đăng ký/đăng nhập email + mật khẩu, Google, quên mật khẩu qua email, JWT + refresh token, ba vai trò `Student`/`Tutor`/`Admin`, chống lộ thông tin và OWASP Top 10. Người dùng chốt thêm: **bắt buộc xác nhận email** trước khi đăng nhập.

## Quyết định
1. **ASP.NET Core Identity** (`AppUser : IdentityUser<Guid>`) lo băm mật khẩu, lockout, token xác nhận/đặt lại, liên kết đăng nhập ngoài. Identity nằm ở Infrastructure; Application chỉ thấy `IIdentityService`, `ITokenService`, `ICurrentUser`.
2. **Access token JWT 15 phút** (HS256, khoá ≥ 32 byte đặt qua user-secrets/biến môi trường, kiểm lúc khởi động), claim `sub`, `email`, `name`, `role`, `jti`; `ClockSkew` 30 s. Kiểm hạn bằng `TimeProvider` để test được bằng `FakeTimeProvider`.
3. **Refresh token mờ (opaque)** 256 bit, gửi trong body (không dùng cookie): mobile không có cookie jar tự nhiên, còn web khác domain sẽ cần `SameSite=None` + CSRF. DB chỉ lưu **SHA-256**; hạn trượt 7 ngày.
   - **Xoay vòng** mỗi lần dùng, cùng `family_id`; dùng `UPDATE … WHERE revoked_at IS NULL` trong transaction nên hai request song song chỉ một bên thắng.
   - **Phát hiện dùng lại:** token đã xoay bị dùng lại sau **30 s ân hạn** → thu hồi cả chuỗi. Trong ân hạn chỉ trả 401 để client gọi song song (nhiều tab, retry) không bị đăng xuất. Client vẫn nên gộp refresh về một request (single-flight).
   - Thu hồi cả chuỗi khi logout, đặt lại mật khẩu, Admin khoá tài khoản.
4. **Xác nhận email bắt buộc, kèm mật khẩu.** Đăng ký trả 201 không kèm token và gửi mail. `confirm-email` cần `{ userId, token, password }` — chống *chiếm tài khoản trước* (kẻ xấu đăng ký bằng email nạn nhân, nạn nhân bấm link xác nhận và vô tình kích hoạt mật khẩu của kẻ xấu). Nạn nhân dùng "Quên mật khẩu" (gửi được cho tài khoản chưa xác nhận); đặt lại thành công thì coi như đã xác nhận email.
5. **Đăng nhập Google** bằng Google ID token từ client (`Google.Apis.Auth`, bắt buộc audience = `Auth:Google:ClientIds`; danh sách rỗng thì tắt tính năng, vì thư viện bỏ qua kiểm audience khi rỗng). Chỉ tin email có `email_verified`. Liên kết vào tài khoản chưa xác nhận thì xoá mật khẩu cũ và đổi security stamp.
6. **Chống lộ thông tin / dò mật khẩu:** sai email và sai mật khẩu trả cùng 401 `auth.invalid_credentials` (email không tồn tại vẫn băm giả); `email_not_confirmed` chỉ báo khi mật khẩu đúng; forgot/resend luôn 202; mail đi qua **hàng đợi nền** (`Channel` + `BackgroundService`, SMTP timeout 10 s) nên thời gian phản hồi không phụ thuộc việc có gửi mail hay không. Lockout 5 lần sai / 15 phút; Admin khoá vô thời hạn (đặt lại mật khẩu không gỡ được). Rate limit fixed window theo IP cho `/api/auth`, giới hạn độ dài trường và body 64 KB.
7. **Phân quyền:** `FallbackPolicy` bắt đăng nhập cho mọi endpoint; endpoint công khai phải `AllowAnonymous()` rõ ràng. Policy `Student`/`Tutor`/`Admin` theo claim `role`. Id người dùng luôn lấy từ `sub`, không nhận từ client.

## Rủi ro chấp nhận
- **Dò email đã đăng ký** qua `register` → 409 `auth.email_taken` và qua 403 `auth.locked_out` sau 5 lần sai. Chấp nhận để giữ trải nghiệm đăng ký rõ ràng; giảm nhẹ bằng rate limit. Phương án chặt hơn (luôn 202 + gửi mail "bạn đã có tài khoản") để dành nếu cần.
- (Đã xử lý ở [ADR 0017](0017-refresh-token-cookie.md) cho khoá/đặt lại mật khẩu.) **Access token còn hiệu lực tối đa 15 phút** sau khi bị khoá/đặt lại mật khẩu/đổi vai trò (JWT không trạng thái). Khi có nghiệp vụ tiền (giai đoạn 3), các thao tác rút tiền/thanh toán phải kiểm trạng thái tài khoản từ DB, hoặc thêm claim security stamp kiểm trong `OnTokenValidated` có cache ngắn.
- Tài khoản Admin không khoá được qua API (chặn Admin khoá Admin khác) — cần mật khẩu admin mạnh khi triển khai.

## Hệ quả
- Web và mobile tự lưu refresh token (mobile: secure storage; web: bộ nhớ + lưu trữ có cân nhắc XSS) và cài single-flight refresh.
- Trang xác nhận email trên web/mobile phải hỏi mật khẩu.
- Việc còn lại cho giai đoạn 8: lưu khoá DataProtection bền (link xác nhận/đặt lại hỏng sau restart container), `UseForwardedHeaders` sau proxy để rate limit đúng IP, quy trình tạo admin đầu tiên ở production, HTTPS/HSTS, SMTP bắt buộc STARTTLS. Giai đoạn 2: job dọn `refresh_tokens` hết hạn và tài khoản chưa xác nhận quá hạn.
