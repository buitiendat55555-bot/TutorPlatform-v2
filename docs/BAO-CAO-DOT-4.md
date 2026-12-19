# Báo cáo Đợt 4 — Tính năng tương tác trên app + AI cục bộ

Ngày 2026-12-04 → 2026-12-05 · nhánh `feat/lop-hoc-tuong-tac` (chỉ push nhánh; **không** merge `main`, không chạy Deploy, không đụng Render/Cloudflare/Neon, không chạy migration lên Neon, không đọc/in/commit secret).
Theo góp ý thầy hướng dẫn: web giữ cơ bản, tập trung app Flutter + AI chạy cục bộ, tính năng tương tác có cá tính, giao diện theo `ui-design-system` (sáng/tối, rung phản hồi, ảnh golden cho màn mới).

## 1. Tóm tắt nhanh
| # | Việc | Trạng thái | Commit |
|---|---|---|---|
| A | Chuẩn bị thử thật: `demo-local.sh --start-in <phút> --lan`, bật Whisper + 7B cho stack local, checklist thử trên điện thoại | ☑ | `3fc3354`, `b3f4995` |
| B1 | **Kiểm tra nhanh trong lớp**: AI soạn 3 câu từ lời giảng 10 phút gần nhất, học viên trả lời trên app, chấm + xếp hạng realtime, pháo hoa | ☑ code + test; ☐ thử 2 điện thoại thật | `dd574f5` (backend) `f5e14cd` (app) |
| B2 | **Chụp bài tập**: model thị giác cục bộ đọc đề → sửa đề → gợi ý từng bước → đáp án sau cùng | ☑ code + test + đo thật trên máy dev | `3dbfa51` (backend/AI) `65f6fcd` (app) |
| B3 | **Hỏi bằng giọng nói**: giữ nút nói, Whisper cục bộ chép lời, trả lời chữ + đọc to từng câu | ☑ code + test; ☐ nghe thử trên điện thoại thật | `d23e1a6` |
| B4 | **Học tập trung 25 phút**: cây lớn dần, rời app quá 10 giây thì héo, khu vườn, +15 XP (≤ 4 phiên/ngày) | ☑ backend + app + test | `7ad237f` (API) `1e5e322` (app) |
| B5a | **Thẻ ôn vuốt + lặp lại ngắt quãng** (Leitner, rung) | ☑ | `49f5208` |
| B5b | **Widget màn hình chính "Buổi học tới"** (Android) | ☑ code + test + build APK; ☐ chưa chụp trên máy ảo | `40784ba` |
| — | Chạy lại toàn bộ test, build lại 2 APK | ☑ (mục 3) | — |

## 2. Chi tiết từng tính năng

### B1. Kiểm tra nhanh trong lớp
- **Gia sư**: phòng học → menu *Công cụ lớp* → *Kiểm tra nhanh*. AI (7B cục bộ) soạn 3 câu trắc nghiệm từ lời giảng 10 phút gần nhất (chưa ghi lời giảng thì dùng tài liệu/bảng trắng), dùng chung prompt + schema + validator với quiz học liệu. Gia sư thấy đáp án và số bạn đã trả lời, dừng sớm được.
- **Học viên**: lớp phủ câu hỏi hiện qua hub (`LiveQuizStarted`), chọn A–D (rung), xem đáp án + giải thích khi hết giờ, bảng xếp hạng realtime; người đứng đầu có pháo hoa (tắt khi bật giảm chuyển động).
- Lịch câu hỏi tính từ `startsAt` + bù lệch đồng hồ `serverNow` (không cần hẹn giờ ở server); vào muộn nạp lại bằng `GetLiveQuiz`. Đáp án chỉ lộ khi câu đã đóng.
- Ảnh: `docs/screenshots/dot-4-kiem-tra-nhanh/` (10 ảnh sáng/tối).
- **Lỗi của chính đợt này đã sửa**: commit `dd574f5` quên thêm endpoint live-quiz vào test kiểm kê OpenAPI ⇒ test đó đỏ cho tới commit B2 (`3dbfa51`) bổ sung. Nhánh không có commit nào khác bị ảnh hưởng.

### B2. Chụp bài tập
- Trợ giảng → *Chụp bài tập* (`/tro-giang/chup-bai`): chụp hoặc chọn ảnh → `qwen2.5vl:3b` (Ollama, cục bộ) chép đề sang chữ + LaTeX → học viên sửa đề nếu đọc sai → 7B soạn gợi ý từng bước dạng JSON → mở dần từng gợi ý, **đáp án chỉ mở sau khi đã xem hết gợi ý**.
- Máy chủ chưa có model thị giác ⇒ app cho **gõ đề** thay vì chụp (không chặn người dùng).
- Lỗi chung lộ ra khi đo thật và đã sửa: model trả JSON có `\frac` chưa thoát (`JsonLatexRepair`); 7B lặp tới trần 3072 token (`MaxOutputTokens` 1200 cho gợi ý); bỏ sót yêu cầu của đề (prompt bắt liệt kê đủ yêu cầu).
- **Đo thật trên máy dev (GPU 4 GB)**: đọc ảnh 18–29 s (lần lạnh 22,6 s); gợi ý 63,2 s / 47,9 s / 200,0 s ở 3 lần đo cuối (cả 3 đều đúng). Chậm vì 7B không vừa VRAM 4 GB — xem quyết định 2 ở mục 5.
- Ảnh: `docs/screenshots/dot-4-chup-bai-tap/` (12 ảnh). Hợp đồng API: `docs/ai-contract.md` §11.

### B3. Hỏi bằng giọng nói
- Trợ giảng → *Hỏi bằng giọng nói*: **giữ nút để nói, thả để gửi, kéo ra ngoài để huỷ**; Whisper trên máy chủ của lớp chép lời (không gửi ra ngoài); câu trả lời hiện dần và **được đọc to từng câu ngay khi câu đó viết xong** bằng giọng vi-VN của điện thoại (`flutter_tts`).
- Công thức toán được đọc thành lời (bảng phát âm nằm trong ARB, ví dụ `\frac{a}{b}` ⇒ "a phần b"); markdown và số trích dẫn bị bỏ khi đọc.
- Tắt/bật đọc to, *Đọc lại*, nói chen để dừng câu trả lời đang chạy; máy không có giọng tiếng Việt ⇒ báo rõ và chỉ hiện chữ.
- Ảnh: `docs/screenshots/dot-4-hoi-bang-giong/` (10 ảnh).

### B4. Học tập trung 25 phút
- Học viên: Trợ giảng → *Học tập trung* (`/tap-trung`). Bấm bắt đầu ⇒ vòng đếm 25 phút, cây vẽ bằng `CustomPainter` lớn dần (mầm → lá → tán → hoa khi xong). Màn hình được giữ sáng suốt phiên.
- **Rời app quá 10 giây** (về màn chính, khoá máy, mở app khác) ⇒ cây héo, rung mạnh, báo "Bạn rời ứng dụng N giây…". Kéo thanh thông báo hay hộp thoại hệ thống (`inactive`) không tính. Bỏ cuộc phải xác nhận.
- **Máy chủ giữ giờ**: `POST /api/focus/sessions` ghi giờ bắt đầu; `complete` chỉ nhận khi đủ 25 phút (dung sai 5 s) và trong 30 phút sau khi đủ giờ; quá hạn ⇒ phiên tự héo. +15 XP, tối đa 4 phiên tính XP/ngày (giờ VN), một người chỉ một phiên đang chạy (unique index). App bị tắt giữa chừng ⇒ lần mở sau phiên cũ héo.
- **Khu vườn**: 12 phiên gần nhất (cây lớn / cây héo), số phiên hôm nay, tổng phút, XP từ tập trung. Nhãn XP "Hoàn thành phiên tập trung" có ở app và web.
- Lỗi thật đã sửa khi viết test: lệnh "quá hạn ⇒ héo" nằm trong giao dịch nên bị rollback cùng kết quả lỗi ⇒ tách ra ghi ngoài giao dịch.
- Migration mới: `AddFocusSessions` (bảng `focus_sessions`). Stack local tự áp khi khởi động; **chưa áp lên Neon** (đúng yêu cầu).
- Ảnh: `docs/screenshots/dot-4-tap-trung/` (10 ảnh: màn đầu có vườn, đang lớn, gần xong, xong +XP, héo).

### B5a. Thẻ ôn vuốt + lặp lại ngắt quãng
- Mở một bộ thẻ trong Trợ giảng → Ôn tập: **vuốt phải = Đã nhớ, vuốt trái = Chưa nhớ**, chạm để lật. Dấu "Nhớ rồi / Ôn lại" hiện dần khi kéo; rung nhẹ khi qua ngưỡng và khi chốt; chưa qua ngưỡng thì thẻ bật về. Hai nút dưới đáy vẫn giữ (cho trình đọc màn hình). Giảm chuyển động ⇒ thẻ không bay, lật bằng cross-fade.
- **Leitner 6 hộp** (ôn lại sau 0/1/3/7/16/35 ngày, tính theo ngày): chỉ đưa ra thẻ đến hạn, thẻ chưa nhớ lên trước; vạch "mức nhớ" trên góc thẻ. Hết thẻ đến hạn ⇒ "Lần ôn tới: sau 3 ngày (08/12)" + nút *Ôn tất cả*. Tổng kết có *Ôn lại N thẻ chưa nhớ*.
- Ảnh: `docs/screenshots/dot-4-the-on-tap/` (10 ảnh).

### B5b. Widget màn hình chính "Buổi học tới"
- Thêm widget: nhấn giữ màn hình chính → Widget → *Gia Sư Việt* → "Buổi học tới". Hiện **môn · tên gia sư/học viên** và giờ VN ("Hôm nay · 19:00", "Ngày mai · 07:30", "Thứ Năm 10/01 · 19:00", "Đang diễn ra · đến 11:00"); chạm ⇒ mở *Lịch học* (học viên) hoặc *Lịch dạy* (gia sư).
- App đồng bộ widget khi mở app, quay lại app, đổi tài khoản/vai trò và khi có thông báo mới. Lỗi mạng ⇒ giữ nội dung cũ; buổi đã qua mà chưa mở app ⇒ widget tự đổi sang "Buổi học đã qua — mở app để cập nhật".
- Native: `NextSessionWidgetProvider.kt` + layout `RemoteViews`, màu sáng/tối theo token (`values`, `values-night`). Thư viện `home_widget ^0.10.0` (đã tra tài liệu qua context7).

## 3. Kết quả kiểm thử (chạy thật, 2026-12-05)
| Phần | Lệnh | Kết quả |
|---|---|---|
| Backend (trong Docker) | `bash backend/scripts/test-in-docker.sh` | AiEval **28/28**, Unit **1888/1888**, Integration **1107/1107** |
| Mobile | `flutter analyze` | **No issues found** |
| Mobile | `flutter test` | **940 passed**, 28 skipped (ảnh golden gắn tag `screenshots`, chạy riêng) |
| Mobile — ảnh golden mới | `flutter test --run-skipped --tags screenshots <file>` | 52 ảnh mới của Đợt 4 (B1 10, B2 12, B3 10, B4 10, B5a 10) — đã tự soi và sửa: lá cây héo chĩa ngược, "+15 XP" lệch trái, mầm ở màn đầu quá nhỏ, dòng gợi ý vuốt tràn trên màn hẹp |
| Web | `npm run lint`, `npm run test` | lint sạch; **648/648** (58 file) |
| APK điện thoại (LAN) | `flutter build apk --debug --dart-define=API_BASE_URL=http://192.168.1.11:5081` | ☑ `C:\DoAn\GiaSuViet-test.apk` |
| APK máy ảo | `flutter build apk --debug --dart-define=API_BASE_URL=http://10.0.2.2:5081` | ☑ `C:\DoAn\GiaSuViet-emulator.apk` |

Test mới của đợt: B4 — 8 unit domain + 11 integration (backend), 14 test app; B5a — 10 test; B5b — 8 test; B1–B3 xem mục 2 (9+5, 10, 24).

**Chưa làm được (ghi trung thực)**
- Widget màn hình chính **chưa chụp trên máy ảo**: máy dev không có `adb` trong PATH. Phần Dart có test; phần Kotlin mới được kiểm bằng việc build APK thành công.
- Giọng đọc tiếng Việt (B3) chưa nghe thử trên điện thoại thật; máy ảo thường không có sẵn giọng vi-VN (app sẽ báo và chỉ hiện chữ).
- B1 chưa thử với 2 điện thoại thật cùng lớp.
- Không đo lại độ trễ B3 trên điện thoại (màn có đo thời gian nói/chép/chữ đầu, xem khi thử thật).
- `web/src/api/generated/schema.ts` chỉ được **sửa tay** thêm `FocusCompleted` vào `XpKind` (chưa chạy `npm run gen:api` vì cần API đang chạy); các endpoint `/api/focus` chưa có trong schema web (web không dùng). Chạy `npm run gen:api` khi bật API để đồng bộ.

## 4. Cách thử
Chuẩn bị máy chủ và điện thoại theo **`docs/CHECKLIST-THU-THAT.md`** (mở cổng 5081, `infra/scripts/demo-local.sh --start-in 16 --lan`, cài `C:\DoAn\GiaSuViet-test.apk`; IP laptop đổi thì build lại APK theo mục 4 của checklist).

| Tính năng | Tài khoản | Đường đi trong app | Kết quả mong đợi |
|---|---|---|---|
| Kiểm tra nhanh | gia sư + học viên cùng buổi | Phòng học → *Công cụ lớp* → *Kiểm tra nhanh* | Học viên thấy lớp phủ 3 câu, bảng xếp hạng cập nhật ngay |
| Chụp bài tập | học viên | Trợ giảng → *Chụp bài tập* | Đề được chép lại (sửa được), gợi ý mở dần, đáp án sau cùng. Cần `ollama pull qwen2.5vl:3b` trên máy chủ |
| Hỏi bằng giọng nói | học viên | Trợ giảng → *Hỏi bằng giọng nói* | Giữ nút nói, thả ra ⇒ chữ hiện + đọc to từng câu |
| Học tập trung | học viên | Trợ giảng → *Học tập trung* | Về màn chính > 10 s rồi quay lại ⇒ cây héo; đủ 25 phút ⇒ +15 XP, cây vào vườn |
| Thẻ ôn vuốt | học viên | Trợ giảng → Ôn tập → mở một bộ thẻ (hoặc tạo bộ thẻ mới) | Vuốt phải/trái có rung; mở lại cùng ngày chỉ còn thẻ chưa nhớ |
| Widget | học viên hoặc gia sư có buổi đã xác nhận | Nhấn giữ màn hình chính → Widget → Gia Sư Việt | Thấy buổi gần nhất; chạm mở lịch |

Mẹo thử nhanh học tập trung khi demo: không có cờ rút ngắn 25 phút (cố ý, để XP không bị lạm dụng) — muốn xem màn "xong" thì xem ảnh `docs/screenshots/dot-4-tap-trung/xong-*.png` hoặc để điện thoại chạy đủ 25 phút.

## 5. Quyết định đã chọn phương án an toàn (anh/chị cần xem lại)
1. **Chụp bài tập không OCR trên điện thoại** — model thị giác chạy trên máy chủ của lớp (cục bộ, không ra Internet). Máy chủ thiếu model ⇒ gõ đề.
2. **Gợi ý bài tập dùng 7B dù chậm trên GPU 4 GB** (48–200 s). Nếu cần demo nhanh: chuyển gợi ý sang 3B (nhanh hơn nhiều nhưng dễ sai bước hơn) hoặc demo trên máy GPU ≥ 8 GB. *Cần anh/chị chọn.*
3. **Speech-to-text dùng Whisper trên máy chủ**, không dùng nhận giọng của Android (thường cần mạng Google ⇒ trái tiêu chí "chạy offline, không gửi dữ liệu ra ngoài"). Đọc to dùng giọng có sẵn của điện thoại (không gửi gì đi). Chế độ mặc định khi hỏi bằng giọng là *Giải thích*.
4. **Học tập trung: máy chủ giữ giờ + giới hạn 4 phiên XP/ngày**, chỉ học viên; rời app > 10 s là héo (khoá màn hình cũng tính — vì vậy app giữ màn hình sáng suốt phiên). Không có chế độ rút ngắn cho demo. *Nếu muốn nới (ví dụ 30 s, hoặc cho gia sư dùng) thì báo em.*
5. **Tiến độ thẻ ôn lưu trên máy** (theo người dùng + bộ thẻ, trong `flutter_secure_storage`), không lên máy chủ ⇒ không cần migration, chạy offline; đổi máy thì mất tiến độ. *Muốn đồng bộ nhiều máy/web thì cần thêm bảng + API.*
6. **Widget màn hình chính hiện tên người kia** (môn · tên gia sư/học viên) — ai cầm máy cũng thấy. Đăng xuất hoặc vai trò quản trị ⇒ widget chỉ nhắc đăng nhập. Chỉ làm Android (iOS cần Xcode + App Group). *Nếu muốn ẩn tên, chỉ hiện môn + giờ thì báo em.*
7. **Migration `AddFocusSessions` chưa áp lên Neon** (đúng lệnh "không chạy migration lên Neon"). Trước khi deploy lại bản cloud cần chạy `infra/scripts/neon-migrate.sh` — thao tác của anh/chị.

## 6. Việc tiếp theo đề xuất
- Thử thật trên 2 điện thoại theo checklist (đặc biệt B1, B3, widget) và chụp ảnh widget trên máy thật.
- Chọn phương án cho gợi ý bài tập (quyết định 2).
- `npm run gen:api` khi bật API để đồng bộ schema web.
