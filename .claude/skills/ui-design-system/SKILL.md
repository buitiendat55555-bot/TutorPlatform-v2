---
name: ui-design-system
description: Hệ thống thiết kế riêng của TutorPlatform (màu, font, khoảng cách, component, chuyển động) cho web React và app Flutter. Dùng TRƯỚC khi tạo hoặc sửa bất kỳ trang, màn hình, component giao diện nào, và khi review UI.
---
# Hệ thống thiết kế TutorPlatform — "đẹp, có cá tính, không nhìn ra AI"

Mục tiêu: giao diện trông như do một đội thiết kế sản phẩm làm, không phải template AI. Đọc hết file này trước khi code UI. Kết hợp với plugin `frontend-design` (tư duy thẩm mỹ) nhưng **token và quy tắc ở đây là bắt buộc**.

## 1. Cá tính thương hiệu
- Cảm giác: **ấm áp, tin cậy, học thuật hiện đại** (như một hiệu sách đẹp + app ngân hàng gọn gàng). Không "startup tím neon".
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
| `--background` | `#FBF8F3` (giấy ngà) | `#14171A` | nền trang |
| `--surface` | `#FFFFFF` | `#1C2024` | thẻ, panel |
| `--foreground` | `#1B1F23` | `#ECE7DF` | chữ chính |
| `--muted` | `#6B6560` | `#A8A29A` | chữ phụ |
| `--border` | `#E8E1D6` | `#2C3238` | viền 1px |
| `--primary` | `#0F5C4D` (xanh rêu đậm) | `#3FB59A` | nút chính, link, trạng thái chọn |
| `--primary-soft` | `#E3EFEB` | `#183A33` | nền nhấn nhẹ |
| `--accent` | `#E07A3F` (cam đất nung) | `#F0935C` | điểm nhấn hiếm: badge "mới", ngôi sao đánh giá, CTA phụ |
| `--success` | `#2F7D4F` | `#5CC489` | |
| `--warning` | `#B7791F` | `#E3A845` | |
| `--danger` | `#B42318` | `#F06A5D` | |
- **Tên biến trên web theo quy ước shadcn/ui** (ADR 0001): màu chữ phụ `muted` ở bảng trên là `--muted-foreground` (còn `--muted` là nền trung tính nhạt); màu nhấn cam `accent` ở bảng trên là `--highlight` (còn `--accent` là nền hover = `primary-soft`). Mobile giữ tên trong bảng (`AppColors.muted`, `accent`).
- Quy tắc 60-30-10: nền trung tính 60%, chữ/viền 30%, `primary` + `accent` ≤10%. `accent` chỉ xuất hiện 1–2 chỗ trên một màn hình.
- Tương phản chữ ≥ 4.5:1 (kiểm tra cả dark mode).

## 4. Chữ
- Tiêu đề: **Lora** hoặc **Fraunces** (serif, hỗ trợ tiếng Việt) — tạo chất "học thuật".
- Nội dung + UI: **Be Vietnam Pro** (thiết kế cho dấu tiếng Việt). Số liệu/tiền: `font-variant-numeric: tabular-nums`.
- Thang cỡ: 12 / 14 / 16 / 18 / 22 / 28 / 36 / 48. Thân bài 16px, line-height 1.6; tiêu đề line-height 1.15, `letter-spacing: -0.01em`.
- Độ dài dòng văn bản 60–75 ký tự. Căn trái là mặc định; chỉ căn giữa cho trạng thái rỗng.
- Web: tải qua `@fontsource` (tự host, không phụ thuộc Google Fonts lúc demo offline). Flutter: `google_fonts` nhưng bundle font vào `assets/fonts` để chạy offline.

## 5. Bố cục, khoảng cách, hình khối
- Lưới 4px; khoảng cách dùng 4/8/12/16/24/32/48/64/96. Khoảng trắng rộng rãi giữa các khối (≥64px trên desktop).
- Bo góc có chủ đích: input/nút `8px`, thẻ `12px`, ảnh đại diện gia sư `16px` hoặc tròn; không bo mọi thứ như nhau.
- Đổ bóng rất nhẹ (`0 1px 2px rgb(27 31 35 / .06), 0 4px 12px rgb(27 31 35 / .04)`); ưu tiên viền 1px thay vì bóng.
- Bố cục bất đối xứng ở trang công khai (cột chữ 7/12 + ảnh 5/12, khối lệch nhịp), dashboard thì lưới chặt, mật độ thông tin vừa phải.
- Responsive từ 360px. Mobile-first.

## 6. Hình ảnh và minh hoạ
- Ảnh thật (Unsplash/Pexels, ghi nguồn trong `docs/credits.md`) về người Việt học tập, bàn học, sách vở; xử lý màu thống nhất (hơi ấm, giảm bão hoà).
- Minh hoạ: nét vẽ tay đơn sắc theo `--primary` (vd. bộ Open Peeps / unDraw đổi màu), dùng tiết kiệm cho trạng thái rỗng và onboarding.
- Icon: **Phosphor** (web: `@phosphor-icons/react`, Flutter: `phosphor_flutter`) trọng lượng `regular`/`duotone`, cỡ 20px — tránh cảm giác Lucide mặc định.
- Avatar gia sư thật trong seed demo (ảnh + tên + môn rõ ràng), không dùng chữ cái viết tắt trên nền gradient.

## 7. Chuyển động
- Thời lượng 150–250ms, easing `cubic-bezier(0.2, 0.8, 0.2, 1)`. Chỉ animate `opacity`, `transform`.
- Có ý nghĩa: phản hồi nhấn nút, chuyển trang mượt, skeleton khi tải, toast trượt vào, số dư ví đếm lên khi thay đổi.
- Tôn trọng `prefers-reduced-motion`. Web: `motion` (Framer Motion) chỉ khi CSS không đủ.

## 8. Component đặc trưng (làm thật kỹ, đây là "chữ ký" của sản phẩm)
- **Thẻ gia sư**: ảnh lớn, tên serif, môn học dạng chip viền, đánh giá sao màu `accent` + số buổi đã dạy, giá/giờ `tabular-nums` căn phải, khung giờ trống gần nhất ("Trống tối nay 19:00").
- **Lịch đặt buổi học**: dạng lưới tuần, ô trống viền đứt nét, ô đã chọn nền `primary`; mobile dùng dải ngày cuộn ngang.
- **Ví escrow**: thẻ số dư lớn kiểu sổ ngân hàng, dòng giao dịch có trạng thái "Đang giữ / Đã giải ngân / Hoàn tiền" màu rõ.
- **Trợ giảng AI**: giao diện như sổ ghi chép, không bong bóng chat kiểu Messenger; câu trả lời có trích dẫn đánh số `[1]` bấm mở đoạn tài liệu; nhãn nhỏ "Chạy trên máy · không gửi dữ liệu ra ngoài".
- Mọi màn hình có đủ 4 trạng thái: đang tải (skeleton đúng hình dạng), rỗng (minh hoạ + 1 hành động), lỗi (thông điệp người đọc hiểu + thử lại), có dữ liệu.

## 9. Cài đặt kỹ thuật
**Web (React + Tailwind v4 + shadcn/ui)**
- Khai báo token ở `src/styles/tokens.css` bằng biến CSS + `@theme` của Tailwind v4; ghi đè biến của shadcn (`--primary`, `--radius`, ...) bằng token trên. Dark mode qua class `.dark`.
- Cài component shadcn rồi **chỉnh lại** (padding, bo góc, trạng thái focus `ring-2 ring-[--primary]/40`), không để nguyên mặc định.
- Tạo trang `/_design` (chỉ môi trường dev) hiển thị toàn bộ màu, chữ, nút, input, thẻ để review.
- utility `bg-ruled` (giấy kẻ dòng, vạch 1px màu `border`, chỉ cho motif sổ ghi chép); họ font `TP Dong` đứng đầu `--font-serif`, chỉ phủ U+00A0 (khoảng trắng không ngắt trước ₫) và U+20AB để ký hiệu ₫ dùng glyph Be Vietnam Pro.

**Flutter (Material 3)**
- `lib/core/theme/app_tokens.dart` (màu, khoảng cách, bo góc) + `app_theme.dart` tạo `ThemeData` sáng/tối từ token, `ColorScheme` đặt tay (không chỉ `fromSeed`), `ThemeExtension` cho màu riêng (accent, success, warning).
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
