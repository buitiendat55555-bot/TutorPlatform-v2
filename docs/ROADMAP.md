# Roadmap

Mỗi giai đoạn từng chạy bằng lệnh `/phase <số>` của Claude Code (cấu hình lệnh đã gỡ khỏi repo). Cột Trạng thái cập nhật khi xong (☐ chưa, ◐ đang làm, ☑ xong).

| # | Giai đoạn | Nội dung chính | Tiêu chí xong | Trạng thái |
|---|---|---|---|---|
| 0 | Khởi tạo | Monorepo, `.gitignore`, `infra/docker-compose.yml` (postgres+pgvector, ollama, mailpit), solution .NET rỗng theo Clean Architecture, Vite React, Flutter app, GitHub Actions CI (build+test 3 phần), README | `docker compose up` chạy; CI xanh | ☑ |
| 1 | Nền backend | Domain entities + ERD, EF Core migrations, seed demo, Identity + JWT + refresh token, phân quyền 3 vai trò, ProblemDetails, OpenAPI/Scalar, logging Serilog | Đăng ký/đăng nhập qua API có test tích hợp | ☑ |
| 2 | Nghiệp vụ gia sư | Hồ sơ gia sư + upload + duyệt, tìm kiếm/lọc, lịch rảnh, đặt lịch (đơn + định kỳ), huỷ, đánh giá, nhắc lịch (background job) | Luồng tìm → đặt → hoàn thành → đánh giá chạy qua API | ☑ |
| 3 | Thanh toán | VNPay sandbox (tạo URL, IPN, return), ví escrow, giải ngân, hoàn tiền, rút tiền, đối soát admin | Test IPN giả lập; số dư ví đúng trong mọi kịch bản | ☑ |
| 4 | Realtime | SignalR: chat 1-1, thông báo, bảng trắng; phòng học video (Jitsi nhúng hoặc WebRTC) | 2 client chat được; thông báo đặt lịch realtime | ☑ |
| 5 | Web React | Trang công khai, học viên, gia sư, admin; client API sinh từ OpenAPI | E2E Playwright cho tìm → đặt → thanh toán | ☑ |
| 6 | Mobile Flutter | Đăng nhập, tìm gia sư, đặt lịch, thanh toán (WebView VNPay), lịch học, chat, thông báo | Chạy trên Android emulator; widget test màn chính | ☑ |
| 7 | Trợ giảng AI cục bộ | Ollama chat streaming, chế độ gợi ý/giải thích, RAG pgvector + trích dẫn, sinh quiz/flashcard/tóm tắt, gợi ý gia sư bằng embedding, Whisper.net STT, giới hạn + kiểm duyệt; tích hợp web + mobile | Hoạt động khi ngắt Internet; bộ câu hỏi đánh giá RAG đạt ngưỡng | ☑ |
| 8 | Hoàn thiện + triển khai | Triển khai miễn phí (Neon, Render, Cloudflare Pages, Cloudflare Tunnel cho Ollama, APK trên GitHub Releases), security audit, hiệu năng, dọn code, seed demo đẹp, tài liệu, sơ đồ, báo cáo + slide bảo vệ | Checklist `security-auditor` sạch; báo cáo đủ chương | ◐ |

Ghi chú giai đoạn 7 (trung thực): tiêu chí ROADMAP đạt qua offline lớp (a) test CI + lớp (b) Docker mạng cô lập và eval đạt mọi ngưỡng với 7B; lớp (c) tắt Wi-Fi thật chưa làm; mục tiêu YEU-CAU TTFT < 3 s chưa đạt trên máy dev GPU 4 GB (7B 9,25 s, 3B 3,55 s). Chi tiết: `docs/adr/0014-model-va-phan-cung.md`, `docs/PROGRESS.md`.

Ghi chú giai đoạn 8 (trung thực, cập nhật 2026-11-22): **đã deploy thật** lên Neon (migration bằng bundle), Render (`tutorplatform-api`) và Cloudflare Pages; đăng nhập admin + 6 tài khoản demo và web chạy được trên cloud. Chưa xong: VNPay sandbox thật (chưa khai IPN, chưa chạy giao dịch), Cloudflare Tunnel (AI ngoại tuyến trên cloud), Brevo (email), GitHub secrets cho `deploy.yml`, phát hành APK qua GitHub Releases, Cloudinary/FCM/Sentry; chưa xác minh `ForwardLimit` (M2) và SSE qua proxy thật. Giai đoạn chuyển sang ☑ khi hoàn tất `docs/DEPLOY-CHECKLIST.md` và checklist `security-auditor` sạch sau deploy. Sau GĐ8 đã thêm: đăng nhập Google, gamification, bài tập, mã giảm giá (xem PROGRESS.md). Chi tiết: `docs/adr/0015-trien-khai-mien-phi.md`, `docs/PROGRESS.md`.

Ghi chú nhánh `feat/lop-hoc-tuong-tac` (2026-11-28, chưa merge): theo góp ý thầy hướng dẫn (web cơ bản, tập trung app Flutter + AI cục bộ). Đợt 0 sửa lỗi hai thiết bị giành video; Đợt 1 thêm đồng hồ giải lao đồng bộ, thả cảm xúc + mức hiểu bài, làm đẹp app (sáng/tối, AI chạy chữ, công thức toán). Chi tiết `docs/BAO-CAO-DOT-1.md`; kế hoạch Đợt 2 (lời giảng Whisper, "Em chưa hiểu", tóm tắt tự động) ở `docs/plans/dot-2-loi-giang-whisper.md`. Đợt 2 đã làm (ADR 0022). **Đợt 3**: lớp học nhóm 1 gia sư + tối đa 4 học viên (WebRTC mesh, lưới video trên app, ADR 0023), LaTeX trong prompt, web tối giản cho gia sư; eval "Em chưa hiểu" 0,78 < 0,80 (chưa đạt). Chi tiết `docs/BAO-CAO-DOT-3.md`. **Đợt 4** (2026-12-05): kiểm tra nhanh trong lớp (AI soạn câu từ lời giảng, xếp hạng realtime), chụp bài tập (model thị giác cục bộ + gợi ý từng bước), hỏi bằng giọng nói (Whisper + đọc to), học tập trung 25 phút (cây héo khi rời app, +15 XP, migration `AddFocusSessions` chưa áp Neon), thẻ ôn vuốt + Leitner, widget Android "Buổi học tới"; test backend/mobile/web xanh; chưa thử trên điện thoại thật, gợi ý bài tập 7B chậm trên GPU 4 GB (48–200 s). Chi tiết `docs/BAO-CAO-DOT-4.md`. **Đợt 5** (2026-12-05): chế độ demo nhanh chỉ cho stack local (`--fast-hints`: gợi ý bài tập bằng 3B 4–15 s thay vì 7B 35–45 s, cả hai vẫn sai đề lời văn; `--short-focus`: phiên tập trung 60 s, Production bật cờ thì API không khởi động, app ghi nhãn theo `sessionSeconds`), `schema.ts` sinh lại từ OpenAPI, test SignalR lớp nhóm 3–5 người + kiểm tra nhanh 4 học viên, đánh bóng app, chụp 17 màn trên máy ảo; không có migration mới; test xanh toàn bộ (Unit 1909, Integration 1113, mobile 947 + 258 ảnh golden, web 648); chưa thử trên điện thoại thật. Chi tiết `docs/BAO-CAO-DOT-5.md`.

Ghi chú **Đợt 6** (2026-12-05, nhánh `feat/lop-hoc-tuong-tac`): gợi ý bài tập lời văn hai lượt — model lập phương trình, bộ giải C# giải và thế lại kiểm tra, API trả `answerChecked` (ADR 0024); bộ eval 10 bài lời văn lớp 6–9: 7B 6/10 → 10/10, 3B 3/10 → 8/10, đổi lại chậm hơn (7B trung vị 37 s → 64 s). Ô video của mình trong lớp nhóm hiện chữ đầu tên; sửa 7 lỗi nhỏ từ ảnh Đợt 5 (không tìm thấy `&#10;`); APK `GiaSuViet-test.apk` trỏ `http://192.168.1.5:5081`; không có migration mới; test xanh toàn bộ (Unit 1989, Integration 1115, mobile 951 + 260 ảnh golden, web 648); chưa thử trên điện thoại thật. Chi tiết `docs/BAO-CAO-DOT-6.md`.

Ghi chú **Đợt 7** (2026-12-05, nhánh `feat/lop-hoc-tuong-tac`): gợi ý bài tập lời văn thêm lượt **đối chiếu đề** — model viết phép thế số theo từng câu của đề, máy tính chấm, thiếu số liệu thì gửi lại; chỉ qua mới ghi "đã kiểm" (ADR 0025). Bộ eval 15 bài (thêm 5 bài lớp 9): 7B đúng 14/15, 13 nhãn đều đúng, trung vị 81 s; chế độ demo nhanh 3B đúng 10/15, 5 nhãn đều đúng, 14 s (trước sửa 3B có 1 bài sai vẫn "đã kiểm"). **Tạo bài ôn từ buổi này** (`POST /api/ai/session-reviews`, 8 thẻ + 4 câu từ lời giảng Whisper + tóm tắt; eval 7 ca đạt 3/3 ngưỡng; máy ảo 181 s). Kế hoạch gộp main `docs/KE-HOACH-GOP-MAIN.md` (migration đã thử local từ đầu/nâng cấp/quay lại). 24 ảnh máy ảo, sửa hiển thị `x^2` → `x²`. Không có migration mới; test xanh toàn bộ (Unit 2006, Integration 1120, mobile 965 + 268 ảnh golden, web 648); APK theo `192.168.1.5`; chưa thử trên điện thoại thật. Chi tiết `docs/BAO-CAO-DOT-7.md`.

Ghi chú **Đợt 8** (2026-12-06, nhánh `feat/lop-hoc-tuong-tac`): bài ôn — luật "có nghiệm ⇔ Δ ≥ 0" và bảng chuẩn hoá thuật ngữ toán sau Whisper (dùng chung lời giảng/tóm tắt/bài ôn); bài ôn **chạy nền** (202 + tiến trình từng bước + thông báo khi xong); chế độ nhanh 3B cho bài ôn (trung vị 20 s, đủ bộ 8/10 sau bước sửa đầu ra lặp; 7B 120 s, 9/10); seed bền buổi Toán đã xong (lời giảng, tóm tắt, bài ôn mẫu, phiên tập trung); test mobile có timeout và script chống treo; PR nháp #43 để CI chạy (xanh, không merge); kịch bản demo `docs/KICH-BAN-DEMO-HOI-DONG.md`. Không có migration mới; test xanh toàn bộ (Unit 2048, Integration 1125, mobile 973 + 268 ảnh golden, web 648); chưa thử trên điện thoại thật. Chi tiết `docs/BAO-CAO-DOT-8.md`.

Ghi chú **Đợt 9** (2026-12-06, nhánh `feat/lop-hoc-tuong-tac`): kiểm tra toàn bộ — `/security-review` không có lỗ hổng mức cao/trung bình; `/code-review high` + rà trường hợp biên/hiệu năng ra 18 mục (0 nghiêm trọng, 6 trung bình đã sửa, 5 nhỏ đã sửa, 7 nhỏ ghi lại), mỗi lỗi sửa có test; bản `main` trên cloud chỉ GET thử, không lỗi nghiệp vụ nào ảnh hưởng. Không có migration mới; test xanh (Unit 2050, Integration 1130, mobile 975 + 268 ảnh golden, web 648). Chi tiết `docs/KIEM-TRA-TOAN-BO.md`, `docs/BAO-CAO-DOT-9.md`.

Ghi chú **Đợt 10** (2026-12-11 → 12-12, nhánh `feat/lop-hoc-tuong-tac`): sửa đủ 5 lỗi người dùng test ra tối 11/12 (màn đỏ trùng khoá Navigator; lời giảng ảo khi micro im lặng và "Em chưa hiểu" báo lý do; chuông/rung giải lao theo luồng báo thức; công thức LaTeX mọi vị trí; chụp bài chế độ nhanh 3B ~108 s → 5–18,5 s, trung vị ~13,7 s, có tiến trình thật). Rà từng dòng mã chỉ có trên `main`: sửa chat gửi lại tạo tin trùng (**migration mới `AddMessageClientId`, chưa áp Neon**) và mã giảm giá chặn nhầm. App tự nối lại và báo rõ khi rớt mạng. Đánh bóng màn khởi động và trang chủ, có ảnh trước/sau. Nâng 2 gói NuGet có lỗ hổng, dựng lại image demo, build 2 APK theo IP `10.12.95.67`. Test xanh: Unit 2080, Integration 1135, mobile 1021 + 274 ảnh golden, web 648. Chưa thử lại trên điện thoại thật. Chi tiết `docs/BAO-CAO-DOT-10.md`.

Ghi chú **Đợt 11** (2026-12-12, nhánh `feat/lop-hoc-tuong-tac`): làm lại giao diện app theo góp ý "đơn giản, chưa đẹp" — nhận diện **"Vở ô li"** (giấy kẻ ô + lề đỏ, bảng đen ở chế độ tối, chữ viết tay mực tím, xanh bảng + vàng mai, Be Vietnam Pro, thẻ/nút "mép dày", lịch bloc, vé học, thẻ ghi nhớ, con dấu "lời phê" + pháo giấy; ADR 0026). Làm lại mọi màn theo thứ tự hội đồng xem, kể cả phòng học/lớp nhóm/kiểm tra nhanh; web chỉ đồng bộ màu, font, logo. Không đổi logic/API, không có migration mới. Test: mobile 1085/1086 (1 test chat Đợt 10 chập chờn khi máy tải nặng, chạy riêng 3/3 qua) + 328 ảnh golden, màn 360dp chữ 1.3 không tràn, web 650/650, backend không sửa. Ảnh trước/sau 27 màn × sáng/tối + ảnh máy ảo (gia sư); chưa thử trên điện thoại thật. Chi tiết `docs/BAO-CAO-DOT-11.md`.

Ghi chú **Đợt 12** (2026-12-12, nhánh `feat/lop-hoc-tuong-tac`): hoàn thiện giao diện "Vở ô li" theo hai lượt góp ý xem ảnh (ký hiệu toán, đăng nhập, thẻ ôn lật 3D, học tập trung có XP/chuỗi ngày/vườn cây, màu theo môn, chân dung vẽ tay, ô video chưa có hình, lời giảng trực tiếp, hội thoại trợ giảng); chụp máy ảo học viên + gia sư sáng/tối; soát màn sửa thêm thanh trạng thái, ngày mẫu (đặt lịch, đánh giá, sổ ví), XP tập trung, danh sách số trong câu trả lời AI, sảnh lớp nhóm, thanh mức hiểu bài. `chat_thread_controller_test` hết chập chờn. Không có migration mới; test xanh (Unit 2092, Integration 1137, AiEval 37, mobile 1125 + 332 ảnh golden, web 650); chưa thử trên điện thoại thật. Chi tiết `docs/BAO-CAO-DOT-12.md`.

Ghi chú **Đợt 13** (2026-12-13, nhánh `feat/lop-hoc-tuong-tac`):

- **Kịch bản demo tự động:** `integration_test` chạy kịch bản hội đồng 12 bước trên máy ảo bằng một lệnh (`mobile/scripts/demo-e2e.sh`), **xanh toàn bộ**. Tìm ra và sửa 4 lỗi thật: WebView thanh toán trên máy ảo, WebView với APK trỏ IP LAN, icon là logo Flutter, màn đỏ khi thêm chữ lên bảng trắng. Mỗi lỗi có test.
- **Bản release thử LAN** (`build-lan-release-apk.sh`, package `.lan`): chạy trên máy ảo, không có lỗi chỉ xảy ra ở release. APK arm64 giảm 109,7 → 19,6 MB nhờ tách ABI, R8 và nén thư viện native.
- **Tài liệu:**
  - bản nháp cuốn báo cáo 5 chương và slide bảo vệ ở `docs/bao-cao-do-an/`;
  - quét bí mật lịch sử git: an toàn để public;
  - quy trình khi GitHub Actions hết phút.
- Không có migration mới.
- **Test xanh trên máy:** Unit 2092, Integration 1137, AiEval 37, mobile 1143 + 332 ảnh golden, web 650.
- CI bị GitHub chặn vì thanh toán.
- Chưa thử trên điện thoại thật.

Chi tiết ở `docs/BAO-CAO-DOT-13.md`.

Ghi chú **Đợt 14** (2026-12-13, nhánh `feat/lop-hoc-tuong-tac`, ổn định trước bảo vệ, không thêm tính năng):

- **Độ phủ test mobile:** nhóm tệp Đợt 10–13 tăng 89,9% → 91,2%, toàn bộ `lib` 89,5% → 90,2%. Đã sửa 1 lỗi thật: chuông giải lao hẹn giờ im lặng khi app ở nền. Có test, đỏ trên mã cũ.
- **Web:** soát nhận diện Vở ô li, sửa lời nhắn viết tay về mực tím.
- **Báo cáo đồ án:** đọc lại như giảng viên chấm, sửa 9 chỗ. Việc nhóm tự bổ sung ở `docs/bao-cao-do-an/CAN-NHOM-BO-SUNG.md`.
- **Dọn mã:** không có gì phải dọn.
- **Hiệu năng:** mở app nguội bản release trung vị ≈ 1,38 s trên máy ảo. Giật khung chưa đo được vì máy dev hết RAM; công cụ đã sẵn ở `docs/HIEU-NANG-APP.md`.
- Không có migration mới.
- **Test:** mobile 1173, web 651. Backend không sửa nên không chạy lại.
- Chưa thử trên điện thoại thật.

Chi tiết ở `docs/BAO-CAO-DOT-14.md`.

Ghi chú **Đợt 15** (2026-12-14, nhánh `feat/lop-hoc-tuong-tac`):

- **Cuốn báo cáo Word** theo mẫu HUTECH xuất bằng `docs/bao-cao-do-an/xuat-word/` ra `C:\DoAn\BaoCao-GiaSuViet.docx` (chỗ nhóm tự điền tô vàng `[CẦN ĐIỀN]`).
- **Lời giảng Whisper:** câu mồi thuật ngữ theo môn, lọc Silero VAD, large-v3-turbo khi không `--fast` (ADR 0027).
  - WER trên 20 câu giọng thật (FLEURS) **58,8% → 7,1%**.
  - Sửa lỗi ngưỡng im lặng Đợt 10 bỏ nhầm giọng nói nhỏ.
  - Đánh đổi: turbo ~15 s mỗi khúc 15 s; base ~1–2 s.
  - Chưa đo trên lời giảng toán thật.
- **Lớp nhóm:** ô người tắt camera hiện chân dung + "Chưa bật camera" nhờ tín hiệu `media`, không còn khung đen.
- Không có migration mới.
- **Test xanh:** Unit 2118, Integration 1137, AiEval 49, mobile 1176 + 332 ảnh golden.
- Chưa thử trên điện thoại thật.

Chi tiết ở `docs/BAO-CAO-DOT-15.md`.

Ghi chú **Đợt 16** (2026-12-19, nhánh `feat/lop-hoc-tuong-tac`):

- `--fast` không còn ép Whisper về base; demo dùng large-v3-turbo, chỉ `--fast-speech` dùng base.
- **Logo mới** (vở mở + bóng nói trợ giảng AI, chọn 1 trong 3 phương án ở `docs/brand/logo-options.html`): icon Android adaptive + monochrome, màn khởi động, favicon/logo web, widget.
- **Hiệu ứng** (flutter_animate, lottie, confetti, animations): chuyển màn, thẻ so le, shimmer, số đếm chạy, pháo giấy (quiz, tập trung, lên cấp, top 3), cây đung đưa; tắt khi giảm chuyển động. Khởi động nguội trung vị 1246 → 1210 ms.
- **Khách vào lớp bằng mã QR** (web `/khach/:code`, không tài khoản, chỉ xem/thả cảm xúc/trả lời kiểm tra nhanh, giới hạn thời gian + số khách, test bảo mật; ADR 0028) và **kiểm tra nhanh kiểu Kahoot** cho cả khách trên web. Sửa 1 lỗi thật: ảnh chụp kiểm tra nhanh cũ làm bài đã dừng chạy lại (web + app).
- `demo-local.sh --lan` mở cả web cho khách quét QR; kịch bản demo có mục 3b.
- Không có migration mới. Test xanh: Unit 2133, Integration 1143, AiEval 49, mobile 1201 + 334 ảnh golden, web 671.
- Chưa thử trên điện thoại thật.

Chi tiết ở `docs/BAO-CAO-DOT-16.md`.

Ghi chú **Đợt 17** (2026-12-19, nhánh `feat/lop-hoc-tuong-tac`, hoàn thiện để bảo vệ):

- **Demo chắc chắn:** `infra/scripts/demo-preflight.sh` kiểm Docker, cổng, tường lửa, IP LAN, model Ollama + Whisper large-v3-turbo rồi làm nóng AI; `--reset` cho lớp 1-1 và lớp nhóm bắt đầu sau 5 phút; 14 gia sư có ảnh đại diện.
- **Rà giao diện app:** tour chụp 47 màn × sáng/tối trên máy ảo, hướng dẫn nhanh 3 trang lần đầu mở app, rung nhẹ nút quan trọng, sửa lỗi tìm được.
- **Tương tác cho hội đồng:** hỏi đáp ẩn danh kiểu Slido, bình chọn nhanh, màn trình chiếu `/trinh-chieu/<mã>`, ký hiệu toán trên bảng trắng, hiệu ứng mở khoá huy hiệu + chuỗi ngày học. Khách **chưa** xem được bảng trắng.
- **Web:** biểu đồ dòng tiền 30 ngày ở trang quản trị, hiệu ứng chuyển trang/xuất hiện so le; sửa lỗi CORS làm trang khách không nối được hub (có từ Đợt 16).
- **Migration mới `AddGuestInvites`** (lời mời khách lưu CSDL, nạp lại khi API khởi động), **chưa áp Neon**.
- APK `GiaSuViet-test.apk` theo IP `192.168.1.8` + `GiaSuViet-emulator.apk`; báo cáo xuất `C:\DoAn\BaoCao-GiaSuViet-v2.docx`.
- **Test xanh:** Unit 2159, Integration 1147, AiEval 49, mobile 1226 + 350 ảnh golden, web 690.
- Chưa thử trên điện thoại thật.

Chi tiết ở `docs/BAO-CAO-DOT-17.md`.

Ghi chú **Đợt 18** (2026-12-19, nhánh `feat/lop-hoc-tuong-tac`, chốt bản bảo vệ, không thêm tính năng):

- **Dọn ổ C:** còn trống 2,5 GB → 93 GB. Nén đĩa ảo Docker 115 → 26,6 GB. Không xoá volume demo, model Ollama hay model Whisper.
- **Rà lỗi so với `main`:**
  - `/security-review`: không có lỗ hổng mức cao/trung bình;
  - `/code-review high`: 3 lỗi API khách, đã sửa 2, kèm sửa ghi chú lộ tên học viên — khách của lời mời cũ/hết hạn vẫn nhận sự kiện lớp, quét lại QR chiếm thêm chỗ, bảng xếp hạng cho khách lộ id và họ tên;
  - còn 1 mục nhỏ ghi lại: vé máy chiếu.
- **Kịch bản demo tự động** thêm hỏi đáp ẩn danh, vào lớp 1-1 bắt buộc. **3/3 lần liên tiếp sau `--reset` đều qua.**
- **6 video dự phòng** ở `C:\DoAn\demo-du-phong\`, không quay màn đăng nhập. Khi quay tìm ra 1 lỗi seed thật: reset sau khoảng 22:00 mất buổi 1-1. Đã sửa, có test.
- **Seed:** 48 đánh giá (đủ Toán/Lý/Hoá/Anh/Văn), 42 buổi đã học, bài ôn buổi Hoá + IELTS.
- **Tài liệu:** `KE-HOACH-GOP-MAIN.md` mục 8 (5 migration chờ áp Neon, trình tự sau 1/1/2027; không gộp, không deploy); slide có 10 câu hỏi tính năng mới.
- Bảng trắng cho khách: không làm.
- Không có migration mới.
- **Test xanh:** Unit 2175, Integration 1148, AiEval 49, mobile 1226, web 692.
- Chưa thử trên điện thoại thật.

Chi tiết ở `docs/BAO-CAO-DOT-18.md`.

Ghi chú **Đợt 19** (2026-12-20, nhánh `feat/lop-hoc-tuong-tac`): **video giới thiệu** 10,01 phút, 1080p, lời đọc tiếng Việt (edge-tts) + phụ đề + bản không lời, ở `C:\DoAn\video-gioi-thieu\` (không vào git). Quay tự động trên máy ảo (gRPC, hai màn gia sư | học viên), dựng bằng ffmpeg. Đoạn chờ AI dài bị cắt nhưng ghi đúng thời gian thật. Khi quay tìm ra và sửa 4 lỗi thật (seed qua nửa đêm, vé máy chiếu, chân dung buổi 1-1, thông báo bài ôn che nút + widget cắt dòng), có test. Thêm `AI:LiveQuiz:FastDemo` (`--fast-quiz`, kiểm tra nhanh bằng 3B), mặc định vẫn 7B. Không có migration mới. Test xanh: Unit 2190, Integration 1151, AiEval 49, mobile 1235. Chi tiết `docs/BAO-CAO-DOT-19.md`.

Ghi chú **Đợt 20** (2026-12-20, nhánh `feat/lop-hoc-tuong-tac`, không thêm tính năng):

- **Câu quiz bị cụt:** thêm bước kiểm từng câu quiz sinh ra. Câu bị cụt, trùng, thừa nhãn hoặc thiếu đáp án đúng đều bị chặn; câu về phương trình bậc hai thì máy tự tính Δ để đối chiếu. Câu lỗi được sinh lại tối đa 2 lần, sau 3 lần thì gom các câu đạt. Dùng prompt `quiz` v4 (ADR 0029). Đo trên 3B với 20 lần soạn: câu lỗi **14/54 → 0/57**.
- **Chụp bài:** đo 5 bài của kịch bản demo và 1 ảnh mới. Chọn **bài hình chữ nhật** cho buổi bảo vệ: với 3B ra "đã kiểm" 4/4 lần, mỗi lần 10–12 s. Đã ghi vào `KICH-BAN-DEMO-HOI-DONG.md`, mục 5.
- **Ảnh cho slide:** 12 ảnh ở `C:\DoAn\anh-cho-slide\`.
- **Báo cáo:** xuất lại `C:\DoAn\BaoCao-GiaSuViet-v2.docx`.
- Không có migration mới.
- **Test xanh:** Unit 2236, Integration 1151, AiEval 49, mobile 1235, web 694.
- **Diễn tập demo tự động:** 2/2 lần sau `--reset` đều qua.
- Chưa thử trên điện thoại thật.

Chi tiết ở `docs/BAO-CAO-DOT-20.md`.

Ghi chú **Đợt 21** (2026-12-20, nhánh `feat/lop-hoc-tuong-tac`, sửa video giới thiệu):

- **Phụ đề:** chỉ còn một lớp đốt vào hình, tối đa 2 dòng, nằm dưới khung máy. `.srt` đổi tên, để riêng ở `phu-de-rieng\`, mp4 không có luồng phụ đề.
- **Hiệu ứng:** bỏ tô vàng. Thay bằng chấm chạm có gợn sóng và viền mảnh; khung hình đứng yên (đã thử phóng 115%, bỏ theo góp ý).
- **Đối chiếu tính năng** ở `docs/video/DOI-CHIEU.md`:
  - quay thêm 03b (Chậm lại, Giơ tay, ký hiệu toán) và 09b (web quản trị);
  - quay lại cảnh 04 bằng quiz 7B, không còn câu cụt;
  - quay lại cảnh 08 bằng bài hình chữ nhật, ra nhãn "đã kiểm"; đủ 24/24 mục.
- **Gốc lỗi quiz cụt:** Whisper chép "≥ không" → chuẩn hoá thành "≥ 0", bộ kiểm chặn, tự sửa "khi nào?", có test.
- **Giọng:** giữ giọng cũ (10 tệp giọng thử ở `C:\DoAn\video-gioi-thieu\giong-thu\` chỉ để tham khảo).
- **Hiển thị phép nhân:** `*` giữa hai vế hiện thành `×` trong gợi ý và câu trả lời AI (app + web), có test.
- Video dài **10,84 phút**.
- Không có migration mới.
- **Test xanh:** Unit 2247, Integration 1151, AiEval 49, mobile 1238, web 696. Báo cáo Word v2 xuất lại với số test mới.

Chi tiết ở `docs/BAO-CAO-DOT-21.md`.

Ghi chú **Deploy cloud 21/12/2026** (deploy tay): đã gộp PR #43 vào `main` (`9542881`), áp 5 migration lên Neon (31), deploy Render + Cloudflare Pages, smoke test cloud 14/14, APK `C:\DoAn\GiaSuViet-cloud.apk`. Whisper và Ollama chỉ chạy bản local; cloud dùng Gemini. Chưa thử trên điện thoại thật, chưa trả tiền thử VNPay. Chi tiết ở `docs/BAO-CAO-DEPLOY-2112.md`.

Ghi chú **Nhắc treo máy** (2026-12-25, nhánh `feat/lop-hoc-tuong-tac`, [ADR 0030](adr/0030-nhac-hoc-vien-treo-may.md)):

- Gia sư đặt số phút (1–60) cho từng mục: không có mặt trước camera, không chạm màn hình; thêm công tắc báo khi học viên rời app quá 10 giây. Học viên được nhắc trước, quá ngưỡng thì gia sư nhận cảnh báo; có bảng xem từng học viên. Mặc định tắt, không đếm khi giải lao.
- Nhận diện khuôn mặt bằng ML Kit ngay trên máy học viên, không gửi ảnh. Trạng thái trong bộ nhớ phòng, không có migration mới.
- **Test xanh:** Unit 2295, Integration 1157, mobile 1262. AiEval và web không đổi nên không chạy lại.
- **Chưa làm:** trang web chưa có tính năng này. **Chưa thử** nhận diện khuôn mặt với camera thật.
