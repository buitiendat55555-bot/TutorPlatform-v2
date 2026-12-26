# Định hướng giao diện "Gia Sư Việt" — Đợt 11

> Thầy hướng dẫn nhận xét (12/2026): giao diện app "còn đơn giản, chưa đẹp". Tài liệu này ghi lại ý tưởng nhận diện mới,
> token và nguyên tắc dùng cho app Flutter (làm lại toàn bộ) và web (chỉ đồng bộ màu, font, logo).
> Thay cho phần màu/chữ/hình khối cũ trong `docs/design/HE-THONG-THIET-KE.md` (tệp đó đã cập nhật theo tài liệu này). ADR: `docs/adr/0026-nhan-dien-vo-o-li.md`.

## 1. Vì sao phải đổi

Bộ nhận diện cũ (nền ngà `#FBF8F3`, tiêu đề serif Lora, điểm nhấn cam đất `#E07A3F`) đúng là "ấm, học thuật", nhưng:

- Đây chính là tổ hợp mà các công cụ sinh giao diện bằng AI hay cho ra nhất hiện nay (nền kem + serif tương phản cao + cam đất). Người xem nhiều app sẽ thấy "quen quen", không nhớ được.
- Người dùng chính là **học sinh cấp 2–3**. Serif Lora và tông nâu hợp hiệu sách hơn hợp một bạn lớp 9.
- Mọi khối đều là thẻ trắng viền mảnh giống nhau; icon nằm trong ô vuông xanh nhạt lặp lại; không có minh hoạ, không có khoảnh khắc nào đáng nhớ.

## 2. Ý tưởng: "Vở ô li"

Thứ học sinh Việt nào cũng có trên bàn: **cuốn vở ô li** (dòng kẻ tím nhạt, lề đỏ), **mực tím**, **bảng xanh phấn trắng**, **lời phê của cô bằng bút** ("Giỏi lắm!", "10 điểm"). Gia Sư Việt mượn đúng những thứ này, vẽ lại cho gọn và hiện đại:

| Chất liệu | Thành phần giao diện |
|---|---|
| Vở ô li | Dải đầu trang chủ, onboarding, trạng thái rỗng có nền kẻ ô li mờ + đường lề đỏ |
| Mực tím | Chữ viết tay (font Patrick Hand) cho lời nhắn, lời khen, chú thích minh hoạ |
| Bảng xanh | Màu chính `primary` (xanh bảng) và **chế độ tối = bảng đen phấn trắng** |
| Hoa mai / nắng | Màu nhấn vàng `accent`: sao đánh giá, XP, chuỗi ngày học, ăn mừng |
| Bút đỏ của cô | Con dấu "10 điểm"/"Giỏi lắm!" khi hoàn thành (focus, quiz, đặt lịch) |
| Nhãn vở dán | Thẻ quan trọng có "mép dày" phía dưới như giấy dán, nút bấm lún xuống khi chạm |

**Một điểm nhấn duy nhất**: nền ô li + chữ viết tay mực tím. Mọi thứ còn lại tiết chế: chữ không chân rõ ràng, màu ít, khoảng trắng rộng.

Không làm: gradient tím/xanh dương, chữ gradient, glassmorphism, blob mờ, emoji làm icon, số liệu bịa.

## 3. Bảng màu

Token đặt ở `mobile/lib/core/theme/app_colors.dart` (Flutter) và `web/src/styles/tokens.css` (web). Component chỉ đọc qua theme.

| Token | Sáng ("giấy vở") | Tối ("bảng đen") | Dùng cho |
|---|---|---|---|
| `background` | `#F4F6F3` | `#0E1613` | Nền màn hình (trắng xanh nhạt như giấy vở, không phải kem) |
| `surface` | `#FFFFFF` | `#15201C` | Thẻ, panel, sheet |
| `surfaceAlt` | `#EAEFEB` | `#1C2A25` | Vùng lõm: ô tìm kiếm, chip chưa chọn, nền ảnh đại diện |
| `foreground` | `#14201B` | `#E8EFEA` | Chữ chính (mực đen ngả xanh / phấn trắng) |
| `muted` | `#566660` | `#9AACA4` | Chữ phụ |
| `border` | `#DAE2DD` | `#26372F` | Viền 1px, mép dày của thẻ |
| `primary` | `#0B6B55` | `#4CCFA5` | Xanh bảng: nút chính, liên kết, mục đang chọn |
| `primaryForeground` | `#FFFFFF` | `#04201A` | Chữ trên `primary` |
| `primaryStrong` | `#064A3A` | `#2E9C7A` | Mép dưới của nút chính (hiệu ứng nút lún) |
| `primarySoft` | `#DDF0E8` | `#173A30` | Nền nhấn nhẹ, chip đã chọn |
| `accent` | `#F5B300` | `#FFCE4A` | Vàng mai: sao, XP, chuỗi ngày, ăn mừng — chỉ làm nền/icon, không làm màu chữ |
| `accentForeground` | `#14201B` | `#14201B` | Chữ trên nền vàng |
| `ink` | `#5B3FC4` | `#B7A4FF` | Mực tím: chữ viết tay, chú thích minh hoạ (tối đa 1–2 chỗ/màn) |
| `gridLine` | `#E2E0F0` | `#1D2B26` | Dòng kẻ ô li (chỉ trong nền ô li) |
| `marginLine` | `#F0B9B0` | `#4B2C2A` | Đường lề đỏ của vở |
| `success` | `#1F7A4A` | `#5CD08E` | |
| `warning` | `#A0600A` | `#F0B44C` | |
| `danger` | `#C2352B` | `#FF7A6B` | |

Quy tắc:

- **60-30-10**: nền + surface 60%, chữ/viền 30%, `primary` + `accent` + `ink` ≤ 10%. Mỗi màn tối đa 1 chỗ dùng `ink`.
- Tương phản (WCAG AA) kiểm bằng test tự động `test/core/theme/contrast_test.dart`: chữ thường ≥ 4.5:1, chữ lớn và icon có nghĩa ≥ 3:1, ở cả hai chế độ.
- Vàng `accent` trên nền trắng chỉ ~1.9:1 ⇒ không bao giờ dùng làm màu chữ; icon vàng (sao) luôn đi kèm số liệu bằng chữ.
- Chế độ tối không phải "đảo màu": nền ngả xanh như bảng đen, chữ như phấn, `primary` sáng lên thành xanh bạc hà để vẫn đạt 4.5:1.

## 4. Chữ

| Vai trò | Font | Lý do |
|---|---|---|
| Toàn bộ UI, tiêu đề, nội dung | **Be Vietnam Pro** (400/500/600/700/800) | Do nhóm thiết kế Việt Nam làm riêng cho dấu tiếng Việt: dấu chồng (ặ, ữ, ỗ) không đè dòng trên. Một họ font, dùng độ đậm 800 + khoảng chữ âm cho tiêu đề để tạo cá tính thay cho serif |
| Chữ viết tay (lời nhắn, lời khen, chú thích) | **Patrick Hand** | Nét bút bi tròn, dễ đọc, có đủ glyph tiếng Việt (đã kiểm bằng fontTools: không thiếu ký tự nào trong bảng chữ cái có dấu và ₫). Chỉ dùng ≤ 1 câu ngắn mỗi màn |

Cả hai bundle trong `mobile/assets/fonts/` (OFL), chạy offline. Bỏ Lora.

Thang cỡ (giữ thang 12 / 14 / 16 / 18 / 22 / 28 / 36):

| Kiểu | Cỡ / đậm / dòng | Dùng |
|---|---|---|
| `display` | 36 / 800 / 1.1, khoảng chữ −2% | Số lớn (đồng hồ tập trung, số dư ví) |
| `headlineMedium` | 28 / 800 / 1.15, −2% | Tiêu đề màn chính ("Chào Minh,") |
| `titleLarge` | 22 / 700 / 1.2, −1% | Tiêu đề thanh trên, tên gia sư |
| `titleMedium` | 18 / 700 / 1.3 | Tiêu đề khối |
| `titleSmall` | 16 / 600 / 1.35 | Tiêu đề thẻ |
| `bodyLarge` | 16 / 400 / 1.5 | Nội dung |
| `bodyMedium` | 14 / 400 / 1.5 | Nội dung phụ |
| `bodySmall` | 12 / 500 / 1.4 | Chú thích |
| `labelLarge` | 16 / 700 / 1.2 | Nút |
| `hand` (mở rộng) | 22 / Patrick Hand / 1.2 | Chữ viết tay mực tím |

Số và tiền: `FontFeature.tabularFigures()`. Không viết hoa toàn bộ chữ nhãn. Căn trái là mặc định; chỉ căn giữa trạng thái rỗng và màn hoàn thành.

## 5. Hình khối, khoảng cách, đổ bóng

- **Lưới 4px**; khoảng cách 4/8/12/16/20/24/32/48/64. Lề màn hình 20px (vừa ở 360dp, thoáng hơn 16px).
- **Bo góc theo cấp bậc**, không bo mọi thứ như nhau:

  | Thành phần | Bo góc |
  |---|---|
  | Chip, huy hiệu, thanh tiến trình | tròn hẳn (pill) |
  | Nút, ô nhập | 14 |
  | Thẻ thường | 18 |
  | Thẻ nổi bật (hero), bottom sheet | 24 / 28 |
  | Ảnh đại diện gia sư | 20 (vuông bo), học viên tròn |

- **Mép dày thay vì bóng mờ**: thẻ quan trọng có viền 1px + "mép" 3px phía dưới cùng màu `border` (như nhãn vở dán) — không dùng `shadow-lg` xám mờ. Thẻ thường chỉ viền 1px.
- **Nút chính "lún"**: nền `primary`, mép dưới 3px `primaryStrong`; khi chạm, nút dịch xuống 2px và mép mỏng lại (100 ms). Có rung nhẹ khi xác nhận đặt lịch/thanh toán thành công.
- Vùng chạm tối thiểu 48×48.

## 6. Icon và minh hoạ

- Icon: **Phosphor** regular 22px; mục đang chọn ở thanh điều hướng dùng bản fill. Không đặt mọi icon trong ô vuông nhạt; chỉ ô tính năng chính (lối tắt ở trang chủ) có "nhãn" màu riêng theo môn/chức năng.
- Minh hoạ: **nét vẽ tay kiểu vẽ bên lề vở**, vẽ bằng `CustomPainter` (không ảnh bitmap ⇒ nhẹ, đổi màu theo sáng/tối, chạy offline). Nét 2px màu `foreground`, mảng màu `primarySoft` + một chấm `accent`, chú thích viết tay mực tím. Bộ minh hoạ: vở + bút chì (rỗng chung), kính lúp (không tìm thấy), lịch (chưa có buổi học), bong bóng chat (chưa có tin nhắn), mây đứt dây (mất mạng/lỗi), cúp (hoàn thành), chậu cây (tập trung), sách mở (thẻ ôn).
- Logo: chữ "G" tạo thành từ một trang vở gấp góc + dấu tích mực tím; tên "Gia Sư Việt" chữ Be Vietnam Pro 800. Vẽ bằng `CustomPainter` (app) và SVG (web), cùng hình.

## 7. Chuyển động

| Loại | Thời lượng | Easing | Ví dụ |
|---|---|---|---|
| Phản hồi chạm | 100 ms | `easeOut` | Nút lún, thẻ thu nhỏ 0.98 |
| Thay đổi trong màn | 200–250 ms | `Cubic(0.2, 0, 0, 1)` (emphasized) | Chip chọn, mở rộng thẻ, đổi bước đặt lịch |
| Chuyển màn | 300 ms | emphasized | Trượt + mờ dần (shared axis), hero ảnh gia sư từ thẻ sang hồ sơ |
| Ăn mừng | 600–900 ms, 1 lần | spring | Con dấu "10 điểm" đóng xuống + giấy màu khi hoàn thành |

- Chỉ animate `opacity`/`transform`. Không có hiệu ứng tự chạy lặp vô hạn ngoài trạng thái đang tải.
- Tôn trọng "giảm chuyển động" của hệ thống (`MediaQuery.disableAnimations`): tắt trượt, giấy màu; chỉ còn đổi độ mờ.
- Số liệu (XP, số dư, phút tập trung) đếm lên khi thay đổi.

## 8. Thành phần dùng chung (Flutter, `lib/core/widgets/ds/`)

`AppButton` (chính/phụ/viền/chữ, có trạng thái đang tải), `PaperCard` (thẻ thường / thẻ có mép dày / thẻ hero), `AppTextField`, `AppChip`, `AppProgressBar`, `NotebookBackground` (nền ô li), `HandNote` (chữ viết tay mực tím), `Illustration` (bộ minh hoạ), `EmptyState` / `ErrorState` / `LoadingState` có minh hoạ, `showAppSheet`, `showAppSnack`, `CelebrationStamp` (con dấu hoàn thành), `SectionHeader`, `Pressable` (phản hồi chạm).

## 9. Kiểm tra chất lượng

- Màn nhỏ **360×800** và chữ lớn (`textScaler` 1.3): test `test/core/theme/small_screen_test.dart` dựng các màn chính, không được có lỗi tràn (`RenderFlex overflowed`).
- Tương phản: `contrast_test.dart` (mục 3).
- Ảnh trước/sau: `docs/screenshots/dot-11/truoc/` và `sau/` (golden 360dp, cùng dữ liệu giả) + ảnh chụp trên máy ảo `sau/may-ao/`.
