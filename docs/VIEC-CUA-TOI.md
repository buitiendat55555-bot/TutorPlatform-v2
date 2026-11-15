# Việc cần bạn làm (do cần tài khoản hoặc thao tác của bạn)

Mã đã chuẩn bị sẵn và đọc cấu hình qua biến môi trường; thiếu cấu hình thì tính năng tự ẩn hoặc tự bỏ qua, không làm hỏng phần còn lại. Không dán khoá vào repo hay chat.

## 1. Đăng nhập Google (web + mobile)

Mã: nút "Đăng nhập bằng Google" ở web (`web/src/features/auth/components/GoogleSignInButton.tsx`) và mobile (`mobile/lib/features/auth/presentation/widgets/google_sign_in_button.dart`), cùng gọi `POST /api/auth/google` có sẵn.

Việc của bạn (Google Cloud Console, project `tutorplatform-app`, APIs & Services, Credentials):

| Việc | Chi tiết |
|---|---|
| OAuth client loại **Web** | Đã có (Client ID đã đặt ở Render `Auth__Google__ClientIds__0`). Thêm `https://tutorplatform-1ex.pages.dev` vào **Authorized JavaScript origins** (và `http://localhost:5173` nếu thử ở máy). |
| Web | Đặt biến build của Cloudflare Pages `VITE_GOOGLE_CLIENT_ID` = chính Client ID loại Web (id công khai, không phải bí mật), rồi build + deploy lại web. Thiếu biến thì nút ẩn và CSP không mở origin Google. |
| Mobile (Android) | Tạo thêm OAuth client loại **Android**: package `vn.edu.tutorplatform`, SHA-1 của khoá ký (debug: `keytool -list -v -keystore %USERPROFILE%\.android\debug.keystore -alias androiddebugkey -storepass android`; release: SHA-1 của keystore ở mục keystore). Mỗi khoá ký cần một SHA-1 đã khai. |
| Mobile build | Thêm `--dart-define=GOOGLE_SERVER_CLIENT_ID=<Client ID loại Web>` khi `flutter build apk` (đây là id của client **Web**, không phải của client Android). Thiếu thì nút ẩn. |
| Màn hình đồng ý OAuth | Để chế độ Testing thì chỉ tài khoản trong danh sách Test users đăng nhập được; thêm email thử của bạn. |
