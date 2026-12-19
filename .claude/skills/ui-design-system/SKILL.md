---
name: ui-design-system
description: Hệ thống thiết kế riêng của TutorPlatform (màu, font, khoảng cách, component, chuyển động) cho web React và app Flutter. Dùng TRƯỚC khi tạo hoặc sửa bất kỳ trang, màn hình, component giao diện nào, và khi review UI.
---
# Hệ thống thiết kế TutorPlatform — "đẹp, có cá tính, không nhìn ra AI"

Mục tiêu: giao diện trông như do một đội thiết kế sản phẩm làm, không phải template AI. Đọc hết file này trước khi code UI. Kết hợp với plugin `frontend-design` (tư duy thẩm mỹ) nhưng **token và quy tắc ở đây là bắt buộc**.

## 1. Cá tính thương hiệu — nhận diện "Vở ô li" (Đợt 11, ADR 0026)
- Ẩn dụ chủ đạo: **cuốn vở ô li của học sinh Việt Nam** — giấy kẻ ô có lề đỏ (sáng), "bảng đen" xanh thẫm (tối), chữ viết tay mực tím, con dấu "lời phê" bút đỏ khi hoàn thành. Cảm giác: thân quen, vui, tin cậy. Không "startup tím neon".
- Chi tiết đầy đủ (bảng màu, thang chữ, chuyển động, danh sách component): `docs/design/DINH-HUONG-GIAO-DIEN.md`. Khi file đó và skill này khác nhau, file đó thắng.
- Giọng văn tiếng Việt tự nhiên, ngắn, xưng "bạn". Không dùng câu sáo rỗng ("Mở khoá tiềm năng", "Trải nghiệm học tập tuyệt vời", "Revolutionize").

## 2. Dấu hiệu "nhìn AI" — CẤM
- Gradient tím/indigo/xanh dương làm nền hero; chữ gradient; blob mờ trôi nổi; glassmorphism khắp nơi.
- Mọi thứ bo `rounded-2xl` + `shadow-lg` giống nhau; lưới 3 thẻ tính năng có icon tròn ở giữa.
- Emoji làm icon; icon Lucide to đặt trong ô vuông màu nhạt lặp lại cho mọi mục.
- Font Inter/Roboto mặc định cho tất cả; mọi tiêu đề căn giữa.
- Ảnh người stock "cười giơ ngón cái"; số liệu bịa ("10.000+ học viên") khi chưa có dữ liệu.
- Màu mặc định của shadcn (slate/zinc) không chỉnh gì; `bg-gradient-to-r from-purple-500 to-pink-500`.
- Hiệu ứng hover phóng to mọi thẻ; animation fade-in cho từng phần tử khi cuộn.

## 3. Màu (token — chỉ dùng qua biến, không hard-code mã màu trong component)
| Token | Sáng | Tối | Dùng cho |
|---|---|---|---|
| `--background` | `#F4F6F3` (giấy vở) | `#0E1613` (bảng đen) | nền trang |
| `--surface` | `#FFFFFF` | `#15201C` | thẻ, panel |
| `surfaceAlt` | `#EAEFEB` | `#1C2A25` | vùng lõm, chip, nền ô icon trung tính |
| `--foreground` | `#14201B` | `#E8EFEA` | chữ chính |
| `--muted` | `#566660` | `#9AACA4` | chữ phụ |
| `--border` | `#DAE2DD` | `#26372F` | viền 1px |
| `--primary` | `#0B6B55` (xanh bảng) | `#4CCFA5` | nút chính, link, trạng thái chọn |
| `primaryStrong` | `#064A3A` | `#2E9C7A` | "mép dày" của nút/thẻ primary |
| `--primary-soft` | `#DDF0E8` | `#173A30` | nền nhấn nhẹ, chip đã chọn |
| `--accent` | `#F5B300` (vàng mai) | `#FFCE4A` | điểm nhấn hiếm: sao đánh giá, huy hiệu, giơ tay — **không làm màu chữ** |
| `ink` | `#5B3FC4` (mực tím) | `#B7A4FF` | chữ viết tay, nét minh hoạ — tối đa 1–2 chỗ/màn, **không** đưa vào `ColorScheme` |
| `gridLine` / `marginLine` | `#E2E0F0` / `#F0B9B0` | `#1D2B26` / `#4B2C2A` | dòng kẻ ô li / lề đỏ |
| `hero` / `heroForeground` | `#0B6B55` / `#FFFFFF` | `#17473A` / `#E8EFEA` | thẻ nổi bật (số dư, trợ giảng AI) |
| `--success` | `#1F7A4A` | `#5CD08E` | |
| `--warning` | `#A0600A` | `#F0B44C` | |
| `--danger` | `#C2352B` | `#FF7A6B` | |
- **Tên biến trên web theo quy ước shadcn/ui** (ADR 0001): màu chữ phụ `muted` ở bảng trên là `--muted-foreground` (còn `--muted` là nền trung tính nhạt); màu nhấn vàng `accent` ở bảng trên là `--highlight` (còn `--accent` là nền hover = `primary-soft`). Mobile giữ tên trong bảng (`AppColors.muted`, `accent`, `context.appColors.ink`…).
- Quy tắc 60-30-10: nền trung tính 60%, chữ/viền 30%, `primary` + `accent` ≤10%. `accent` chỉ xuất hiện 1–2 chỗ trên một màn hình.
- Tương phản chữ ≥ 4.5:1 cả hai chế độ — có test `mobile/test/core/theme/contrast_test.dart`; thêm cặp màu mới thì thêm vào test.

## 4. Chữ
- **Một họ Be Vietnam Pro** (400/500/600/700/800) cho cả tiêu đề và nội dung (thiết kế cho dấu tiếng Việt). Tiêu đề 800, `letter-spacing` âm nhẹ (≈ -0.02em). Không dùng serif.
- **Patrick Hand** (chữ viết tay) chỉ cho lời nhắn ngắn màu `ink` (`HandNote` trên mobile), 1–2 chỗ mỗi màn.
- Số liệu/tiền: `tabular-nums` (Flutter: `AppTypography.tabular`).
- Thang cỡ: 12 / 14 / 16 / 18 / 22 / 28 / 36 / 48. Thân bài 16px, line-height 1.5–1.6; tiêu đề line-height 1.15.
- Không viết hoa toàn bộ nhãn (không `toUpperCase()` cho nhãn). Căn trái là mặc định; chỉ căn giữa cho trạng thái rỗng.
- Font tự host để chạy offline: web `@fontsource`, Flutter bundle ở `assets/fonts/` (không gọi Google Fonts lúc chạy).

## 5. Bố cục, khoảng cách, hình khối
- Lưới 4px; khoảng cách 4/8/12/16/20/24/32/48/64. Lề trang mobile `AppSpacing.page` = 20.
- Bo góc theo cấp (`AppRadius`): chip/viên tròn hẳn, control 14, thẻ 18, ảnh đại diện 20, thẻ hero 24, bottom sheet 28. Không bo mọi thứ như nhau.
- **"Mép dày" thay bóng mờ**: thẻ quan trọng và nút chính có vạch dưới 3px tối hơn (`PaperCard` tone `raised`/`primary`, `EdgedBorder`); nút lún khi nhấn (mép 3→1px). Không dùng `shadow-lg`/bóng xám mờ.
- Dải đầu các màn chính là giấy ô li (`NotebookBackground`) tràn viền, có lề đỏ.
- Bố cục bất đối xứng ở trang công khai web; dashboard lưới chặt. Responsive từ 360px, mobile-first; chữ phóng to 1.3 không tràn (`small_screen_test.dart`).

## 6. Hình ảnh và minh hoạ
- Minh hoạ trạng thái rỗng/lỗi/hoàn thành vẽ bằng `CustomPainter` (`Illustration(IllustrationKind.…)`: vở, kính lúp, lịch, chat, mất mạng, cúp, cây, sách, chuông, ví) — nét đậm màu `foreground`, mảng `primarySoft`, một chi tiết mực tím/vàng mai. Không ảnh stock, không gói minh hoạ ngoài.
- Đồ vật giấy làm "chữ ký": ô ngày lịch bloc, vé học có đường xé, thẻ ghi nhớ kẻ dòng, con dấu bút đỏ.
- Icon: **Phosphor** (web: `@phosphor-icons/react`, Flutter: `phosphor_flutter`) `regular` cỡ 20–22; icon tab đang chọn dùng bản `fill`.
- Avatar gia sư thật trong seed demo, không dùng chữ cái viết tắt trên nền gradient.

## 7. Chuyển động
- Chạm 100ms; nhấn mạnh 200–250ms easing `Cubic(0.2, 0, 0, 1)`; chuyển trang 300ms; ăn mừng 600–900ms (`AppMotion`). Chỉ animate `opacity`, `transform`.
- Có ý nghĩa: nút lún khi nhấn, Hero ảnh gia sư từ thẻ sang hồ sơ, skeleton khi tải, con dấu "Xong!" + pháo giấy **một lần** khi hoàn thành (tập trung, kiểm tra nhanh).
- Tôn trọng giảm chuyển động (`MediaQuery.disableAnimations` / `prefers-reduced-motion`): hiện ngay, không rung. Web: `motion` chỉ khi CSS không đủ.

## 8. Component đặc trưng (làm thật kỹ, đây là "chữ ký" của sản phẩm)
- Mobile: dùng lại `lib/core/widgets/ds/` (`PaperCard`, `Pressable`, `NotebookBackground`, `HandNote`, `Illustration`, `BrandMark`, `CelebrationStamp`, `ConfettiBurst`, `SectionHeader`, `EntryRow`, `SubjectTile`) trước khi tự dựng.
- **Thẻ gia sư**: thẻ giấy có mép dày, ảnh lớn (Hero sang hồ sơ), tên đậm, môn học dạng viên, sao `accent` + số đánh giá, giá/giờ cỡ lớn `tabular-nums`, viên giờ trống gần nhất ("Trống tối nay 19:00").
- **Lịch học**: ô ngày kiểu lịch bloc (dải màu ghi thứ, Chủ nhật đỏ, khoen gáy). **Đặt lịch**: dải ngày cuộn ngang, ô giờ trống viền đứt nét, ô chọn nền `primary`; tóm tắt dạng **vé học** có đường xé răng cưa.
- **Ví escrow**: thẻ hero số dư lớn kiểu sổ tiết kiệm, dòng giao dịch có trạng thái "Đang giữ / Đã giải ngân / Hoàn tiền" màu rõ.
- **Trợ giảng AI**: lưới công cụ (mỗi ô một màu), câu trả lời như sổ ghi chép, trích dẫn đánh số `[1]` bấm mở đoạn tài liệu; nhãn "Chạy trên máy · không gửi dữ liệu ra ngoài".
- Mọi màn hình có đủ 4 trạng thái: đang tải (skeleton đúng hình dạng), rỗng (minh hoạ + 1 hành động), lỗi (thông điệp người đọc hiểu + thử lại), có dữ liệu.

## 9. Cài đặt kỹ thuật
**Web (React + Tailwind v4 + shadcn/ui)**
- Khai báo token ở `src/styles/tokens.css` bằng biến CSS + `@theme` của Tailwind v4; ghi đè biến của shadcn (`--primary`, `--radius`, ...) bằng token trên. Chế độ tối tự theo hệ điều hành, ép bằng `data-theme="dark"`/`"light"`; class `.dark` chỉ để tương thích shadcn.
- Cài component shadcn rồi **chỉnh lại** (padding, bo góc, trạng thái focus `ring-2 ring-[--primary]/40`), không để nguyên mặc định.
- Tạo trang `/_design` (chỉ môi trường dev) hiển thị toàn bộ màu, chữ, nút, input, thẻ để review.
- Tiêu đề dùng lớp `font-display` (Be Vietnam Pro, giãn -0.02em) + `font-extrabold` từ cỡ xl, `font-bold` cỡ nhỏ hơn; `font-hand` (Patrick Hand, latin + vietnamese) chỉ cho lời nhắn ngắn. Tiện ích màu riêng: `bg-ink`/`text-ink`, `border-grid-line`, `border-margin-line`; utility `bg-ruled` cho motif sổ ghi chép.
- Logo: `BrandMark` ở `src/app/layouts/Brand.tsx` và `public/logo.svg`/`favicon.svg` (cùng hình với `BrandMark` của app), màu cố định ở `--brand-*`.

**Flutter (Material 3)**
- `lib/core/theme/app_colors.dart` (bảng màu sáng/tối), `app_theme.dart` (`AppRadius`, `AppSpacing`, `AppMotion`, `ThemeData` sáng/tối, `ColorScheme` đặt tay, `ThemeExtension` `context.appColors`: muted, primarySoft, primaryStrong, accent, surfaceAlt, ink, gridLine, marginLine, hero…), `app_typography.dart` (Be Vietnam Pro + `AppTypography.hand`), `edged_border.dart` (viền "mép dày" cho nút).
- Tuỳ biến `FilledButtonTheme`, `InputDecorationTheme`, `CardTheme`, `NavigationBarTheme` cho khớp web. Không dùng màu tím mặc định của Material.
- Haptic nhẹ khi đặt lịch/thanh toán thành công.

## 9b. Quan hệ với skill `ui-ux-pro-max`
- **`ui-design-system` (file này) là chuẩn BẮT BUỘC** về màu, font, phong cách, icon, hình khối và danh sách CẤM (mục 2). Không skill nào được thay đổi bản sắc này.
- **`ui-ux-pro-max` chỉ dùng để rà soát**: khả năng truy cập (tương phản, focus, nhãn, bàn phím), cảm ứng và kích thước chạm, trạng thái tương tác (hover/focus/active/disabled/loading), chuyển động (thời lượng, `prefers-reduced-motion`), biểu mẫu, điều hướng, biểu đồ (chú giải, tooltip, không chỉ dựa vào màu).
- **Không dùng** `ui-ux-pro-max` để chọn bảng màu, cặp font, style (glassmorphism, neon, gradient…) hay sinh lại hệ thống thiết kế (`--design-system`, `--persist`). Cũng không thêm font, icon set hoặc màu từ dữ liệu của nó.
- Khi lời khuyên của `ui-ux-pro-max` mâu thuẫn với skill này (ví dụ gợi ý style hoặc màu khác), giữ skill này; chỉ nhận phần không đổi bản sắc (ví dụ tăng tương phản nhưng vẫn dùng token hiện có, thêm trạng thái focus, nới vùng chạm lên 44px).
- Cách dùng khi rà soát: `python .claude/skills/ui-ux-pro-max/scripts/search.py "<một ý, 2–5 từ>" --domain ux|chart|icons` hoặc `--stack react|flutter`. Máy dev không có Python trong PATH: chạy qua Docker, ví dụ `docker run --rm -v "$PWD:/w:ro" -w /w python:3-slim python .claude/skills/ui-ux-pro-max/scripts/search.py "focus modal" --domain ux`. Đọc `references/quick-reference.md` và checklist trong `references/pro-rules.md` để đối chiếu.

## 10. Quy trình bắt buộc khi làm UI
1. Đọc skill này (và dùng `frontend-design` để lên ý tưởng bố cục cho trang mới).
2. Dựng UI với token; không có mã màu hex hay font lạ trong component.
3. **Tự kiểm tra bằng mắt**: web dùng MCP `playwright` mở trang ở 1440px và 390px, sáng và tối, chụp màn hình, tự soi theo mục 2 (danh sách CẤM) và sửa. Flutter: chạy trên emulator, chụp màn hình (`flutter screenshot`).
4. Lưu ảnh chụp vào `docs/screenshots/<tinh-nang>/` (dùng cho báo cáo).
5. Rà soát bằng `ui-ux-pro-max` theo mục 9b (truy cập, trạng thái tương tác, chuyển động, biểu đồ) sau khi đã đúng token; ghi những gì đã sửa.
6. Báo cáo: đã kiểm tra những gì, còn điểm nào chưa ưng.
