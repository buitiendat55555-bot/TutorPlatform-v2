# Báo cáo làm việc (nhánh `hoan-thien-do-an`)

Không push, không merge vào `main`, không redeploy Render/Cloudflare, không áp migration lên DB dev hay Neon, không in/commit bí mật. Mỗi việc một commit riêng, có test.

## Đã làm
| # | Việc | Commit | Kiểm thử |
|---|---|---|---|
| 1 | Test PDF chập chờn: trích văn bản quá hạn luôn `Unreadable` | `35d7ee0` | `DocumentExtractorTests` 7/7 chạy 3 lần |
| 2 | Đăng nhập Google: nút web (GIS, CSP mở có điều kiện) + mobile (`google_sign_in` 7) → `/api/auth/google` | `4dcdc20`, `d5f912d`, `dd78258` | web 56 test auth/build; mobile 5 test mới |
| 3a | Gamification: XP, cấp, huy hiệu (backend, web, mobile) | `921b9d4`, `95d142e`, `c3d54bd` | xem tổng kết bên dưới |
| 3b | Bài tập: giao, nộp, AI chấm sơ bộ (chỉ tham khảo), gia sư chấm cuối | `abfe686`, `f2cbde0`, `6beb9fb` | |
| 3c | Mã giảm giá: backend (sổ cái `PromotionExpense`, ADR 0016), web (ô mã + admin `/quan-tri/ma-giam-gia`), mobile (ô mã ở bước Xem lại) | `6b6af71`, `a01ad05`, `4b0a163` | |
| 4 | Mobile: ngăn trợ giảng AI trong phòng học + trình xem tài liệu | `4610bc8` | |
| 5a | Bảo mật L1: thu hồi access token (claim `sst`, cache ≤ 60 s) và M1: refresh token cookie HttpOnly **opt-in, mặc định tắt** (ADR 0017), backend | `c4db2f2` | |
| 5b | Web hỗ trợ chế độ cookie (`VITE_REFRESH_COOKIE`, mặc định tắt) | `acf4a51` | |
| 6 | Keystore release `C:\DoAn\keys` + `mobile/scripts/build-release-apk.sh` ký qua biến môi trường | `4844170` | keystore kiểm bằng keytool |
| 7 | README, ROADMAP, PROGRESS cho đúng thực tế đã deploy | `971e263`, `a49f1e1` | |
| 8 | E2E: spec luồng giao bài → nộp → thành tích | `6cb11ad` | |
| 9 | Blog công khai (nhóm Could): backend CRUD admin + công khai, web `/blog`, `/blog/:slug`, admin `/quan-tri/blog` (Markdown an toàn, `react-markdown` 10.1.0) | `a3c90a5`, `511feb3` | backend unit 1595 + integration 944 + AiEval 26; web vitest 535, lint/format/tsc/build sạch |

Migration mới (chỉ tạo, **chưa áp** lên DB dev/Neon): `AddGamification`, `AddAssignments`, `AddCoupons`, `AddBlogPosts`. Lưu ý blog: CSP web mở `img-src https:` để hiện ảnh bìa từ host bất kỳ (chủ host ảnh thấy IP người xem); nếu không muốn, đổi lại `web/build/pagesHeaders.ts`.

## Kết quả test toàn nhánh (chạy thật, HEAD `4610bc8` + spec E2E)
- **Backend** (`backend/scripts/test-in-docker.sh`, lọc `Category!=AI`): unit 1544/1544, integration 921/921, AiEval 26/26, 0 lỗi, 0 bỏ qua. `dotnet csharpier check` sạch (do agent chạy trước commit cuối; một dòng xuống dòng ở `AuthEndpoints.cs` được format sau lần chạy test).
- **Web**: `lint`, `format:check`, `tsc -b` sạch; vitest 515/515 (46 tệp); build production đạt.
- **Mobile**: `dart format` (0 thay đổi), `flutter analyze` sạch; `flutter test` 689 đạt, 18 bỏ qua (golden gắn tag `screenshots`, bỏ qua mặc định).
- **E2E Playwright** (API trong Docker, `AI__Provider=Fake`, seed demo, bí mật ngẫu nhiên): `npx playwright test` 77/77 (gồm axe WCAG AA sáng/tối cho `/thanh-tich`, `/bai-tap`, `/gia-su-cua-toi/bai-tap`, `/quan-tri/ma-giam-gia`, `/dang-nhap`), `playwright.pages.config.ts` 5/5.

## Chưa làm / hạn chế
- **Nhóm Could**: blog công khai đã làm (web + backend, chưa có trên mobile); **Quiz Battle chưa làm**. E2E axe cho `/blog`, `/blog/:slug`, `/quan-tri/blog` đã thêm vào spec nhưng chưa chạy với backend thật (77/77 ở trên là trước khi có blog). Test toàn nhánh chạy lại sau blog chỉ ở phạm vi từng phần (backend và web như trong bảng), chưa chạy lại mobile.
- Chưa chạy trên emulator/thiết bị thật (emulator Pixel_8 không boot); mobile mới có widget test và golden. Chưa build lại APK ký bằng keystore mới sau các tính năng mới.
- Chưa thử với backend thật: cookie refresh trên trình duyệt thật (cross-site cần `SameSite=None`), nút Google với Client ID thật, AI chấm bài với Ollama thật (prompt chấm chưa có eval chất lượng), VNPay sandbox thật với mã giảm giá.
- Mã giảm giá: học viên luôn trả tối thiểu 10.000 đ; mỗi lịch một mã; IPN đến muộn sau khi lịch hết hạn không khôi phục lượt mã.
- Trình xem tài liệu mobile: PDF/DOCX chỉ xem các đoạn đã trích dẫn (backend chưa có endpoint liệt kê đoạn).
- Kết nối SignalR đang mở không bị cắt khi thu hồi access token (chỉ kết nối mới bị từ chối). Token phát hành trước khi có claim `sst` sống tới hết 15 phút.
- `web/CLAUDE.md` vẫn mô tả auth chỉ dùng `tp.rt` (agent không được sửa CLAUDE.md); bạn cập nhật tay nếu bật chế độ cookie.
- CI trên `main` từng đỏ vì test PDF chập chờn (đã sửa ở `35d7ee0`); chưa chạy lại CI trên GitHub vì chưa push.

## Việc cần bạn làm
Xem `docs/VIEC-CUA-TOI.md` (Google Console, keystore, đưa tính năng mới lên cloud theo đúng thứ tự: merge → áp 3 migration lên Neon → redeploy Render → deploy web → build APK, các quyết định, VNPay/Tunnel/Brevo/GitHub secrets).
