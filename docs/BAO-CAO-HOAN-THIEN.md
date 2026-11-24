# Báo cáo hoàn thiện bản cloud (2026-11-24)

Mục tiêu: bản cloud (Render API, Cloudflare Pages web, Neon DB, APK Android) chạy cho người dùng thật. Báo cáo ghi trung thực **đã kiểm trên cloud thật** hay **chỉ kiểm bằng test/giả lập**, và cái gì còn thiếu.

Địa chỉ: API `https://tutorplatform-api.onrender.com`, web `https://tutorplatform-1ex.pages.dev`. Commit triển khai: xem `git log` (nhánh `main`).

## 1. Bảng kết quả theo tính năng

| # | Hạng mục | Trạng thái | Cách kiểm | Ghi chú |
|---|---|---|---|---|
| 1 | Upload ảnh/tệp | **Chạy qua Cloudinary** | Cloud thật (2026-11-24, sau khi có khoá thật): tải ảnh đại diện → đọc lại đúng từng byte → xoá (200/200/204, đọc sau xoá 404). Đối chiếu bằng Admin API của Cloudinary: sau khi tải có 1 tệp `raw/authenticated` trong `avatars/`, sau khi xoá còn 0; bảng `stored_files` vẫn 0 dòng | `Storage__Provider=Cloudinary` + `CLOUDINARY_URL` trên Render, không đặt `Storage__Cloudinary__Folder`. **Chuyển tệp từ `stored_files`: không có gì để chuyển** (bảng rỗng: tệp thử đã xoá, chưa ai tải gì). Nếu cần chuyển sau này: tệp giữ nguyên khoá `category/guid.ext`, tải lên Cloudinary với `public_id` = khoá đó rồi mới đổi biến. Chat/tài liệu/bằng cấp/avatar đều đi qua `IFileStorage`; bài tập và blog không có chức năng upload (blog chỉ nhận URL ảnh bìa https). Chưa thử riêng chat/tài liệu/bằng cấp trên Cloudinary (cùng đường mã). Gói miễn phí giới hạn ~10 MB mỗi tệp raw. |
| 2 | Email Brevo | **Đã bật; chưa có bằng chứng thư tới hộp thư** | Cloud thật: `POST /api/admin/email/test` 200; đăng ký 201 (`emailConfirmed:false`), đăng nhập trước xác nhận 403 (đúng), `resend-confirmation` và `forgot-password` 202; sau khi đổi cổng, log Render không còn cảnh báo gửi lỗi | `Smtp__Host=smtp-relay.brevo.com`, `Smtp__From` = sender đã xác minh, `Auth__AutoConfirmEmail=false`. **Phát hiện: Render gói Free chặn cổng SMTP 25/465/587** (gửi qua 587 bị `TimeoutException` sau ~10 s) ⇒ dùng **cổng 2525** (`Smtp__Port=2525`, Brevo hỗ trợ, STARTTLS). Tôi không đọc được hộp thư nên **chưa xác nhận thư thật sự đến, link xác nhận và link đặt lại mật khẩu**: đã gửi 2–3 thư xác nhận + đặt lại mật khẩu tới chính địa chỉ gửi (tài khoản "Kiểm Tra Email" mật khẩu `Kiemtra12345` — nên xoá tài khoản này sau khi thử). Thư test của admin gửi tới `admin@tutorplatform-demo.dev` (địa chỉ giả, sẽ không tới). Không dùng khoá SMTP để gọi REST API Brevo (ngoài phạm vi được phép) nên không xem được nhật ký gửi của Brevo. |
| 3 | AI Gemini | **Chạy trên cloud** | Cloud thật: `/health` Healthy (hết Degraded); chat SSE, quiz, gợi ý gia sư, RAG có trích dẫn (3/3 câu đúng chủ đề `grounded:true`); UI web hỏi đáp trả lời xong sau 10-15 s | `AI__Provider=Gemini`, chat `gemini-flash-lite-latest` + chuỗi dự phòng 3 model (2 vòng), embedding `gemini-embedding-001` **768 chiều** ⇒ không đổi `vector(768)`, không cần migration vector. Neon lúc đó chưa có vector nào (6 tài liệu Pending, 0 chunk, 0 embedding hồ sơ) nên **không có dữ liệu cũ cần embed lại**; worker đã tự xử lý các tài liệu thành Ready. Vẫn tạo bản sao lưu `pg_dump` trước khi áp migration (`C:\DoAn\keys\neon-backup-20261124.dump`, ngoài repo). Ollama giữ nguyên làm mặc định khi chạy local. **Hạn chế:** Gemini (gói miễn phí) hay trả 503/429; độ trễ quiz 8-70 s thay đổi theo tải. Chưa hiệu chỉnh `AI:Rag:MaxDistance` cho Gemini. Giọng nói (Whisper) không có trên cloud (`speech:false`). |
| 4 | Push FCM | **Server bật, app đã code; chưa thử nhận push thật** | Backend: khởi động với `Push__Provider=Fcm` + JSON tài khoản dịch vụ; đăng ký/gỡ token qua API (204/204). Mobile: test đơn vị đăng ký/làm mới/gỡ token, mở đúng màn | Hai tệp Firebase không commit (`google-services.json` đặt ở `mobile/android/app/`, đã gitignore; JSON admin chỉ ở env Render). Việc còn lại: cài APK lên máy thật, đăng nhập, tạo sự kiện (đặt lịch) và xem push tới. |
| 5 | TURN | **Cấu hình xong, chưa thử relay thật** | Unit test chế độ credential tĩnh; API khởi động với TURN env | Dịch vụ Metered cấp username/credential cố định ⇒ thêm chế độ tĩnh (`Classroom__Turn__Username/Credential`, loại trừ với `SharedSecret`) và 4 URL (udp/tcp 80, 443, turns 443). Web và app lấy `iceServers` từ API nên tự có hiệu lực. Chưa vào được phòng học thật để thấy candidate `relay` (không có buổi học trong khung giờ vào phòng). |
| 6 | VNPay sandbox | **Đã chạy 1 giao dịch thẻ NCB thật trên cloud đến khi đơn Đã thanh toán** | Cloud thật: bộ TmnCode/HashSecret mới → tạo đơn (600.000 ₫) → cổng VNPay → NCB `9704198526191432198`, OTP `123456` → redirect về web `/payments/result?status=success` "Thanh toán thành công" → đơn `Pending` (đã trả, chờ gia sư xác nhận). DB: payment `Succeeded` (mã `00`, có mã cổng), 1 journal `Deposit`. Log Render: `HandlePaymentIpnCommandHandler … RspCode 00` ngay sau `GET /api/payments/vnpay/return` | **Return URL tự chốt giao dịch đã được chứng minh trên cổng thật** (VNPay chưa gọi IPN: chưa khai IPN URL ở trang merchant). Lỗi 71 trước đó đã hết với bộ khoá mới. **Lỗi thật phát hiện và sửa:** bấm "Thanh toán" lại khi lượt trước đã vào tới trang OTP làm VNPay trả mã 01 (trùng `vnp_TxnRef`) vì ứng dụng dùng lại giao dịch Pending ⇒ nay chỉ dùng lại trong 20 giây (chống bấm đúp), sau đó tạo TxnRef mới; giao dịch cũ vẫn Pending để IPN đến trễ còn chốt (tiền vào ví nếu lịch đã trả). Test tích hợp đã cập nhật. Còn lại: khai IPN `https://tutorplatform-api.onrender.com/api/payments/vnpay/ipn` ở merchant để có đường chốt thứ hai; chưa thử các kịch bản huỷ/thất bại trên cổng thật. |
| 7 | /privacy, /terms | **Xong, đã triển khai** | Test web (3 + footer + form đăng ký); mở trên cloud | Tiếng Việt, nêu rõ Gemini gửi dữ liệu tới Google, VNPay, FCM. Link ở footer trang công khai và dưới form đăng ký. Mobile chưa có link tới hai trang (cần khi đưa lên cửa hàng ứng dụng). |
| 8 | Tên "Gia Sư Việt" | **Xong** | Test web/mobile/email | Web (tiêu đề, header, footer, blog), app (`android:label`, `Info.plist`, chuỗi), email (4 mẫu + chủ đề + `FromName`). Không đổi package, namespace, domain, tên service, `SetApplicationName`. Đã sửa các câu khẳng định "chạy trên máy · không gửi dữ liệu ra ngoài" (sai với Gemini); `GET /api/ai/status` trả `local:false` khi dùng Gemini. |
| 9 | Rà luồng học viên/gia sư/admin | **Một phần** | Duyệt tự động 50+ route × (390 px, 1440 px) × 4 vai trò trên web cloud: không trang trắng, không tràn ngang, không lỗi console, không request lỗi (trừ avatar dưới). Đã làm tay: đăng ký, tìm gia sư, đặt lịch + mã `CHAOBAN10` (giảm 50.000 đ), tới VNPay, hỏi đáp AI | Sửa: màn "kiểm tra email" sai khi tài khoản đã tự xác nhận (web + app); avatar demo trỏ tới tệp đã mất trên đĩa Render cũ (xoá `avatar_key` mồ côi trong Neon, 1 dòng). **Chưa rà tay trên app**: không có emulator/thiết bị trong phiên này; app chỉ kiểm bằng widget test (782). Chưa chạy lại E2E Playwright (máy chặn `dotnet run`). |
| 10 | Hạ tầng | **Xong** | `.wrangler/` đã vào `.gitignore`; test; push `main`; Neon 26 migration; Render deploy `live`; web Pages; APK ký bằng keystore release | Xem mục 3 và 4. |

## 2. Kết quả test

Xem mục "Test cuối" ở cuối tài liệu (cập nhật sau lần chạy cuối).

## 3. Thay đổi kỹ thuật chính

- `AI__Provider=Gemini` (`GeminiAi.cs`): `Microsoft.Extensions.AI.OpenAI` trỏ tới endpoint tương thích OpenAI, mức suy luận thấp, chuỗi model dự phòng 2 vòng, health probe `GET models`. Cờ tường minh, mặc định vẫn Ollama.
- `Storage__Provider=Database` + migration `AddStoredFiles` (additive).
- `Classroom__Turn__Username/Credential` (credential tĩnh).
- `Auth__AutoConfirmEmail` (mặc định tắt).
- Return URL VNPay tự chốt giao dịch (ADR 0021).
- Mobile: `firebase_core`, `firebase_messaging`; plugin `google-services` chỉ áp dụng khi có tệp cấu hình.
- Web: trang pháp lý, màn "Tài khoản đã sẵn sàng".
- ADR: `docs/adr/0021-gemini-cloud-va-kho-file-postgres.md`.

## 4. Biến môi trường đã đặt trên Render (chỉ tên, không có giá trị)

`AI__Provider`, `AI__ChatModel`, `AI__EmbeddingModel`, `AI__EmbeddingDimensions`, `AI__Gemini__ApiKey`, `AI__WarmupOnStartup`, `Storage__Provider` (nay `Cloudinary`), `CLOUDINARY_URL`, `Smtp__Host/Port(2525)/User/Password/From/FromName`, `Auth__AutoConfirmEmail` (nay `false`), `VnPay__TmnCode`, `VnPay__HashSecret`, `Classroom__Turn__Urls__0..3`, `Classroom__Turn__Username`, `Classroom__Turn__Credential`, `Push__Provider`, `Fcm__ServiceAccountJson`.

## 5. Còn thiếu / việc của bạn

1. **Kiểm hộp thư** của địa chỉ gửi Brevo: có thư "Xác nhận email" và "Đặt lại mật khẩu" (Gia Sư Việt) không, link có mở đúng trang web không. Nếu không thấy: xem Brevo → Logs (thư có thể bị chặn do sender/domain chưa xác thực SPF/DKIM). Xoá tài khoản thử "Kiểm Tra Email".
2. **VNPay:** khai IPN `https://tutorplatform-api.onrender.com/api/payments/vnpay/ipn` ở trang merchant sandbox.
3. **Google:** thêm origin `https://tutorplatform-1ex.pages.dev` vào OAuth client Web; tạo OAuth client Android (SHA-1 khoá release `F0:96:A3:10:D1:E9:BC:CB:F8:48:E7:2C:C5:82:CC:1C:0F:F1:FE:C6`); thêm email thử vào Test users.
4. **Thiết bị thật:** cài APK, thử push FCM, phòng học video (TURN), đăng nhập Google.
5. **Chứng chỉ gia sư** (bảng `tutor_certificates`, 1 dòng) trỏ tới tệp đã mất trên đĩa Render cũ: gia sư cần tải lại.
6. **Xoay khoá bị lộ trong phiên làm việc** (mục 6). VNPay HashSecret đã được thay bằng bộ mới.
7. Cloud: `admin@tutorplatform-demo.dev` là địa chỉ giả nên admin không nhận được mail; đổi email admin sang địa chỉ thật nếu cần nhận thông báo.
8. GitHub secrets cho `deploy.yml`/`release-apk.yml`, Sentry, Cloudflare Tunnel (không cần khi dùng Gemini) vẫn chưa làm.

## 6. Sự cố an toàn trong phiên làm việc (cần xoay khoá)

- Lệnh đọc tên biến của `deploy-secrets.txt` in ra **phần chữ tự do của tệp**: VNPay HashSecret, Google client secret, token Cloudflare (đã nằm trong `docs/VIEC-CUA-TOI.md` mục 7 từ trước; lần này lặp lại do cùng tệp).
- Một lệnh `psql` lỗi in ra **chuỗi kết nối Neon (mật khẩu role `neondb_owner`)**.
- Không khoá nào được commit hay ghi vào env ngoài ý muốn (đã quét commit). Nên xoay: mật khẩu Neon (rồi cập nhật `ConnectionStrings__Default` ở Render và `NEON_*`), VNPay HashSecret, Google client secret, token Cloudflare.

## 7. Giới hạn đã biết của Gemini trên cloud

- Gói miễn phí: model thường trả 503 "high demand" hoặc 429; đã bù bằng chuỗi dự phòng nhưng độ trễ vẫn dao động (chat 9-15 s, quiz 8-70 s).
- Dữ liệu câu hỏi/tài liệu đi tới Google; chính sách riêng tư đã nói rõ.
- Giới hạn tốc độ và hạn mức ngày theo người dùng của ứng dụng vẫn áp dụng.

## 8. Test cuối (2026-11-24)

| Phần | Kết quả |
|---|---|
| Backend (Docker, trừ Category=AI) | unit 1787 + integration 1070 + AiEval 26 = **2883 đạt, 0 lỗi** |
| Web | `tsc -b`, `eslint`, `prettier --check` sạch; vitest **635/635** |
| Mobile | `flutter analyze` sạch; `flutter test` **782 đạt** (20 bỏ qua là golden gắn tag `screenshots`) |
| E2E Playwright | **chưa chạy lại** trong đợt này (máy chặn `dotnet run`) |
| APK | `C:\DoAn\TutorPlatform.apk` (95,8 MB), ký bằng khoá release, SHA-1 `F0:96:A3:10:…:FE:C6` khớp; build với `API_BASE_URL=https://tutorplatform-api.onrender.com` và `GOOGLE_SERVER_CLIENT_ID`; có `google-services.json` (không commit) |
| Cloud sau deploy cuối | `/health` Healthy; web `/privacy` 200 |
| Cập nhật sau khi có khoá thật | Test thanh toán/đặt lịch sau khi sửa TxnRef: unit 284 + integration 207 đạt (lọc theo Payment/Booking); tổng backend không đổi ngoài test đã cập nhật |
