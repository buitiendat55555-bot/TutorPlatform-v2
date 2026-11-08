# ADR 0011 — Lưu token trên mobile: refresh token trong secure storage, access token trong bộ nhớ

- Trạng thái: Chấp nhận
- Ngày: 2026-11-09
- Giai đoạn: 6 (Mobile Flutter) — quyết định M1, M2 trong `docs/plans/phase-6.md`

## Bối cảnh
ADR 0002 chọn refresh token mờ gửi trong body (không cookie) và xoay vòng, có ân hạn 30 s khi dùng lại token cũ. ADR 0010 áp dụng cho web (`localStorage['tp.rt']`). Mobile cần giữ phiên qua lần mở app, an toàn hơn web vì có kho khoá của hệ điều hành.

## Quyết định
1. **Refresh token** lưu bằng `flutter_secure_storage` (khoá `tp.rt`; Android Keystore, iOS Keychain `first_unlock_this_device`). Mọi đọc/ghi bọc try/catch: keystore hỏng ⇒ coi như chưa đăng nhập. `android:allowBackup="false"`.
2. **Access token chỉ trong bộ nhớ** (`TokenRefresher`). Không lưu hồ sơ người dùng; sau refresh dùng `user` trong `AuthResponse`, làm mới nền bằng `GET /api/users/me`.
3. **Vai trò đang dùng** ở `tp.role` (tiện lợi giao diện, không nhạy cảm), cùng kho secure storage để khỏi thêm gói.
4. **Refresh single-flight** trong `TokenRefresher` (một Future dùng chung), gọi bằng `Dio` riêng không interceptor. `AuthInterceptor` gắn Bearer, refresh chủ động khi còn < 60 s, gặp 401 thì refresh rồi gửi lại đúng một lần (cờ `retried`); request đã bị request khác làm mới token thì dùng luôn token mới. Endpoint công khai (`skipAuth`) không gắn Bearer và không refresh.
5. Chỉ **400/401/403** từ `/refresh` nghĩa là phiên hết hiệu lực ⇒ xoá `tp.rt`, đưa về đăng nhập kèm "Phiên đã hết hạn". Lỗi mạng/5xx/429 **giữ** `tp.rt`; lúc khởi động hiện màn "Chưa kết nối được máy chủ" có nút thử lại.
6. Đăng xuất: xoá cục bộ trước (giao diện đổi ngay) rồi `POST /api/auth/logout` (nuốt lỗi mạng).
7. `next` sau đăng nhập chỉ nhận đường dẫn nội bộ (`/...`, không `//`, `/\`, ký tự điều khiển) — như web W8.
8. Không log token: `LogInterceptor` (chỉ debug) tắt header/body.

## Hệ quả
- Không có cookie jar và không cần đổi backend. Khác web: không đồng bộ giữa tab (mobile một tiến trình).
- Cleartext HTTP chỉ ở manifest debug (`10.0.2.2`); bản release chỉ https.
