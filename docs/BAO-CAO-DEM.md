# Báo cáo làm việc ban đêm (nhánh `hoan-thien-do-an`)

Trạng thái: **dừng giữa chừng vì hết hạn mức sử dụng**. Không push, không merge vào `main`, không redeploy Render/Cloudflare, không áp migration lên DB dev.

## Đã làm (mỗi việc một commit, có test)
| # | Việc | Commit | Kiểm thử |
|---|---|---|---|
| 1 | Sửa test PDF chập chờn (quá hạn trích văn bản luôn là `Unreadable`) | `35d7ee0` | 7/7 chạy 3 lần |
| 2 | Nút đăng nhập Google web (CSP mở có điều kiện) và mobile (`google_sign_in`) | `4dcdc20`, `d5f912d`, `dd78258` | web 56 test auth/build; mobile 5 test mới |
| 3a | Gamification (XP, cấp, huy hiệu): backend, web, mobile | `921b9d4`, `95d142e`, `c3d54bd` | backend unit 1381/int 840; web vitest 458; mobile 601 pass |
| 3b | Bài tập (giao, nộp, AI chấm sơ bộ, chấm cuối): backend, web, mobile | `abfe686`, `f2cbde0`, `6beb9fb` | backend unit 1470/int 871; web 483; mobile 638 pass |
| 3c | Mã giảm giá: **chỉ backend** | `6b6af71` | unit 1534/int 894/AiEval 26, csharpier sạch |
| 6 | Keystore release `C:\DoAn\keys` + script build ký qua biến môi trường | `4844170` | keystore tạo và kiểm bằng keytool; chưa build APK ký bằng khoá này |

Migration mới (chỉ tạo, **chưa áp lên DB dev**): `AddGamification`, `AddAssignments`, `AddCoupons`.

## Dở / chưa làm
- **Mã giảm giá web và mobile**: hai agent bị dừng giữa chừng. Có thể còn thay đổi chưa commit trong `web/` và `mobile/`; xem `git status`, kiểm `npm run test` / `flutter test` rồi hoàn thiện hoặc `git checkout -- web mobile` để bỏ. UI nhập mã và trang admin `/quan-tri/ma-giam-gia` **chưa có**.
- Mobile: ngăn trợ giảng AI trong phòng học, trình xem tài liệu (mục 4).
- Bảo mật M1 (cookie HttpOnly cho refresh token web), L1 (security stamp trong access token) (mục 5).
- Cập nhật `ROADMAP.md`, `PROGRESS.md`, `README.md` cho đúng thực tế đã deploy (mục 7). Hiện vẫn ghi "chưa deploy thật".
- Nhóm Could: Quiz Battle, blog (mục 8).
- Chưa chạy: E2E Playwright với backend thật cho các trang mới (gamification, bài tập); prompt chấm bài chưa đánh giá với Ollama thật; chưa chạy toàn bộ test lần cuối trên cả nhánh sau khi gộp mọi commit.

## Việc cần bạn làm
Xem `docs/VIEC-CUA-TOI.md`: Google Console (origin web, OAuth client Android với SHA-1 release `F0:96:A3:10:D1:E9:BC:CB:F8:48:E7:2C:C5:82:CC:1C:0F:F1:FE:C6`, `VITE_GOOGLE_CLIENT_ID`, `GOOGLE_SERVER_CLIENT_ID`), sao lưu keystore, GitHub secrets cho `release-apk.yml`. Brevo, FCM, Cloudinary, Sentry, VNPay thật: chưa chuẩn bị mã trong đợt này.
Trước khi deploy: áp 3 migration mới lên Neon bằng bundle (`infra/Dockerfile.api --target migrate`) và DB dev khi bạn đồng ý.
