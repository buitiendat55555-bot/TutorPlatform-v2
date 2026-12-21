# ADR 0026 — Nhận diện giao diện "Vở ô li" cho app Gia Sư Việt

- Trạng thái: Chấp nhận
- Ngày: 2026-12-12
- Liên quan: `docs/design/DINH-HUONG-GIAO-DIEN.md` (chi tiết token), ADR 0001 (token web theo shadcn), `docs/BAO-CAO-DOT-11.md`

## Bối cảnh
Thầy hướng dẫn nhận xét giao diện app "đơn giản, chưa đẹp". Bản trước (Đợt 1–10) đúng token nhưng thiếu cá tính: nền ngà,
tiêu đề serif Lora, thẻ trắng viền mảnh giống nhau, danh sách `ListTile` trơn, không có minh hoạ hay khoảnh khắc ăn mừng.
Đặt cạnh các app học tập khác, khó nhận ra đây là sản phẩm nào. Yêu cầu: đẹp, ấn tượng hội đồng nhưng không đổi logic/API,
giữ chạy offline, tương phản WCAG AA, không vỡ chữ tiếng Việt ở màn 360dp.

## Quyết định
1. **Ẩn dụ chủ đạo: cuốn vở ô li của học sinh Việt Nam.** Nền giấy kẻ ô (tím nhạt) có lề đỏ ở dải đầu các màn chính; tối là
   "bảng đen" xanh thẫm. Chữ viết tay mực tím (Patrick Hand) 1–2 chỗ mỗi màn cho lời nhắn ("Hôm nay học gì?").
2. **Màu**: xanh bảng `#0B6B55` (tối `#4CCFA5`) là màu chính; vàng mai `#F5B300` làm điểm nhấn (không dùng làm màu chữ);
   mực tím `#5B3FC4` chỉ ở chữ viết tay/minh hoạ, **không** đưa vào `ColorScheme` (test cấm tông tím trong scheme). Thẻ nổi bật
   có token riêng `hero/heroForeground/heroEdge` vì mảng bạc hà lớn ở chế độ tối quá chói.
3. **Chữ**: một họ Be Vietnam Pro 400–800 cho cả tiêu đề và nội dung (bỏ Lora); tiêu đề 800, letter-spacing âm nhẹ; số và tiền
   dùng chữ số đều (`tabular`). Font đóng gói trong app (offline), đã kiểm đủ glyph tiếng Việt bằng fontTools.
4. **Hình khối "mép dày" thay bóng mờ**: thẻ quan trọng và nút chính có vạch dưới 3px tối hơn (như nhãn vở dán); nút lún
   xuống khi nhấn (mép 3→1px, thu nhỏ 0,97). Bo góc theo cấp: chip tròn, control 14, thẻ 18, hero 24, sheet 28.
5. **Đồ vật giấy quen thuộc làm "chữ ký" từng màn**: ô ngày kiểu lịch bloc (Chủ nhật đỏ), vé học có đường xé răng cưa ở
   bước thanh toán, thẻ ghi nhớ kẻ dòng có vạch đỏ đầu thẻ, con dấu "lời phê" bút đỏ khi hoàn thành (tập trung, kiểm tra
   nhanh). Minh hoạ trạng thái rỗng vẽ bằng `CustomPainter` (không ảnh, không gói ngoài).
6. **Hệ thống thiết kế dùng chung** ở `mobile/lib/core/widgets/ds/`: `PaperCard`, `Pressable`, `NotebookBackground`,
   `HandNote`, `Illustration`, `BrandMark`, `CelebrationStamp`, `ConfettiBurst`, `SectionHeader`, `EntryRow`, `SubjectTile`.
   Màn hình chỉ dùng token (`colorScheme`, `context.appColors`, `AppRadius`, `AppSpacing`, `AppMotion`) — không hex rải rác.
7. **Chuyển động có chủ đích**: Hero ảnh gia sư từ thẻ sang hồ sơ, nhấn lún, con dấu + pháo giấy một lần khi hoàn thành;
   tất cả tắt khi bật giảm chuyển động.
8. **Web chỉ đồng bộ màu, font, logo** (web tối giản cho gia sư theo góp ý), không làm lại bố cục web.

## Hệ quả
- (+) App có bản sắc riêng, gắn với văn hoá học đường Việt Nam; các màn có điểm nhớ (lịch bloc, vé học, thẻ ghi nhớ, con dấu).
- (+) Không đổi logic/API/provider; widget test chỉ sửa finder khi bố cục đổi (cuộn tới phần tử nằm thấp hơn).
- (+) Kiểm soát chất lượng tự động: `contrast_test.dart` (cặp màu AA cả hai chế độ), `small_screen_test.dart` (360×800, chữ
  1.3), bộ ảnh Đợt 11 có cờ `SHOT_TEXT_PCT=130` soát cả 27 màn.
- (−) Nhiều ảnh golden cũ thay đổi một lượt; bảng trắng trong phòng học giữ màu giấy riêng (`boardPaper`) chưa đổi.
