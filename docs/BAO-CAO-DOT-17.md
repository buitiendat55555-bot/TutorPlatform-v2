# Báo cáo Đợt 17: hoàn thiện để bảo vệ

Ngày 2026-12-19, nhánh `feat/lop-hoc-tuong-tac`. Thứ tự làm theo ưu tiên của yêu cầu: 5 → 1 → 3a, 3c → 6 → 7 → phần còn lại. Mỗi phần một commit riêng, đã đẩy lên nhánh. Không đụng `main`, Neon, Render, Cloudflare.

## Tóm tắt

| # | Việc | Kết quả | Commit |
|---|---|---|---|
| 5 | Demo chắc chắn | ☑ `infra/scripts/demo-preflight.sh` kiểm Docker, cổng 5081/5174, tường lửa, IP LAN, Ollama + model, Whisper large-v3-turbo, rồi làm nóng AI (1 gợi ý bài tập + 1 lần chép lời). `--reset` mặc định cho lớp 1-1 và lớp nhóm bắt đầu sau 5 phút. 14 gia sư có ảnh đại diện vẽ tay | `aec8df2` |
| 1 | Rà giao diện app | ☑ Tour chụp 47 màn × sáng/tối trên máy ảo (94 ảnh), hướng dẫn nhanh 3 trang lần đầu mở app, rung nhẹ ở nút quan trọng, sửa lỗi tìm được | `e11442a`, `b946bbb`, `d95ad41` |
| 4 | Lời mời khách lưu CSDL | ☑ Migration `AddGuestInvites`, nạp lại khi API khởi động; đã ghi vào danh sách migration chờ áp Neon | `7ffa963`, `c1d7e95` |
| 3a | Hỏi đáp ẩn danh kiểu Slido | ☑ Học viên (app) + khách (web) hỏi, thả tim; gia sư đánh dấu đã trả lời/ẩn | `6905e46`, `3b3dbce` |
| 3c | Màn trình chiếu `/trinh-chieu/<mã>` | ☑ QR + mã cỡ lớn, bảng xếp hạng hoặc kết quả bình chọn, câu hỏi nổi bật | `6905e46`, `0763994` |
| 6 | APK + ảnh | ☑ `C:\DoAn\GiaSuViet-test.apk` (API `http://192.168.1.8:5081`), `C:\DoAn\GiaSuViet-emulator.apk` (`10.0.2.2:5081`); ảnh sáng/tối ở `docs/screenshots/dot-17/` | (không commit APK) |
| 2 | Web | ☑ Biểu đồ dòng tiền 30 ngày ở trang quản trị; hiệu ứng chuyển trang + xuất hiện so le, tôn trọng giảm chuyển động. Phong cách Vở ô li + logo mới đã đồng bộ từ Đợt 16 | `0e67efb`, `369f5e1` |
| 3b | Bình chọn nhanh | ☑ Gia sư mở trên app, học viên + khách chọn, biểu đồ cập nhật trực tiếp kể cả trên máy chiếu | `8fbc35a` |
| 3d | Bảng trắng | ◐ Thêm công cụ chèn ký hiệu toán (`x^2` → `x²`). **Khách chưa xem được bảng trắng** | `9431adc` |
| 3e | Huy hiệu + chuỗi ngày | ☑ Hộp chúc mừng huy hiệu mới, ngọn lửa chuỗi ngày lên mốc | `e92a156` |
| 7 | Báo cáo + slide | ☑ Chương 1, 3, 4, 5 và `SLIDE-BAO-VE.md` cập nhật; xuất `C:\DoAn\BaoCao-GiaSuViet-v2.docx` (không đụng bản nhóm đang điền) | commit docs |
| 8 | Chạy lại toàn bộ test + báo cáo này | ☑ Xem mục Kiểm thử | commit docs |

- **Migration mới: `20261219081228_AddGuestInvites`** (bảng `guest_invites`, `guest_invite_guests`). Chưa áp Neon; đã ghi ở `docs/KE-HOACH-GOP-MAIN.md`.
- Không có ADR mới; quyết định khách/máy chiếu nằm trong ADR 0028 (đã bổ sung phần lưu CSDL).

## 1. Rà giao diện app

- `mobile/integration_test/screenshot_tour_test.dart` + `scripts/screenshot-tour.sh` đi qua app thật trên máy ảo (khách, học viên, gia sư), chụp bằng `adb screencap`, hai lượt sáng/tối. Ảnh trước khi soát ở `docs/screenshots/dot-17/may-ao-truoc/`, sau khi sửa ở `docs/screenshots/dot-17/may-ao/` (94 ảnh).
- Soát theo checklist ui-ux-pro-max (khoảng cách, cỡ chữ, tương phản, chữ bị cắt, ô trống, trạng thái rỗng/lỗi/đang tải) và sửa:
  - trạng thái rỗng của chat viết theo vai trò;
  - màn tìm gia sư bằng AI có câu gợi ý mẫu;
  - email dài không gãy giữa tên miền;
  - chú thích hộp ký hiệu toán bị cắt chữ.
- Trạng thái rỗng đã có hình minh hoạ "vẽ bên lề vở" từ Đợt 11; lần này soát lại trên ảnh máy ảo.
- Hướng dẫn nhanh 3 trang lần đầu mở app, nhớ "đã xem" trong secure storage (lỗi đọc thì không chặn app).
- Rung nhẹ khi vào lớp, gửi đặt lịch, thanh toán, xác nhận lịch, bắt đầu tập trung, gửi câu hỏi, chọn bình chọn.
- Tour lần đầu dừng vì danh sách hội thoại rỗng (`StateError`); đã sửa để bỏ qua màn rỗng thay vì dừng. Màn hs-11 (hội thoại AI cũ) không chụp được vì học viên demo chưa có hội thoại.

## 2. Web

- **Biểu đồ dòng tiền** (trang tổng quan quản trị), làm theo skill dataviz:
  - một chuỗi, nên không cần chú giải;
  - chọn số liệu: tiền vào cổng / đã giải ngân / phí nền tảng;
  - cột bo đầu 4px, lưới nhạt;
  - tooltip khi trỏ chuột hoặc Tab;
  - nút "Xem dạng bảng" cho trình đọc màn hình;
  - màn hẹp (390 px) cuộn ngang để chữ trục không bị co.
- **API biểu đồ:** `GET /api/admin/finance/trend?from=&to=` (tối đa 90 ngày, mặc định 30) lấy từ sổ cái kép, gom theo ngày giờ Việt Nam, ngày trống = 0. Npgsql 10 chưa dịch `date_trunc` cho `DateTimeOffset`, nên gom ở tầng Application.
- **Chuyển trang:** đổi đường dẫn thì nội dung hiện dần và trượt 8px (Web Animations API, 240 ms). Hiệu ứng không gắn lại component nên không mất dữ liệu đang nhập. Đổi `?query` không chạy hiệu ứng. Màn hội thoại dính đáy không bọc.
- **Xuất hiện so le:** thẻ gia sư (trang chủ, tìm kiếm) và danh sách việc cần làm của quản trị.
- Cả hai hiệu ứng tắt khi bật giảm chuyển động.
- **Lỗi thật** (`0763994`):
  - trang khách quét QR không nối được hub vì client gửi cookie, CORS của API chặn (lỗi có từ Đợt 16);
  - lớp chữ `text-5xl`–`8xl` không sinh CSS, nên mã trên máy chiếu bị nhỏ.

  Cả hai đã sửa và có test.

## 3. Tương tác cho hội đồng

- **Hỏi đáp ẩn danh:** câu 3–200 ký tự, mỗi người 1 câu/10 giây, tối đa 100 câu/buổi, lọc từ ngữ. Sự kiện không có tên người hỏi.
- **Bình chọn nhanh:**
  - câu 3–120 ký tự, 2–4 lựa chọn khác nhau;
  - đổi phiếu được tới khi gia sư đóng;
  - sự kiện chỉ có số phiếu, không có ai chọn gì;
  - gia sư mở từ "Công cụ lớp";
  - học viên có nút trên thanh tiêu đề, kèm chấm báo khi chưa chọn.
- **Màn trình chiếu:**
  - vé chỉ xem, không tính vào số khách, tối đa 3 vé mỗi lời mời;
  - cột giữa hiện hoạt động mới nhất: bình chọn hoặc bảng xếp hạng kiểm tra nhanh.
- **Hợp đồng realtime:** đã ghi ở `docs/realtime-contract.md`. Kịch bản demo có thêm mục 3b, bước 6–8.
- **Bảng trắng:**
  - hộp "Nhập chữ" có 20 ký hiệu toán chèn tại con trỏ, xem trước chữ lên bảng, tự đổi `x^2` → `x²` và `x1` → `x₁`;
  - chữ vẫn là Unicode nên hai bên đồng bộ như cũ; test chữ gửi lên hub đã đổi;
  - **không làm** phần khách xem bảng trắng trên web: cần thêm luồng bảng trắng vào hub khách và bộ vẽ ở trang khách, rủi ro làm vỡ luồng cũ sát ngày bảo vệ.
- **Huy hiệu:** huy hiệu vừa đạt mà chưa thấy hiện một lần trong hộp chúc mừng: huy chương bật lên, vòng sáng, pháo giấy, rung nhẹ. Lần đầu mở màn chỉ ghi nhớ, không chúc mừng huy hiệu cũ.
- **Chuỗi ngày:** phiên học tập trung làm chuỗi tăng thì ngọn lửa "mở khoá"; mốc 3/7/14/21/30/50/100 ngày có chữ "Mốc mới!".

## 4. Lời mời khách lưu CSDL

- Bảng `guest_invites` + `guest_invite_guests`. Vé khách chỉ lưu băm SHA-256.
- API khởi động thì nạp lại lời mời còn hạn. Đã thử khởi động lại container API giữa buổi: mã cũ vẫn mở được màn trình chiếu.
- Chạy toàn bộ test cuối đợt tìm ra 1 lỗi của chính commit này. `GuestInviteRestorer` nhận kho lời mời (tầng Application) qua constructor, nên 3 test DI chỉ dựng tầng Infrastructure bị đỏ. App thật không bị ảnh hưởng. Đã sửa (`c1d7e95`).

## 5. Demo

- Trước buổi demo:

  ```bash
  infra/scripts/demo-local.sh --reset --lan --fast --whisper-volume
  infra/scripts/demo-preflight.sh
  ```

  `demo-preflight.sh` báo từng mục đạt/không đạt và làm nóng AI để lần gọi đầu trên sân khấu không chậm.
- Seed: 14 gia sư có ảnh đại diện và tiểu sử riêng. Có 6 đánh giá mẫu, chưa thêm.

## 6. Ảnh màn hình (`docs/screenshots/dot-17/`)

| Nhóm | Tệp |
|---|---|
| App (golden 390×844, sáng + tối) | `01-huong-dan-{1,2,3}`, `02-hoi-dap-{hoc-vien,gia-su}`, `03-binh-chon-{hoc-vien,gia-su}`, `04-huy-hieu-moi`, `05-chuoi-ngay`, `06-ky-hieu-toan` |
| App trên máy ảo | `may-ao/` (94 ảnh, 47 màn × sáng/tối), `may-ao-truoc/` |
| Web (chụp trên bộ demo thật) | `web/khach-hoi-dap-390`, `web/khach-binh-chon-390`, `web/trinh-chieu-{390,1440,1920}`, `web/trinh-chieu-binh-chon-1920`, `web/quan-tri-bieu-do-{390,1440}` |

Ảnh golden phòng học/mời khách của các đợt trước (52 ảnh) cập nhật theo nút hỏi đáp và dòng màn trình chiếu; đã soi ảnh khác biệt trước khi cập nhật.

## Kiểm thử

Chạy trên máy ngày 2026-12-19 sau commit cuối:

| Phần | Kết quả |
|---|---|
| Backend (Docker, trừ Category=AI) | Unit **2159**, Integration **1147**, AiEval **49**, 0 lỗi (Đợt 16: 2133 / 1143 / 49). Lượt đầu Unit đỏ 3 test do lỗi `GuestInviteRestorer` ở trên, sửa xong chạy lại xanh |
| Web | lint sạch, `tsc` sạch, vitest **690/690** (Đợt 16: 671) |
| Mobile | `flutter analyze` sạch, `scripts/test.sh` **1226** qua (test ảnh chạy riêng), ảnh golden **350/350** (Đợt 16: 1201 + 334) |

Lượt chạy toàn bộ mobile giữa đợt có 2 lỗi thật, đều đã sửa:

- test danh sách lệnh hub của ngăn trợ giảng chưa có `GetPoll`;
- câu `assert` tiếng Việt bị test "không viết cứng chuỗi" bắt.

Ổ C còn 347 MB làm `flutter test` treo ("Free up space"). Đã xoá thư mục build sinh lại được (`mobile/build/app`, `web/dist`) để chạy tiếp; hiện còn khoảng 2,8 GB.

## Chưa làm / hạn chế

- **Chưa thử trên điện thoại thật**, kể cả quét QR bằng camera thật.
- Khách chưa xem được bảng trắng (3d chỉ làm phần ký hiệu toán).
- Hỏi đáp, bình chọn và kiểm tra nhanh vẫn nằm trong bộ nhớ một tiến trình API: khởi động lại thì mất. Riêng lời mời khách đã lưu CSDL.
- Migration `AddGuestInvites` (và `AddMessageClientId`, `AddFocusSessions` của các đợt trước) chưa áp Neon.
- GitHub Actions vẫn bị chặn vì thanh toán; mọi test chạy trên máy.
