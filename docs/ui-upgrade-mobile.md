# Nâng cấp giao diện mobile (Flutter)

Tài liệu làm việc, cập nhật dần trong đợt nâng cấp. Chuẩn áp dụng: skill `ui-design-system` (token, font bundle offline, Phosphor, danh sách CẤM, 4 trạng thái) và `docs/design/web-screens.md` (để mobile khớp web). Skill `ui-ux-pro-max` chỉ dùng để rà soát truy cập/trạng thái/chuyển động, không đổi bản sắc.

## Cách chụp ảnh (nói thẳng)

- **Ảnh trong `docs/screenshots/nang-cap-ui/` là ảnh golden từ widget test, không phải ảnh emulator.** Máy dev chặn `flutter_tester.exe` (Smart App Control) và emulator Pixel_8 không boot được, nên toàn bộ `flutter analyze`, `flutter test`, chụp ảnh chạy trong container `ghcr.io/cirruslabs/flutter:stable` với Flutter 3.47.9 clone vào `/fl` (xem `docs/HUONG-DAN-CHAY.md`, mục xử lý sự cố).
- Test chụp: `mobile/test/screenshots/ui_upgrade_screenshots_test.dart` (tag `screenshots`, bị bỏ qua trong `flutter test` thường), khung 390×844 @3x, có nạp font thật (Be Vietnam Pro, Lora, Phosphor), sáng + tối. Tên file `mobile-<man>-<sang|toi>-<truoc|sau>.png`; giai đoạn chọn bằng `--dart-define=SHOT_STAGE=truoc|sau`.
- Lệnh (trong container, thư mục `/work` là bản sao `mobile/`):
  ```bash
  /fl/bin/flutter test --run-skipped --tags screenshots --update-goldens \
    --dart-define=SHOT_STAGE=truoc test/screenshots/ui_upgrade_screenshots_test.dart
  ```
  rồi `docker cp` thư mục `/docs/screenshots/nang-cap-ui` về repo.
- Giới hạn của ảnh golden: không có thanh trạng thái hệ thống, không có bàn phím, WebView/VNPay và video WebRTC là khung giữ chỗ; chuyển động không thấy được (test tắt animation).

Màn đã chụp (15 màn × sáng/tối): đăng nhập, khám phá, tìm gia sư, hồ sơ gia sư, đặt lịch (bước chọn giờ), thanh toán, kết quả thanh toán, lịch học, ví, thông báo, chat, phòng học (video), trợ giảng (thread, tài liệu, ôn tập).

## Tự chấm bản "trước" theo danh sách CẤM và chữ ký component

Điểm tốt đã có từ giai đoạn 6–7: token màu đặt tay (không tím Material), Lora cho tiêu đề, Be Vietnam Pro cho thân, Phosphor regular, thẻ viền 1px không bóng, ô ngày kiểu trang lịch ở Lịch học, thẻ ví có vạch trên `primary`, trợ giảng kiểu sổ ghi chép có trích dẫn `[1]`, nhãn "Chạy trên máy · không gửi dữ liệu ra ngoài", haptic nhẹ khi đặt lịch/thanh toán đã có.

Điểm chưa đạt (sẽ sửa, theo thứ tự tác động):

| # | Màn / component | Vấn đề | Hướng sửa |
|---|---|---|---|
| 1 | Thẻ gia sư | Giá/giờ nhỏ, nằm lẫn dòng địa điểm; thiếu đoạn giới thiệu; thẻ đọc như danh sách kỹ thuật, chưa phải "chữ ký" | Giá `tabular-nums` cỡ lớn góc phải cạnh tên; bio 2 dòng; ảnh 72px bo 16; chip môn; dòng hình thức/khu vực cuối |
| 2 | Tìm gia sư | Thanh tìm + nút lọc cao bằng nhau nhưng nút lọc rộng; số kết quả lạc lõng | Dòng kết quả có nhãn sắp xếp/bộ lọc đang bật; khoảng cách theo nhịp 8/16/24 |
| 3 | Hồ sơ gia sư | AppBar trống để lại khoảng trắng lớn phía trên; nút "Nhắn tin" to như CTA chính (vi phạm "một nút chính mỗi vùng"); các mục cách đều, thiếu nhịp | Khối đầu: ảnh 96, tên serif 28, dòng phụ "Gia sư Toán · Quận 1"; "Nhắn tin" thành nút phụ nhỏ cạnh tên; lịch rảnh dạng lưới ngày |
| 4 | Ví | Mỗi giao dịch 5 dòng (ngày, mô tả, tài khoản+link, nhãn+tiền, số dư sau) quá cao, số tiền không thẳng cột | Gọn 3 dòng: mô tả + tiền (căn phải, tabular); ngày · tài khoản · nhãn; số dư sau |
| 5 | Đăng nhập | Nút "Đăng nhập" không full-width (khác web), wordmark dùng font thân | Nút full-width, wordmark serif |
| 6 | Thanh điều hướng | Cần kiểm chữ 1,3× ở 360dp không cắt nhãn | Thêm widget test 360×780 + textScale 1,3 |
| 7 | Chuyển động | Chuyển trang dùng mặc định Android (zoom), không tôn trọng "giảm chuyển động" | `pageTransitionsTheme` fade-forwards 150–250ms; tắt khi hệ điều hành bật reduce-motion |
| 8 | Trạng thái rỗng/lỗi | Icon trần 48px, hơi "khô" | Icon trong vòng `primarySoft` 96px (minh hoạ nét đơn sắc), giữ 1 hành động |
| 9 | Thông báo | Ngày tuyệt đối `07/01/2030` cho mọi mục | Giờ tương đối ("5 phút trước", "Hôm qua") như web |

Không thấy vi phạm: gradient, chữ gradient, glassmorphism, emoji icon, Inter/Roboto, số liệu bịa, lưới 3 thẻ icon.

## Nhật ký thay đổi

(cập nhật theo từng commit)

## Điều chưa ưng / chưa làm

- Thẻ gia sư chưa có "khung giờ trống gần nhất" ("Trống tối nay 19:00") như chữ ký trong skill: `TutorSummaryDto` của API tìm kiếm không trả lịch rảnh, không bịa dữ liệu. Cần backend thêm trường `nextAvailableAt` rồi mới hiện.
- Ảnh đại diện vẫn là biểu tượng người trên nền `primarySoft` vì backend chưa có `avatarUrl`.
- Chưa có ảnh emulator/máy thật cho đợt này (lý do ở trên).
