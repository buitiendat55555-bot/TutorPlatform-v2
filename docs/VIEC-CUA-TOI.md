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

## 6. Dịch vụ ngoài đã chuẩn bị sẵn code

Quy ước chung (ADR 0019): mọi dịch vụ dưới đây **mặc định TẮT**, bật bằng biến môi trường; không đặt thì API chạy bản cục bộ như trước. Đã bật mà cấu hình sai thì API **từ chối khởi động** với lỗi nói rõ biến nào thiếu (không in giá trị bí mật). Chưa có dịch vụ nào được gọi thật khi viết mã: toàn bộ test dùng HTTP giả. Vì vậy mỗi dịch vụ cần bạn chạy phép tự kiểm ở cột cuối ngay lần đầu bật.

### 6.1 Bảng biến môi trường

Đặt ở Render (Environment) cho bản cloud, hoặc `dotnet user-secrets` / `.env` cho máy dev. Không commit giá trị.

| Dịch vụ | Biến | Giá trị | Bắt buộc | Ghi chú |
|---|---|---|---|---|
| Brevo (email) | `Smtp__Host` | `smtp-relay.brevo.com` | có | máy chủ khác `localhost`/`mailpit` được coi là từ xa |
| | `Smtp__Port` | `587` | có | STARTTLS **bắt buộc** với máy chủ từ xa (không hạ cấp); cổng 465 thì thêm `Smtp__UseSsl=true`; cổng 25 bị từ chối |
| | `Smtp__User` | email đăng nhập SMTP của Brevo | có | |
| | `Smtp__Password` | SMTP key | có | bí mật |
| | `Smtp__From` | địa chỉ gửi **đã xác minh** trên Brevo | có | không được là `no-reply@tutorplatform.local` |
| | `Smtp__FromName` | tên hiển thị | không | mặc định `TutorPlatform` |
| | `Email__Dispatch__MaxAttempts`, `Email__Dispatch__RetryDelayMilliseconds` | `3`, `2000` | không | thử lại lỗi tạm thời (mạng, SMTP 4xx); sai mật khẩu/5xx không thử lại |
| Cloudinary (lưu file) | `Storage__Provider` | `Cloudinary` | có | mặc định `Local` |
| | `CLOUDINARY_URL` | `cloudinary://<api_key>:<api_secret>@<cloud_name>` | có | hoặc `Storage__Cloudinary__Url`; bí mật |
| | `Storage__Cloudinary__Folder` | vd. `prod` | không | tiền tố thư mục để tách môi trường |
| Firebase Cloud Messaging | `Push__Provider` | `Fcm` | có | mặc định `None` (không gửi) |
| | `Fcm__ServiceAccountJson` | nội dung nguyên tệp JSON tài khoản dịch vụ | một trong hai | bí mật; dán nguyên JSON vào ô giá trị của Render |
| | `Fcm__ServiceAccountPath` | vd. `/etc/secrets/fcm.json` | một trong hai | dùng Secret File của Render thay vì biến dài |
| | `Fcm__ProjectId` | id dự án Firebase | không | bỏ trống thì lấy `project_id` trong JSON |
| TURN (WebRTC) | `Classroom__Turn__Urls__0`, `__1`... | `turn:turn.example.com:3478?transport=udp`, `turns:turn.example.com:5349` | có | chỉ `turn:`/`turns:` |
| | `Classroom__Turn__SharedSecret` | chuỗi ngẫu nhiên ≥ 16 ký tự | có | bí mật, **trùng** `static-auth-secret` của máy chủ TURN |
| | `Classroom__Turn__TtlSeconds` | `3600` | không | 60–3600; credential hết hạn sau số giây này |

GitHub: không biến nào ở trên cần đặt vào GitHub Actions (CI không gọi dịch vụ ngoài). Cloudflare Pages: không có (đây đều là biến của API). Mobile cần thêm tệp Firebase (xem 6.4).

### 6.2 Cách lấy khoá

**Brevo SMTP key.** Brevo, Settings, SMTP & API, tab SMTP: "Generate a new SMTP key". `Smtp__User` là địa chỉ đăng nhập SMTP hiện trên trang đó (thường là email tài khoản), `Smtp__Password` là key vừa tạo. Vào Senders, Domains & Dedicated IPs, thêm và xác minh email/domain gửi, đặt đúng địa chỉ đó vào `Smtp__From` (gói miễn phí gửi tối đa khoảng 300 mail/ngày).

**Cloudinary.** Đăng ký gói miễn phí, vào Console, Settings (hoặc Dashboard), API Keys; dòng "API environment variable" có sẵn `CLOUDINARY_URL=cloudinary://...` — sao chép nguyên giá trị đó. Mã tải mọi tệp dạng `raw` + `type=authenticated` (không có URL công khai); API tự ký URL để đọc và phát lại qua endpoint có phân quyền như bản cục bộ. Tệp đã có ở `uploads/` hoặc ổ đĩa Render **không** được tự chuyển sang Cloudinary (chỉ tệp tải lên sau khi bật).

**Firebase (FCM).** console.firebase.google.com, tạo project, Project settings, tab Service accounts, "Generate new private key" tải về JSON. Đó là giá trị của `Fcm__ServiceAccountJson` (hoặc đặt làm Secret File). Cho mobile: thêm app Android gói `vn.edu.tutorplatform`, tải `google-services.json`. Cả hai tệp không commit.

**TURN.** Mã dùng TURN REST API (coturn `use-auth-secret`): API tự sinh `username = <hết hạn unix>:<userId>` và `credential = base64(HMAC-SHA1(secret, username))`, chỉ phát cho học viên/gia sư của buổi học. Cần máy chủ coturn của bạn (VPS miễn phí hoặc máy nhà có IP công khai), cấu hình tối thiểu:

```
listening-port=3478
tls-listening-port=5349
use-auth-secret
static-auth-secret=<đúng giá trị Classroom__Turn__SharedSecret>
realm=turn.example.com
no-cli
```

Sinh secret: `openssl rand -base64 32`. Lưu ý trung thực: các dịch vụ TURN miễn phí dạng thuê (Metered, Cloudflare Calls...) tự cấp credential qua API riêng của họ nên **không khớp** cơ chế secret dùng chung này; muốn dùng chúng phải viết thêm bộ phát credential. Nếu không dựng được coturn thì cứ để TẮT: phòng học vẫn có STUN và link dự phòng Jitsi (`fallbackMeetingUrl`).

### 6.3 Cách tự kiểm sau khi bật

| Dịch vụ | Kiểm |
|---|---|
| Brevo | đăng nhập admin, gọi `POST /api/admin/email/test` (Scalar `/scalar`, giới hạn 3 lần/10 phút): mail thử chỉ gửi tới chính email của admin. API trả 200 khi mail đã **xếp hàng**; kết quả gửi thật xem hộp thư hoặc log Render (`Không gửi được email "..."` kèm loại lỗi, không có mật khẩu). Sai mật khẩu hiện là `AuthenticationException`. |
| Cloudinary | khởi động không lỗi; đăng ảnh đại diện rồi mở lại ảnh (đi qua API); xem Console, Media Library, thư mục `avatars/` có tệp. Xoá ảnh thì tệp biến mất. Gói miễn phí có giới hạn dung lượng tệp raw (khoảng 10 MB) — kiểm xem giới hạn tải đính kèm chat/tài liệu AI của bạn có vượt không. |
| FCM | đăng nhập app (sau khi làm 6.4), kiểm bảng `device_tokens` có hàng; tạo một sự kiện sinh thông báo (đặt lịch) và xem máy nhận push. Log Render chỉ ghi "FCM từ chối push ... HTTP <mã>" khi lỗi (401/403: sai tài khoản dịch vụ hoặc chưa bật Firebase Cloud Messaging API cho project). |
| TURN | khi vào phòng học, `GET /api/classroom/sessions/{id}` trả thêm một `iceServers` có `username`, `credential`; thử bằng https://webrtc.github.io/samples/src/content/peerconnection/trickle-ice/ (nhập URL TURN + username/credential) cho tới khi thấy candidate loại `relay`. |

Mã chữ ký Cloudinary (tải lên, xoá, URL tải về) viết theo tài liệu nhưng **chưa chạy với Cloudinary thật**; nếu tải ảnh về trả 401/404 dù đã tải lên được thì báo lại để chỉnh công thức chữ ký URL.

### 6.4 Việc phía client (chưa làm)

- **Mobile (FCM)**: thêm `firebase_core` + `firebase_messaging`, đặt `google-services.json` vào `mobile/android/app/` (không commit; CI lấy từ GitHub Secrets), xin quyền thông báo (Android 13+), sau đăng nhập gọi `PUT /api/devices/push-token` `{ "token": "...", "platform": "android" }`, khi token đổi gọi lại, khi đăng xuất gọi `DELETE /api/devices/push-token` `{ "token": "..." }`. Dữ liệu push có `notificationId`, `type`, và các id điều hướng (`bookingId`, `conversationId`...) để mở đúng màn.
- **Web**: đã dùng `iceServers` do API trả (`ClassroomPage.tsx`), nên TURN tự có hiệu lực; không cần sửa. Web chưa đăng ký push (không nằm trong phạm vi).
- **Mobile WebRTC**: app chưa có phòng học video nên TURN chưa có client mobile.

## 7. Cảnh báo: lộ khoá trong phiên làm việc (nên xoay khoá)

Trong phiên làm việc, một lệnh đọc tên biến của `C:\DoAn\deploy-secrets.txt` đã vô tình in ra terminal phần nội dung tự do của tệp (chứa **VNPay HashSecret, Google client secret và Cloudflare API token**). Chúng nằm trong nhật ký phiên của máy bạn, **không** vào repo hay commit nào. Để chắc chắn, nên xoay (đổi) các khoá này khi tiện:
- VNPay sandbox: tạo lại Secret Key ở trang quản trị merchant, cập nhật `VnPay__HashSecret` trên Render.
- Google: Credentials → OAuth client → Reset secret (backend chỉ dùng Client ID, nên không ảnh hưởng đăng nhập).
- Cloudflare: My Profile → API Tokens → Roll, rồi cập nhật tệp bí mật.
Neon, Render API key và JWT/mật khẩu demo không nằm trong phần bị in.
