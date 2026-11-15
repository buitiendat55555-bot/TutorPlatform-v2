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

## 2. Keystore release Android

Đã tạo sẵn (ngoài repo, không commit): `C:\DoAn\keys\tutorplatform-release.jks` (alias `tutorplatform`, RSA 2048, hiệu lực 10000 ngày) và `C:\DoAn\keys\release-signing.env` (4 biến `TP_KEYSTORE_*`/`TP_KEY_*`, mật khẩu ngẫu nhiên).

- **Việc của bạn: sao lưu cả hai tệp ở nơi an toàn.** Mất keystore thì không cập nhật được app đã cài (cùng gói `vn.edu.tutorplatform`).
- SHA-1 của khoá release (dán vào OAuth client loại Android ở mục 1): `F0:96:A3:10:D1:E9:BC:CB:F8:48:E7:2C:C5:82:CC:1C:0F:F1:FE:C6`.
- Build APK ký bằng khoá này: `API_BASE_URL=https://tutorplatform-api.onrender.com bash mobile/scripts/build-release-apk.sh C:/DoAn/TutorPlatform.apk` (thêm `GOOGLE_SERVER_CLIENT_ID=...` nếu dùng Google). Script đọc khoá qua biến môi trường, không in mật khẩu.
- Muốn CI (`release-apk.yml`) ký: `base64 -w0 C:\DoAn\keys\tutorplatform-release.jks` dán vào GitHub secret `ANDROID_KEYSTORE_BASE64`, kèm `ANDROID_KEYSTORE_PASSWORD`, `ANDROID_KEY_ALIAS` (`tutorplatform`), `ANDROID_KEY_PASSWORD` (cùng giá trị với `TP_KEYSTORE_PASSWORD` trong `release-signing.env`), và variable `API_BASE_URL`. Tôi không đặt các secret này vì chưa được phép push/đụng GitHub.
