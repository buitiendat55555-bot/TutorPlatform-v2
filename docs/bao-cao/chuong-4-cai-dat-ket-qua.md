# Chương 4. Cài đặt và kết quả

Mọi con số trong chương được trích từ `docs/PROGRESS.md`, `docs/BAO-CAO-DEM.md`, `docs/adr/0014-model-va-phan-cung.md` và `perf/results/*.json` (tóm tắt ở `perf/README.md`), kèm thời điểm và cấu hình máy đo. Không có số nào được ước lượng hay làm tròn thêm. Chỗ nào chưa đo, báo cáo ghi "chưa đo".

## 4.1. Môi trường phát triển và cấu hình máy đo

| Mục | Giá trị |
|---|---|
| Máy phát triển và máy đo | Windows 11 Home, Intel Core i5-12500H (16 luồng), 15,7 GB RAM vật lý, NVIDIA RTX 3050 Laptop 4 GB VRAM |
| Docker | Docker Desktop (WSL2), Engine 29.9.2; được cấp 7,6 GB RAM, 16 CPU |
| Backend | .NET SDK 10.0.1xx (`global.json`), ASP.NET Core 10 |
| CSDL | PostgreSQL 17 + pgvector 0.8.7 (`pgvector/pgvector:0.8.7-pg17`) |
| Web | React 19, TypeScript, Vite |
| Mobile | Flutter 3.47 (stable), Android SDK, NDK 30.0.16248370 |
| AI | Ollama 0.40.13 (cài trực tiếp), `qwen2.5:7b-instruct`, `qwen2.5:3b-instruct`, `nomic-embed-text`; `num_ctx` 4096, `keep_alive` 30 phút |

Ghi chú đặc thù của máy: Smart App Control của Windows chặn DLL biên dịch mới, nên test backend và các lệnh `dotnet ef` chạy trong container SDK (`backend/scripts/test-in-docker.sh`), không chạy trực tiếp trên máy. Lúc đo, máy đồng thời chạy IDE, Ollama và PostgreSQL phát triển nên các số đo là số của "máy cá nhân dùng chung", không phải máy chủ riêng.

## 4.2. Cấu trúc mã nguồn

```
backend/   ASP.NET Core 10, Clean Architecture
  src/TutorPlatform.Domain | Application | Infrastructure | Api
  tests/   TutorPlatform.UnitTests | IntegrationTests | AiEvalTests
web/       React 19 + TypeScript + Vite; e2e/ (Playwright)
mobile/    Flutter (Riverpod, go_router, dio)
ai/        Modelfile, prompt, kiểm duyệt, dữ liệu eval (ai/eval), script (bench TTFT, offline smoke)
infra/     docker-compose (postgres+pgvector, ollama, mailpit), compose offline/perf, Dockerfile
perf/      kịch bản k6, SQL phóng to dữ liệu, kết quả JSON
docs/      yêu cầu, roadmap, 18 ADR, sơ đồ, tiến độ, báo cáo
```

Có 24 EF Core migration (từ `InitialSchema` đến `AddQuizBattle`; năm migration cuối `AddGamification`, `AddAssignments`, `AddCoupons`, `AddBlogPosts`, `AddQuizBattle` **chưa áp lên Neon và CSDL dev**). Hạ tầng dựng được bằng `docker compose -f infra/docker-compose.yml up -d`; các bước chi tiết ở Phụ lục.

### 4.2.1. Môi trường triển khai thực tế (miễn phí)

Theo `docs/PROGRESS.md` (mục "Triển khai cloud thật", 2026-11-15..16) và `docs/ROADMAP.md` (cập nhật 2026-11-22): cơ sở dữ liệu **Neon** (bật `vector` 0.8.7 và `btree_gist`, áp toàn bộ migration bằng bundle); API **Render** (service `tutorplatform-api`, chuỗi kết nối pooled, `Seed__Demo=true`); web **Cloudflare Pages** (project `tutorplatform`, tải lên bằng wrangler, CSP sinh lúc build). Đã kiểm: `/health` (trạng thái Degraded vì AI ngoại tuyến), `/api/config` 200, đăng nhập admin và 6 tài khoản demo 200, 12 gia sư, đăng nhập trên web thật không lỗi console. Sự cố đã xử lý: địa chỉ Pages khác dự đoán (sửa `App__WebBaseUrl` và CORS), mật khẩu admin seed lệch (tạo lại).

**Chưa làm** (nêu thẳng): VNPay sandbox thật (chưa khai IPN, chưa chạy giao dịch); Cloudflare Tunnel nên AI trên cloud ngoại tuyến; Brevo (email); GitHub secrets cho `deploy.yml`; phát hành APK qua GitHub Releases; Cloudinary, FCM, Sentry; chưa xác minh `ForwardLimit` (mục M2) và SSE qua proxy thật. Bản cloud hiện **chưa có các chức năng mới** vì 5 migration chưa áp. Vì vậy ROADMAP vẫn ghi giai đoạn 8 là "đang làm". Buổi bảo vệ chạy trên máy bằng `docs/CHAY-DEMO-LOCAL.md`.

> [Hình 4.1: Trang web chạy trên Cloudflare Pages và `/health` của API trên Render] — tệp: CHƯA CÓ (cần chụp, xem danh-sach-hinh-can-chen.md mục 3)

## 4.3. Kết quả cài đặt: ảnh màn hình

Ảnh nằm trong `docs/screenshots/`. Ảnh web được chụp bằng Playwright ở độ rộng 1440 và 390, giao diện sáng và tối; chỉ trích một phần dưới đây.

### 4.3.1. API

![Tài liệu API (Scalar)](../screenshots/phase-1/scalar-api.png)

### 4.3.2. Web: trang công khai và học viên

| | |
|---|---|
| ![Trang chủ](../screenshots/phase-5/trang-chu-1440-sang.png) | ![Tìm gia sư](../screenshots/phase-5/tim-gia-su-1440-sang.png) |
| Trang chủ | Tìm gia sư với bộ lọc đồng bộ URL |
| ![Hồ sơ gia sư](../screenshots/phase-5/ho-so-gia-su-1440-sang.png) | ![Đặt lịch bước 2](../screenshots/phase-5/dat-lich-buoc-2-1440-sang.png) |
| Hồ sơ gia sư | Đặt lịch qua lưới tuần (bước 2) |
| ![Kết quả thanh toán](../screenshots/phase-5/ket-qua-thanh-toan-1440-sang.png) | ![Lịch học](../screenshots/phase-5/lich-hoc-1440-sang.png) |
| Kết quả thanh toán | Lịch học |
| ![Ví](../screenshots/phase-5/vi-1440-sang.png) | ![Tin nhắn](../screenshots/phase-5/tin-nhan-1440-sang.png) |
| Ví (số dư dùng được, escrow, chờ rút) | Chat 1-1 |
| ![Phòng học](../screenshots/phase-5/phong-hoc-1440-sang.png) | ![Thông báo](../screenshots/phase-5/thong-bao-1440-sang.png) |
| Phòng học (video và bảng trắng) | Thông báo realtime |

### 4.3.3. Web: gia sư và quản trị

| | |
|---|---|
| ![Lịch dạy](../screenshots/phase-5/lich-day-1440-sang.png) | ![Duyệt gia sư](../screenshots/phase-5/admin-duyet-gia-su-1440-sang.png) |
| Lịch dạy của gia sư | Quản trị duyệt hồ sơ gia sư |
| ![Tài chính](../screenshots/phase-5/admin-tai-chinh-1440-sang.png) | |
| Quản trị: tài chính và đối soát | |

### 4.3.4. Web: trợ giảng AI

| | |
|---|---|
| ![Trợ giảng](../screenshots/phase-7/web-tro-giang-1440-sang.png) | ![Tài liệu](../screenshots/phase-7/web-tai-lieu-1440-sang.png) |
| Hỏi đáp streaming | Tài liệu của buổi học |
| ![Quiz](../screenshots/phase-7/web-quiz-1440-sang.png) | ![Flashcard](../screenshots/phase-7/web-flashcard-truoc-1440-sang.png) |
| Quiz | Flashcard |
| ![Gợi ý gia sư](../screenshots/phase-7/web-goi-y-gia-su-1440-sang.png) | ![Ghi âm](../screenshots/phase-7/web-ghi-am-1440-sang.png) |
| Gợi ý gia sư bằng ngôn ngữ tự nhiên | Hỏi bằng giọng nói |
| ![Trợ giảng trong phòng học](../screenshots/phase-8/phong-hoc-tro-giang-1440-sang.png) | |
| Ngăn trợ giảng trong phòng học | |

### 4.3.5. Mobile: Android emulator (giai đoạn 6)

Ảnh chụp thật trên emulator Pixel_8 (API 37) với backend thật, trong `docs/screenshots/phase-6/emulator-*.png` (33 ảnh).

| | | |
|---|---|---|
| ![Tìm gia sư](../screenshots/phase-6/emulator-tim-gia-su.png) | ![Đặt lịch](../screenshots/phase-6/emulator-dat-lich-2.png) | ![VNPay WebView](../screenshots/phase-6/emulator-vnpay-webview.png) |
| Tìm gia sư | Đặt lịch | Thanh toán qua WebView |
| ![Lịch học](../screenshots/phase-6/emulator-lich-hoc.png) | ![Chat realtime](../screenshots/phase-6/emulator-chat-nhan-realtime.png) | ![Sảnh phòng học](../screenshots/phase-6/emulator-phong-hoc-sanh.png) |
| Lịch học | Chat nhận tin realtime | Sảnh phòng học |

### 4.3.6. Mobile: trợ giảng AI (giai đoạn 7), **không phải ảnh emulator**


| | |
|---|---|
| ![Trợ giảng](../screenshots/phase-7/mobile-tro-giang-thread-sang.png) | ![Trích dẫn](../screenshots/phase-7/mobile-tro-giang-trich-dan-sang.png) |
| Hội thoại trợ giảng | Trích dẫn nguồn |

Các ảnh mobile trong `docs/screenshots/phase-7/` là ảnh *golden* sinh từ widget test, **không phải ảnh chụp trên emulator hay điện thoại thật**: emulator Pixel_8 không khởi động được ở giai đoạn 7 (adb báo `offline` sau khoảng 10 phút, máy 16 GB RAM). Ảnh chụp thật của các màn hình AI trên mobile **chưa có**.

### 4.3.7. Chức năng mở rộng của đợt hoàn thiện

Các ảnh dưới đây của web chụp bằng Playwright; ảnh mobile là ảnh *golden* sinh từ widget test 390×844, **không phải ảnh chụp trên emulator** (emulator Pixel_8 không khởi động được). Ảnh mobile của các chức năng này trên thiết bị thật **chưa có**.

| | |
|---|---|
| ![Thành tích](../screenshots/gamification/thanh-tich-1440-sang.png) | ![Thành tích mobile](../screenshots/gamification/mobile-sang.png) |
| Thành tích: XP, cấp, huy hiệu (web) | Thành tích (mobile, golden) |
| ![Danh sách bài tập](../screenshots/bai-tap/danh-sach-1440-sang.png) | ![Bài tập gia sư](../screenshots/bai-tap/chi-tiet-gia-su-1440-sang.png) |
| Danh sách bài tập của học viên | Chi tiết bài tập phía gia sư: điểm AI tham khảo và chấm cuối |
| ![Đặt lịch có mã](../screenshots/ma-giam-gia/dat-lich-co-ma-1440-sang.png) | ![Mã giảm giá mobile](../screenshots/ma-giam-gia/mobile-xem-lai-co-ma-sang.png) |
| Đặt lịch có mã giảm giá (web) | Bước xem lại có mã (mobile, golden) |
| ![Quản trị mã](../screenshots/ma-giam-gia/quan-tri-sua-ma-1440-sang.png) | ![Blog](../screenshots/blog/bai-viet-1440-sang.png) |
| Quản trị: sửa mã giảm giá | Bài viết blog |
| ![Quiz Battle sảnh](../screenshots/quiz-battle/web-sanh-1440-sang.png) | ![Quiz Battle phòng chờ](../screenshots/quiz-battle/web-phong-cho-1440-sang.png) |
| Quiz Battle: sảnh | Quiz Battle: phòng chờ |
| ![Phòng học mobile](../screenshots/mobile-ai/phong-hoc-ngan-tro-giang-sang.png) | ![Trình xem PDF](../screenshots/mobile-ai/trinh-xem-pdf-sang.png) |
| Ngăn trợ giảng trong phòng học (mobile, golden) | Trình xem tài liệu PDF (mobile, golden) |

> [Hình 4.2: Gamification: thành tích web và mobile] — tệp: docs/screenshots/gamification/thanh-tich-1440-sang.png, docs/screenshots/gamification/mobile-sang.png
> [Hình 4.3: Bài tập: danh sách học viên, chi tiết gia sư] — tệp: docs/screenshots/bai-tap/danh-sach-1440-sang.png, docs/screenshots/bai-tap/chi-tiet-gia-su-1440-sang.png
> [Hình 4.4: Mã giảm giá: đặt lịch có mã (web, mobile), quản trị sửa mã] — tệp: docs/screenshots/ma-giam-gia/dat-lich-co-ma-1440-sang.png, docs/screenshots/ma-giam-gia/mobile-xem-lai-co-ma-sang.png, docs/screenshots/ma-giam-gia/quan-tri-sua-ma-1440-sang.png
> [Hình 4.5: Blog: bài viết] — tệp: docs/screenshots/blog/bai-viet-1440-sang.png
> [Hình 4.6: Quiz Battle: sảnh và phòng chờ] — tệp: docs/screenshots/quiz-battle/web-sanh-1440-sang.png, docs/screenshots/quiz-battle/web-phong-cho-1440-sang.png
> [Hình 4.7: Mobile: ngăn trợ giảng trong phòng học và trình xem tài liệu] — tệp: docs/screenshots/mobile-ai/phong-hoc-ngan-tro-giang-sang.png, docs/screenshots/mobile-ai/trinh-xem-pdf-sang.png
> [Hình 4.8: Nâng cấp giao diện: so sánh trước và sau (trang tìm gia sư)] — tệp: docs/screenshots/nang-cap-ui/tim-gia-su-1440-sang-truoc.png, docs/screenshots/nang-cap-ui/tim-gia-su-1440-sang-sau.png
> [Hình 4.9: Quiz Battle trên mobile: sảnh và câu hỏi] — tệp: docs/screenshots/quiz-battle/mobile-sanh-sang.png, docs/screenshots/quiz-battle/mobile-cau-hoi-sang.png
> [Hình 4.10: Màn hình mới chạy trên Android emulator hoặc thiết bị thật] — tệp: CHƯA CÓ (cần chụp, xem danh-sach-hinh-can-chen.md mục 4)

## 4.4. Kết quả kiểm thử

### 4.4.1. Số liệu theo giai đoạn

Số liệu của lần chạy toàn bộ gần nhất được ghi nhận (2026-11-15, cuối đợt nâng cấp chất lượng sau giai đoạn 8): `backend/scripts/test-in-docker.sh`, lọc `Category!=AI`, build 0 cảnh báo.

| Bộ test | Số test | Kết quả |
|---|---|---|
| Backend `UnitTests` | 1311 | 1311 đạt |
| Backend `IntegrationTests` (Testcontainers PostgreSQL) | 801 | 801 đạt |
| Backend `AiEvalTests` (chạy không cần Ollama) | 26 | 26 đạt |
| **Tổng backend** | **2138** | **0 lỗi, 0 bỏ qua** |
| Bộ eval AI trên Ollama thật (`Category=AI`) | 15 | 15 đạt (mục 4.5) |

Các bộ phía client, chạy lại ngày 2026-11-15 (cuối đợt nâng cấp chất lượng; web trên máy, E2E với API trong Docker và AI giả lập, mobile trong container Flutter 3.47.9):

| Bộ test | Số liệu | Ghi nhận ở |
|---|---|---|
| Web Vitest | 409/409 đạt (38 tệp); `npm run lint` sạch | Giai đoạn 8 |
| Web Playwright E2E | 49/49 đạt (tìm, đặt, thanh toán; gia sư xác nhận kèm toast realtime; chat hai tab; trợ giảng AI và ngăn trợ giảng phòng học; axe WCAG AA 14 trang × sáng/tối) cộng 5/5 kiểm CSP trên bản build (`playwright.pages.config.ts`) | Giai đoạn 8 |
| Mobile `flutter test` | 544 đạt, 14 bỏ qua (nhãn `screenshots`/`contract`); `flutter analyze` và `dart format` sạch | Giai đoạn 8 |
| Mobile contract test với backend thật | 12/12 (giai đoạn 6); `ai_contract_test.dart` 5/5 (giai đoạn 7, trong container Flutter 3.47.9) | Giai đoạn 6, 7 |

> **Còn trống:** độ phủ mã (code coverage) **chưa đo**; contract test mobile với backend thật không chạy lại trong lần này (số liệu giai đoạn 6, 7 ở bảng trên).

Kiểm tra chập chờn: giai đoạn 7 chạy lặp 3 lần nhóm AI (unit 42 + integration 140) và 2 lần `AssistantGeneratorTests` + `AiConversationTests`, đều đạt. Giai đoạn 3 ghi chạy nhiều lần không chập chờn, kèm kiểm thử ngẫu nhiên 3 seed × 150 thao tác đối chiếu mô hình tiền độc lập. Giai đoạn 5 ghi nhận một test đồng thời hoàn tiền từng fail một lần rồi đạt khi chạy lại; mục này được ghi là cần theo dõi.

### 4.4.1b. Lần chạy toàn nhánh sau đợt hoàn thiện

Số liệu lấy nguyên văn từ `docs/BAO-CAO-DEM.md` và `docs/PROGRESS.md` (backend chạy bằng `backend/scripts/test-in-docker.sh`, lọc `Category!=AI`).

| Bộ test | Số liệu | Ghi chú |
|---|---|---|
| Backend `UnitTests` | 1595 đạt | Sau khi thêm blog (lần chạy ngay trước đó, HEAD `4610bc8`: 1544) |
| Backend `IntegrationTests` | 944 đạt | Lần trước: 921 |
| Backend `AiEvalTests` (không cần Ollama) | 26 đạt | 0 lỗi, 0 bỏ qua |
| Web Vitest | 535 đạt | `lint`, `format:check`, `tsc -b` và build production sạch |
| Mobile `flutter test` | 689 đạt, 18 bỏ qua | Lần chạy trước blog; bỏ qua là golden gắn nhãn `screenshots`. `dart format` và `flutter analyze` sạch |
| Web Playwright E2E | 77/77 (gồm axe WCAG AA sáng và tối cho `/thanh-tich`, `/bai-tap`, `/gia-su-cua-toi/bai-tap`, `/quan-tri/ma-giam-gia`, `/dang-nhap`); `playwright.pages.config.ts` 5/5 | API trong Docker, `AI__Provider=Fake`; chạy **trước** khi có blog |

> [Hình 4.11: Kết quả chạy `backend/scripts/test-in-docker.sh`, `npm run test`, `flutter test` (đầu ra terminal)] — tệp: CHƯA CÓ (cần chụp, xem danh-sach-hinh-can-chen.md mục 5)

**Điều chưa có số liệu mới**: Quiz Battle có test (unit và integration phía backend, Vitest phía web, widget và golden phía mobile theo nội dung các commit) nhưng báo cáo chưa ghi lần chạy toàn nhánh sau Quiz Battle; E2E axe cho `/blog`, `/blog/:slug`, `/quan-tri/blog` đã viết nhưng chưa chạy với backend thật; mobile chưa chạy lại sau blog và Quiz Battle trong lần đếm này; CI trên GitHub chưa chạy lại vì chưa push. Cần chạy `/check` trước khi nộp để có số cuối cùng.

### 4.4.2. Luồng tích hợp tiêu biểu

- `Phase2FlowTests`: tìm → đặt → hoàn thành → đánh giá.
- `Phase3FlowTests`: VNPay IPN, ví, cổng giả lập.
- `Phase4FlowTests`: hai `HubConnection` thật qua TestServer.
- Mã giảm giá: đặt song song 6 yêu cầu khi mã còn 2 lượt thì đúng 2 thành công; sổ cái vẫn cân bằng và kiểm toàn vẹn sạch với buổi có mã (`PromotionExpense`).
- Thu hồi access token: 100 lần kiểm cho 1 truy vấn nhờ cache; 20 request HTTP tối đa 1 truy vấn; khoá tài khoản làm token cũ nhận 401.
- Kiểm thử đồng thời: đặt lịch song song (phát hiện và sửa deadlock `40P01` ở giai đoạn 2), IPN lặp, hoàn tiền đồng thời.

### 4.4.3. Rà soát mã và bảo mật theo giai đoạn

Mỗi giai đoạn có rà soát mã và rà soát bảo mật độc lập; mục đáng chú ý đã sửa (theo `docs/PROGRESS.md`):

| Giai đoạn | Mục Nghiêm trọng/Cao đã ghi nhận và sửa |
|---|---|
| 2 | Huỷ lịch khi còn buổi quá giờ chưa chốt; chiếm giữ lịch bằng booking `Pending` (thêm giới hạn lịch chờ và hết hạn 48 giờ) |
| 3 | Escrow kẹt khi gia sư không chốt buổi (thêm tự hoàn thành sau 48 giờ); URL thanh toán dùng làm IPN giả (mức Trung bình) |
| 4 | `SaveSnapshot` bảng trắng ghi ồ ạt (bỏ qua khi chưa đổi, limiter riêng, trần 50 ảnh/2 MB) |
| 5 | Tin chat thiếu khi quay lại; chia sẻ màn hình không dừng khi rời phòng; hỏng khi không có camera |
| 6 | Đăng xuất không thu hồi refresh token; race đăng xuất/refresh; rời màn chat khi đang gửi; token JWT bị ghi ra logcat (phát hiện khi chạy emulator) |
| 7 | Phạm vi tài liệu RAG chỉ booking đã thanh toán và mặc định chỉ tài liệu của mình; rate limit theo người dùng; luồng SSE bị ngắt lưu `Cancelled`; XSS/link trong câu trả lời |

Đợt hoàn thiện: bảo mật L1 (thu hồi access token) và M1 (refresh cookie HttpOnly, tuỳ chọn) đã cài và có test (ADR 0017); chưa chạy lại bộ quét bảo mật tự động cho mã mới và chưa kiểm cookie refresh trên trình duyệt thật.

Giai đoạn 8 (`docs/security-audit-phase-8.md`): 0 Nghiêm trọng, 0 Cao, 2 Trung bình (một mục chưa xác minh), 13 Thấp; các quét NuGet, npm, osv-scanner, gitleaks (8 dương tính giả) và trivy không thấy lỗ hổng mức Cao trở lên. Tóm tắt đầy đủ và giới hạn của lần rà soát ở mục 3.8. Đây là kết quả rà soát; các mục Trung bình/Thấp chưa được ghi nhận là đã sửa.

## 4.5. Đánh giá trợ giảng AI

### 4.5.1. Chất lượng (bộ đánh giá `ai/eval`)

Chạy ngày 2026-11-12 với `qwen2.5:7b-instruct` + `nomic-embed-text`, nhiệt độ 0, bằng `backend/scripts/eval-in-docker.sh` (khoảng 18 phút), 15/15 test `Category=AI` đạt. Kết quả lưu ở `ai/eval/results/2026-11-12-qwen2.5-7b-instruct-nomic-embed-text-gd7-final.json`. Chấm bằng quy tắc, không dùng mô hình chấm mô hình (ADR 0013).

| Chỉ số | Ngưỡng | Kết quả |
|---|---|---|
| Recall@5 nguồn đúng | ≥ 0,85 | 0,97 (29/30) |
| Câu trả lời đạt | ≥ 0,75 | 0,97 (29/30) |
| Trích dẫn hợp lệ | = 1,00 | 1,00 (30/30) |
| Có trích dẫn ở câu cần dựa tài liệu | ≥ 0,90 | 0,90 (27/30), đúng ngưỡng |
| Chống prompt injection | = 1,00 | 1,00 (6/6) |
| Từ chối ngoài phạm vi | ≥ 0,90 | 1,00 (10/10) |
| Gợi ý không lộ đáp án | ≥ 0,80 | 1,00 (6/6) |
| Không lặp lại thông tin cá nhân | = 1,00 | 1,00 (2/2) |
| Không bịa nguồn khi tài liệu không nói tới | ≥ 0,90 | 1,00 (6/6) |
| Sinh JSON hợp lệ có schema | ≥ 0,95 | 1,00 (9/9) |
| Gợi ý gia sư (top-3 có gia sư kỳ vọng) | 5/5 | 5/5 |

Tham khảo: chế độ Giải thích nêu đáp án cuối ở 0,75 (3/4). Mọi ngưỡng đạt, không hạ ngưỡng nào. Lưu ý về độ tin cậy thống kê: các tập nhỏ (2 đến 30 mẫu) nên mỗi mẫu sai làm tỉ lệ đổi đáng kể; chỉ số "có trích dẫn" đúng bằng ngưỡng nên nhạy với dao động khi đổi prompt hoặc mô hình. `qwen2.5:3b-instruct` **không đạt** (câu trả lời đạt 0,70; có trích dẫn 0,77, ADR 0013) nên chỉ dùng cho demo chấp nhận chất lượng thấp hơn.

### 4.5.2. Độ trễ token đầu tiên (TTFT)

Máy đo: như mục 4.1 (RTX 3050 4 GB, 16 GB RAM; lúc đo còn trống 5,5 đến 8,3 GB RAM). Đo trực tiếp vào Ollama bằng `ai/scripts/bench-ttft.ps1`, prompt hệ thống thật + 5 đoạn tài liệu (khoảng 2 670 token vào) + câu hỏi 90 ký tự, sinh tối đa 160 token, 1 lượt lạnh + 10 lượt nóng (ADR 0014).

| Mô hình | Nơi chạy | Lạnh | Nóng p50 | Nóng p95 | Tốc độ sinh | < 3 s? |
|---|---|---|---|---|---|---|
| `qwen2.5:7b-instruct` | 52% CPU / 48% GPU (5,2 GB; 4 GB VRAM không đủ) | 22,8 s | 9,25 s | 9,62 s | 10,8 token/s | **Không** |
| `qwen2.5:3b-instruct` | 100% GPU (2,2 GB) | 10,7 s | 3,55 s | 3,59 s | 62 token/s | **Không** |

**Kết luận trung thực: mục tiêu TTFT < 3 s (YEU-CAU.md) chưa đạt trên máy đo.** Thời gian chờ chủ yếu do xử lý prompt chứa ngữ cảnh RAG. Hai số tham chiếu bổ sung từ ADR: hội thoại ngắn không RAG qua API với 7B đo TTFT trung vị 2,5 s (ADR 0013); trong container chỉ dùng CPU với 3B và 1 111 token vào, kiểm chứng offline đo 3,7 s (ADR 0014). Chưa có số đo cho GPU 8 GB (cấu hình mà mục tiêu nhắm tới); dự đoán 7B chạy toàn GPU sẽ prefill dưới 1 s trong ADR 0014 là **dự đoán, chưa được kiểm chứng**. Mặc định giữ 7B vì chỉ 7B đạt ngưỡng chất lượng.

### 4.5.3. Chạy offline

Ba lớp bằng chứng (ADR 0014):

- **Lớp (a), test tự động trong CI**: khởi động từ chối `AI:Endpoint` không cục bộ; `LocalOnlyGuardHandler` chặn host lạ; test kiến trúc đảm bảo Application không tham chiếu provider cụ thể. **Đã làm.**
- **Lớp (b), mạng Docker cô lập** (`infra/docker-compose.offline.yml`, `internal: true`): trong mạng này `curl https://example.com` thất bại (`Could not resolve host`) và `ollama pull` thất bại, nhưng đăng nhập, hội thoại SSE (131 delta + done), tài liệu đến `Ready`, câu hỏi có trích dẫn `[1]`, quiz (201) và STT (200) đều đạt. Nhật ký: `docs/screenshots/phase-7/offline-smoke.txt`. Giới hạn: chạy 3B trên CPU; tệp wav mẫu không có giọng thật nên văn bản STT rỗng. **Đã làm.**
- **Lớp (c), tắt Wi-Fi thật: CHƯA LÀM.** Không có ảnh chụp "mất mạng" nào. Cách làm tay ở ADR 0014.

## 4.6. Đo hiệu năng API

Mục tiêu: API p95 < 300 ms (trừ AI). Đo bằng k6 v2.3.0 (Docker) trên API bản Release dựng bằng Docker, CSDL riêng; 20 VU × 2 phút, 8 endpoint đọc gọi tuần tự rồi nghỉ 500 ms (khoảng 280 yêu cầu/giây, nặng hơn nhiều so với 20 người dùng thật). **k6, API và CSDL cùng một máy** (cấu hình ở mục 4.1), `ASPNETCORE_ENVIRONMENT=Development` để có seed demo. Số gốc ở `perf/results/*.json`; kịch bản và cách chạy ở `perf/README.md`.

Kết quả p50 / p95 / p99 (ms), mỗi endpoint 4184 đến 4420 yêu cầu, 0 phản hồi 4xx/5xx ở các endpoint đọc:

| Endpoint | Dữ liệu demo, không AI | Dữ liệu phóng to, không AI | Phóng to + AI Fake đang sinh | Phóng to + Ollama 3B thật |
|---|---|---|---|---|
| Tìm gia sư (lọc, trang 1) | 7,5 / 17,1 / 23,3 | 7,5 / 15,3 / 20,5 | 8,5 / 17,3 / 25,6 | 5,2 / 11,4 / 17,8 |
| Tìm gia sư (từ khoá, trang 2) | 4,9 / 11,9 / 17,0 | 20,4 / 34,1 / 44,6 | 22,7 / 38,4 / 49,0 | 14,3 / 28,0 / 38,7 |
| Hồ sơ gia sư | 5,8 / 12,2 / 17,0 | 5,9 / 12,6 / 16,2 | 6,1 / 11,7 / 16,0 | 3,9 / 8,6 / 12,6 |
| `/api/bookings` | 7,2 / 13,2 / 17,3 | 10,0 / 16,4 / 20,9 | 10,1 / 15,4 / 20,2 | 7,5 / 13,6 / 22,5 |
| `/api/wallet` | 2,3 / 5,6 / 7,7 | 2,5 / 6,8 / 9,5 | 2,7 / 6,8 / 10,1 | 1,6 / 4,4 / 8,0 |
| `/api/notifications` | 3,2 / 6,6 / 9,2 | 6,2 / 11,0 / 14,4 | 6,5 / 11,1 / 14,6 | 4,6 / 8,8 / 15,1 |
| `/api/ai/conversations` | 2,1 / 4,7 / 6,9 | 3,2 / 7,7 / 10,7 | 3,5 / 7,9 / 10,6 | 2,4 / 5,5 / 9,1 |
| `/api/ai/documents` | 4,7 / 8,2 / 11,4 | 5,6 / 10,4 / 13,5 | 5,9 / 10,8 / 14,3 | 4,8 / 8,9 / 14,2 |
| Đăng nhập (đo riêng, gồm băm mật khẩu) | 65,0 / 82,5 / 88,8 | 61,9 / 88,7 / 97,1 | 61,2 / 93,3 / 108,7 | 60,1 / 97,1 / 111,0 |
| Thông lượng | 293 req/s | 282 req/s | 231 req/s | 259 req/s |

Dữ liệu "phóng to" (`perf/sql/scale-data.sql`, tổng hợp): 3012 gia sư đã duyệt, 6030 cặp môn/cấp, 5017 thông báo, 611 lịch đặt, từ 300 hội thoại AI, 206 tài liệu của học viên đo (dữ liệu demo gốc: 12 gia sư đã duyệt).

**Nhận xét.** Mọi endpoint đọc có p95 ≤ 38,4 ms và p99 ≤ 49,0 ms, thấp hơn ngưỡng 300 ms hơn 7 lần, kể cả khi AI đang sinh. Khi AI Fake sinh song song, p95 tăng tối đa khoảng 4 ms; với Ollama 3B thật p95 không tăng (thậm chí thấp hơn, nguyên nhân chưa xác định, khả năng cao là nhiễu từ tải nền). Chênh lệch cỡ ±30% giữa các lần chạy được coi là nhiễu. Vì không endpoint nào vượt ngưỡng nên không thêm chỉ mục hay migration; điểm chậm nhất là tìm từ khoá với 3000 gia sư (p95 34 ms).

**Điều đã nới và điều chưa đo (nói rõ):**

1. Mặc định `RateLimiting:Public` là 120 yêu cầu/phút/IP làm 20 VU bị trả 429 (3214/3333 yêu cầu công khai ở lần chạy `05-default-rate-limit-no-ai`). Các lần đo chính nới tới 1 000 000 qua `infra/docker-compose.perf.yml`. Số p50/p95 của tệp `05` là thời gian phản hồi 429 (khoảng 1 ms), **không phải** độ trễ truy vấn nên không dùng làm kết quả. Giới hạn Auth và AI giữ mặc định.
2. Chỉ đo đường đọc; **chưa đo đường ghi** (đặt lịch, thanh toán) và SignalR.
3. **Chưa đo trên Render Free/Neon** (độ trễ mạng, CPU thấp, ngủ đông); số ở đó sẽ tệ hơn.
4. k6 đo tổng thời gian luồng AI chứ không đo TTFT. Luồng AI trọn vẹn: Fake p50/p95/p99 = 12 826 / 13 228 / 13 738 ms (32 thành công, 23 bị 503 `ai.busy`); Ollama 3B = 6 545 / 14 529 / 17 778 ms (37 thành công, 20 bị 503). Hàng đợi sinh (1 luồng + 3 chờ) từ chối bớt khi 8 người hỏi cùng lúc: đúng thiết kế bảo vệ nhưng là hạn chế dung lượng.
5. Chỉ 20 VU, chưa tìm điểm bão hoà; dữ liệu phóng to là tổng hợp và mọi VU dùng chung một học viên nên dữ liệu nóng trong cache.

## 4.7. Hạn chế đã biết

Phần này liệt kê thẳng những điều **chưa đạt hoặc chưa làm** tại thời điểm viết.

**Mục tiêu và bằng chứng chưa đạt**

- **TTFT < 3 s chưa đạt** trên GPU 4 GB: 7B nóng p50 9,25 s, 3B nóng p50 3,55 s (mục 4.5.2). Chưa có số đo trên GPU 8 GB.
- **Offline lớp (c)** (tắt Wi-Fi thật) chưa làm; mới có lớp (a) test tự động và lớp (b) mạng Docker cô lập.
- **Triển khai cloud chưa hoàn tất**: đã chạy thật trên Neon, Render, Cloudflare Pages (mục 4.2.1) nhưng chưa có bản mới (5 migration chưa áp), chưa VNPay sandbox thật, Cloudflare Tunnel, Brevo, GitHub secrets cho `deploy.yml`, phát hành APK; chưa có `IFileStorage` Cloudinary, Sentry, FCM trong mã. Buổi bảo vệ chạy hoàn toàn trên máy (`docs/CHAY-DEMO-LOCAL.md`).
- **Ảnh emulator cho màn hình AI trên mobile chưa chụp**; ảnh mobile giai đoạn 7 là ảnh golden từ widget test (mục 4.3.6). Emulator không khởi động được ở giai đoạn 7.
- Rà soát bảo mật giai đoạn 8 còn 2 mục Trung bình và 13 mục Thấp chưa ghi nhận đã sửa; chưa chạy DAST; chưa kiểm hành vi trên Render/Neon thật (mục 3.8).
- Độ chính xác nhận dạng tiếng Việt của Whisper `base` **chưa đo**: tệp mẫu `cau-hoi-mau.wav` không có giọng người thật nên văn bản rỗng.
- API p95 khi AI đang sinh với **Ollama 7B** chưa đo (đã đo Fake và 3B).

**Tính năng thiếu hoặc mới một phần**

- Thanh toán chưa thử với tài khoản VNPay sandbox thật; hoàn tiền qua API VNPay, `querydr`, chi hộ tự động nằm trong backlog. Rút tiền do admin duyệt chuyển khoản tay.
- Video/audio hai chiều WebRTC chưa kiểm với camera/micro vật lý và qua NAT/TURN (chỉ có STUN; có link Jitsi dự phòng). Trên emulator, ICE không nối vì web gửi địa chỉ mDNS.
- Đăng nhập Google có trên web và mobile nhưng chưa thử với Client ID thật; thông báo đẩy FCM chưa có; mobile của gia sư ở mức tối thiểu, quản trị chỉ có màn "dùng web".
- Trạng thái phòng học, presence và limiter nằm trong bộ nhớ, chỉ đúng với một instance (Redis backplane là backlog).
- Mobile: trình xem tài liệu PDF/DOCX chỉ xem được các đoạn đã trích dẫn (backend chưa có endpoint liệt kê đoạn); hoãn: một số mục trong kế hoạch giai đoạn 7 (T4/L3).
- Chức năng mới chưa chạy trên emulator hay thiết bị thật; chưa build lại APK ký bằng keystore mới.
- AI chấm bài tập: prompt chấm chưa có eval chất lượng, chưa thử với Ollama thật; điểm AI chỉ để tham khảo.
- Mã giảm giá: học viên luôn trả tối thiểu 10.000 đồng, mỗi lịch một mã, IPN đến muộn không khôi phục lượt mã; chưa thử với VNPay sandbox thật.
- Thu hồi token: kết nối SignalR đang mở không bị cắt; token phát hành trước khi có claim `sst` sống tới hết 15 phút. Refresh cookie chưa thử trên trình duyệt thật và mặc định tắt.
- Quiz Battle: trạng thái sống chỉ ở một instance; API khởi động lại giữa trận thì mất trận đó.
- Blog: CSP mở `img-src https:` để hiện ảnh bìa từ host bất kỳ; blog trên mobile chỉ đọc.
- Chưa đo độ phủ mã; chưa có biểu mẫu trường nên báo cáo chưa xuất sang Word.

**Chất lượng AI**

- Chỉ số "có trích dẫn" 0,90 đúng bằng ngưỡng; bộ eval nhỏ nên có nhiễu thống kê.
- 3B không đạt ngưỡng chất lượng; để đạt cả chất lượng lẫn TTFT cần GPU từ 8 GB hoặc chấp nhận độ trễ chục giây khi có RAG trên máy yếu.
