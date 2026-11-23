# Danh sách hình cần chèn vào báo cáo

Quy ước: trong các chương, mỗi chỗ cần ảnh có một dòng `> [Hình X.Y: mô tả] — tệp: ...`. Ảnh `docs/screenshots/...` ở bảng A đã có thật trong kho (đã kiểm sự tồn tại tệp). Ảnh mobile ghi "golden" là ảnh sinh từ widget test 390x844, không phải ảnh emulator. Các hình ở chương 4 mục 4.3.1 đến 4.3.6 (ảnh phase-1, 5, 6, 7, 8) đã chèn sẵn dạng `![...](...)` từ trước nên không lặp lại ở đây.

## A. Hình đã có ảnh

| STT | Số hình | Mô tả | Tệp ảnh | Trạng thái |
|---|---|---|---|---|
| 1 | 1.1 | Trang thành tích (XP, cấp, huy hiệu), web | `docs/screenshots/gamification/thanh-tich-1440-sang.png` | Đã có |
| 2 | 3.2 | Trang thành tích, web | `docs/screenshots/gamification/thanh-tich-1440-sang.png` | Đã có |
| 3 | 3.3 | Gia sư giao bài tập, web | `docs/screenshots/bai-tap/giao-bai-1440-sang.png` | Đã có |
| 4 | 3.4 | Chi tiết bài tập phía học viên | `docs/screenshots/bai-tap/chi-tiet-hoc-vien-1440-sang.png` | Đã có |
| 5 | 3.5 | Gia sư chấm điểm, mobile (golden) | `docs/screenshots/bai-tap/mobile-cham-diem-gia-su-sang.png` | Đã có |
| 6 | 3.6 | Đặt lịch có mã giảm giá, web | `docs/screenshots/ma-giam-gia/dat-lich-co-ma-1440-sang.png` | Đã có |
| 7 | 3.7 | Quản trị mã giảm giá | `docs/screenshots/ma-giam-gia/quan-tri-ma-giam-gia-1440-sang.png` | Đã có |
| 8 | 3.9 | Danh sách blog | `docs/screenshots/blog/danh-sach-1440-sang.png` | Đã có |
| 9 | 3.10 | Quản trị blog | `docs/screenshots/blog/quan-tri-1440-sang.png` | Đã có |
| 10 | 3.11 | Màn câu hỏi Quiz Battle, web | `docs/screenshots/quiz-battle/web-cau-hoi-1440-sang.png` | Đã có |
| 11 | 3.12 | Tổng kết trận Quiz Battle, web | `docs/screenshots/quiz-battle/web-tong-ket-1440-sang.png` | Đã có |
| 12 | 3.13 | Bảng xếp hạng Quiz Battle, mobile (golden) | `docs/screenshots/quiz-battle/mobile-xep-hang-sang.png` | Đã có |
| 13 | 4.2 | Thành tích web và mobile | `docs/screenshots/gamification/thanh-tich-1440-sang.png`, `docs/screenshots/gamification/mobile-sang.png` | Đã có |
| 14 | 4.3 | Bài tập: danh sách học viên, chi tiết gia sư | `docs/screenshots/bai-tap/danh-sach-1440-sang.png`, `docs/screenshots/bai-tap/chi-tiet-gia-su-1440-sang.png` | Đã có |
| 15 | 4.4 | Mã giảm giá: đặt lịch, mobile, quản trị sửa mã | `docs/screenshots/ma-giam-gia/dat-lich-co-ma-1440-sang.png`, `docs/screenshots/ma-giam-gia/mobile-xem-lai-co-ma-sang.png`, `docs/screenshots/ma-giam-gia/quan-tri-sua-ma-1440-sang.png` | Đã có |
| 16 | 4.5 | Bài viết blog | `docs/screenshots/blog/bai-viet-1440-sang.png` | Đã có |
| 17 | 4.6 | Quiz Battle: sảnh, phòng chờ | `docs/screenshots/quiz-battle/web-sanh-1440-sang.png`, `docs/screenshots/quiz-battle/web-phong-cho-1440-sang.png` | Đã có |
| 18 | 4.7 | Mobile: ngăn trợ giảng trong phòng học, trình xem PDF (golden) | `docs/screenshots/mobile-ai/phong-hoc-ngan-tro-giang-sang.png`, `docs/screenshots/mobile-ai/trinh-xem-pdf-sang.png` | Đã có |
| 19 | 4.8 | Nâng cấp UI: trước và sau (tìm gia sư) | `docs/screenshots/nang-cap-ui/tim-gia-su-1440-sang-truoc.png`, `docs/screenshots/nang-cap-ui/tim-gia-su-1440-sang-sau.png` | Đã có |
| 20 | 4.9 | Quiz Battle mobile: sảnh, câu hỏi (golden) | `docs/screenshots/quiz-battle/mobile-sanh-sang.png`, `docs/screenshots/quiz-battle/mobile-cau-hoi-sang.png` | Đã có |

Ghi chú: mỗi ảnh web còn có bản `-toi` (giao diện tối) và `-390-` (độ rộng điện thoại) trong cùng thư mục, dùng khi cần bản tối hoặc bản hẹp.

## B. Hình CHƯA CÓ, cần chụp thêm

| STT | Số hình | Mô tả | Tệp ảnh dự kiến | Hướng dẫn chụp |
|---|---|---|---|---|
| 1 | 3.1 | Màn đăng nhập có nút "Tiếp tục với Google" (web và mobile) | `docs/screenshots/google/dang-nhap-web-sang.png`, `docs/screenshots/google/dang-nhap-mobile-sang.png` | Cần Client ID thật: tạo OAuth Client loại Web trong Google Cloud Console (xem `docs/VIEC-CUA-TOI.md`), đặt biến cấu hình Client ID cho web (nút chỉ hiện khi có), chạy web rộng 1440 px và chụp trang `/dang-nhap` bằng Playwright. Mobile: build với `--dart-define=GOOGLE_SERVER_CLIENT_ID=...`, chụp trên điện thoại thật hoặc emulator có Google Play |
| 2 | 3.8 | Quản trị, tài chính, hiện chi khuyến mãi (`promotionsFunded`) sau khi có buổi dùng mã đã giải ngân | `docs/screenshots/ma-giam-gia/quan-tri-tai-chinh-1440-sang.png` | Chạy `infra/scripts/demo-local.sh`; học viên đặt lịch dùng mã `CHAOBAN10`, thanh toán giả lập, gia sư xác nhận và chốt buổi, đợi giải ngân; rồi admin vào trang tài chính và chụp 1440 px. Kiểm trước xem web đã hiện `promotionsFunded` chưa (nếu chưa, chụp phản hồi `GET /api/admin/finance/summary`) |
| 3 | 4.1 | Web trên Cloudflare Pages và `/health` của API trên Render | `docs/screenshots/phase-8/cloud-pages-va-health.png` | Mở địa chỉ Cloudflare Pages của project `tutorplatform` và `/health` của `tutorplatform-api` (Render Free ngủ sau 15 phút, mở trước vài phút cho tỉnh). Không để lộ bí mật hay mật khẩu trong ảnh |
| 4 | 4.10 | Các màn mới (thành tích, bài tập, mã giảm giá, Quiz Battle, blog, ngăn trợ giảng) trên thiết bị thật hoặc emulator | `docs/screenshots/mobile-that/*.png` | Emulator Pixel_8 không khởi động được trên máy 16 GB RAM. Dùng điện thoại thật: build APK với `API_BASE_URL=http://<IP-LAN>:5081` trỏ về stack demo, cài bằng `adb install`, chụp bằng `adb exec-out screencap -p > anh.png`. Nên chụp đủ 6 màn |
| 5 | 4.11 | Đầu ra terminal của các lệnh test | `docs/screenshots/kiem-thu/backend.png`, `web.png`, `mobile.png` | Chạy `/check` (hoặc `backend/scripts/test-in-docker.sh`, `cd web && npm run test`, `cd mobile && flutter test`) và chụp dòng tổng kết. Cần chạy lại vì số liệu hiện có chưa gồm Quiz Battle |
| 6 | P.1 | Đầu ra `infra/scripts/demo-local.sh` và trang web cổng 5174 | `docs/screenshots/demo-local/script-xong.png` | Chạy `bash infra/scripts/demo-local.sh` trong Git Bash, chụp terminal lúc in bảng địa chỉ và trình duyệt tại http://localhost:5174. Không dùng `--show-passwords` khi chụp |
| 7 | P.2 | Xác nhận chữ ký APK release | `docs/screenshots/apk/apksigner-verify.png` | Chạy `API_BASE_URL=... mobile/scripts/build-release-apk.sh ra.apk` (cần `C:/DoAn/keys/release-signing.env`), rồi `apksigner verify --print-certs ra.apk` trong build-tools của Android SDK; chụp, che mọi giá trị nhạy cảm |

Hình đề xuất thêm nếu còn thời gian (chưa gắn trong chương): (a) DevTools hiện cookie `tp_rt` HttpOnly khi bật `Auth:RefreshCookie:Enabled` (chứng minh M1); (b) Neon dashboard có extension `vector`; (c) trang `/scalar` có nhóm endpoint mới (quiz-battle, coupons, assignments).
