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

## 3. Đưa các tính năng mới lên bản cloud (tôi KHÔNG làm vì bạn cấm redeploy)

Nhánh `hoan-thien-do-an` chưa được merge/push. Khi bạn đồng ý:
1. Xem lại và merge nhánh vào `main` (hoặc mở PR; CI sẽ chạy).
2. **Áp 4 migration mới lên Neon trước khi chạy bản API mới**: `AddGamification`, `AddAssignments`, `AddCoupons` (thêm cột vào `bookings`, `booking_sessions`), `AddBlogPosts`. Dùng bundle: `docker build -f infra/Dockerfile.api --target migrate -t tutorplatform-migrate .` rồi chạy với chuỗi **direct** của Neon (đọc từ `C:\DoAn\deploy-secrets.txt`, không dán vào chat). Dữ liệu cũ nhận `discount_amount = 0`. Tương tự cho DB dev (`docker run ... --connection "Host=postgres;...Password=<mật khẩu dev>"`, xem docs/DEPLOY-CHECKLIST.md mục 12.1) — cần bạn đồng ý vì chạm DB dev.
3. Redeploy Render (Manual Deploy) để có API mới; seed demo sẽ tự thêm XP/huy hiệu, 3 bài tập mẫu, mã `CHAOBAN10`, `GIAM50K`, `HETHAN` (idempotent, không đổi mật khẩu).
4. Build + deploy lại web lên Cloudflare Pages (`wrangler pages deploy dist`) với `VITE_API_BASE_URL` như cũ (thêm `VITE_GOOGLE_CLIENT_ID` nếu dùng Google).
5. Build lại APK: `API_BASE_URL=https://tutorplatform-api.onrender.com bash mobile/scripts/build-release-apk.sh C:/DoAn/TutorPlatform.apk`.

## 4. Quyết định cần bạn

- **Refresh token cookie (M1)**: đã làm sẵn nhưng TẮT. Bật cần cả `Auth__RefreshCookie__Enabled=true` + `Auth__RefreshCookie__SameSite` trên Render và `VITE_REFRESH_COOKIE=true` khi build web (xem DEPLOY-CHECKLIST mục 14, ADR 0017). Web (`pages.dev`) và API (`onrender.com`) khác site nên phải `SameSite=None`, Safari/Firefox chặn cookie bên thứ ba ⇒ chỉ nên bật sau khi có domain tuỳ chỉnh cùng site.
- **Mã giảm giá**: học viên luôn trả tối thiểu 10.000 đ; mỗi lịch một mã; nền tảng chịu phần giảm (ADR 0016). Nếu muốn khác, nói để sửa.
- **Điểm AI chấm bài** chỉ tham khảo; prompt chấm chưa đánh giá với Ollama thật.
- **Trình xem tài liệu mobile** chỉ xem được toàn văn ghi chú/.md/.txt; PDF/DOCX chỉ xem các đoạn đã trích dẫn vì backend chưa có endpoint liệt kê đoạn (đề xuất `GET /api/ai/documents/{id}/chunks?page=&pageSize=`).

## 5. Vẫn là việc của bạn từ trước

VNPay: khai IPN `https://tutorplatform-api.onrender.com/api/payments/vnpay/ipn` ở trang merchant sandbox rồi thử một giao dịch. Cloudflare Tunnel cho AI (DEPLOY-CHECKLIST mục 5). Brevo SMTP (mục 6). GitHub secrets (mục 7, 9). Biểu mẫu báo cáo của trường (mục 12.2). Mẫu giọng nói thật (12.3). Tắt Wi-Fi thật khi demo AI (12.4). Kiểm sau deploy: M2, SSE, `AllowedHosts` (mục 13).
