# Rà soát UI/UX web — giai đoạn 8

Ngày 12/11/2026. Chuẩn bản sắc: skill `ui-design-system` (token, font, icon, danh sách CẤM). Checklist rà soát: skill `ui-ux-pro-max` theo mục 9b. Đã đọc `references/quick-reference.md` §1–§10 và `references/pro-rules.md`, tra `search.py` qua Docker cho "touch target size", "focus states", "reduced motion" (`--domain ux`) và "data table accessible" (`--domain chart`). Không lấy màu, font hay style nào từ `ui-ux-pro-max`; không đổi token.

## Cách đo
- **Môi trường:** API chạy trong Docker từ HEAD với `AI__Provider=Fake` và seed demo. CSDL tạm, mật khẩu demo/admin cùng khoá JWT đều tự sinh; không nạp `web/.env.e2e`. Web chạy bằng Vite dev.
- **Đo bằng Playwright:** 16 trang × 1440/390 × sáng/tối = 64 lượt. Mỗi lượt gồm:
  - **axe** (`wcag2a`, `wcag2aa`, `wcag21a`, `wcag21aa`, `wcag22aa`), tính mọi mức độ;
  - **cuộn ngang:** `scrollWidth > innerWidth`;
  - **vùng chạm < 44px ở 390:** mọi phần tử tương tác đang hiện. Không tính liên kết nằm trong đoạn văn, cũng như checkbox/radio nằm trong `<label>` mà cả thẻ bấm được.
- **Các trang:**
  - công khai: trang chủ, tìm gia sư, hồ sơ gia sư, đăng nhập;
  - học viên: đặt lịch (bước 1), lịch học, ví, tin nhắn, phòng học kèm ngăn trợ giảng (thông tin phòng giả lập vì seed không có buổi đang mở), trợ giảng, tài liệu, ôn tập;
  - gia sư: trang tổng quan;
  - admin: tổng quan, tài chính, trợ giảng AI.
- **Rà tĩnh mã nguồn:** `outline-none` không có vòng focus thay thế, hoạt ảnh lặp, thời lượng chuyển động.

## Kết quả trước / sau

| Chỉ số | Trước | Sau |
|---|---|---|
| Vi phạm axe (mọi mức) | 0 / 62 lượt đo được (*) | 0 / 64 lượt |
| Trang cuộn ngang | 2 (tin nhắn 390 sáng/tối, +181px) | 0 |
| Vùng chạm < 44px ở 390, không tính ngoại lệ hợp lệ bên dưới | 19 phần tử, 7 trang | 0 |
| Ô nhập không có vòng focus | 1 (ô hỏi trợ giảng) | 0 |

(*) Ở lượt đo trước, trang đặt lịch 390 không đo được vì script tìm sai nhãn nút: ở màn hẹp nút là "Đặt lịch", không phải "Đặt lịch học". Lượt sau đã sửa script và đo đủ.

## Đã sửa (kèm lý do)
1. **Tin nhắn 390 cuộn ngang** (`ChatPage.tsx`): lưới không khai báo cột nên cột tự giãn theo dòng xem trước dài, làm ô tìm kiếm và giờ tin nhắn bị cắt khỏi màn hình. Thêm `grid-cols-[minmax(0,1fr)]`, giống trang trợ giảng. Ảnh: `docs/screenshots/phase-8/ui-review-tin-nhan-390-{truoc,sau}.png`.
2. **Vùng chạm 36px → 44px ở màn hẹp**, giữ 36px từ `sm` để không đổi nhịp desktop:
   - nút chọn chế độ trợ giảng (`ModeSwitch`);
   - bộ lọc ở trang Tài liệu và trang Ôn tập;
   - nút chọn 7/14/30 ngày ở trang admin trợ giảng.

   Ảnh: `ui-review-{tro-giang,on-tap}-390-{truoc,sau}.png`, `ui-review-admin-tro-giang-390-toi-{truoc,sau}.png`.
3. **Liên kết đứng riêng cao 18–22px → `min-h-11` dưới `md`:**
   - "Quên mật khẩu?";
   - "← Trợ giảng" ở trang Tài liệu và Ôn tập;
   - "Xem lịch dạy" và "Xem tất cả … yêu cầu" ở trang gia sư.

   Các liên kết "Mở …" ở trang admin tổng quan rộng 39px nên thêm `min-w-11`.
4. **Ô hỏi trợ giảng không có focus nhìn thấy** (`Composer.tsx`): textarea có `outline-none` mà không có vòng thay thế. Thêm `focus-visible:ring-2 ring-primary/40` theo đúng mẫu focus của input trong hệ thống.
5. **`prefers-reduced-motion`** (`styles/index.css`): quy tắc chung đã rút thời lượng về 0,01ms, nhưng hoạt ảnh lặp vô hạn (skeleton `animate-pulse`, chấm "đang gõ", spinner) vẫn chạy lặp liên tục ở 0,01ms. Thêm `animation-iteration-count: 1` để chúng dừng hẳn.

## Đã rà, đạt, không sửa
- **Tương phản 4.5:1 sáng/tối:** axe `color-contrast` không báo ở cả 64 lượt. Chữ phụ tối `#A8A29A` đã sửa từ GĐ5.
- **Nhãn cho nút chỉ có icon:** axe `button-name` và `link-name` không báo. Thanh phòng học, nút micro, ✕ đóng ngăn, tài liệu nguồn đều có `aria-label`.
- **Focus ring:** input, select, nút, tab và chip trích dẫn đều có `focus-visible:ring-2 ring-primary/40`; ngoài ra có `:focus-visible` chung trong `index.css`. Các `outline-none` còn lại thuộc vùng nhận focus bằng chương trình (`main`, `TabsContent`, `Dialog` content, khung lỗi bước đặt lịch) hoặc có viền `primary` sẵn (ô chữ trên bảng trắng).
- **Thời lượng chuyển động:** 150–250ms, đúng token, không có thời lượng > 300ms.
- **Bốn trạng thái của trang:** các trang đã có skeleton, rỗng và lỗi kèm thử lại từ GĐ5/GĐ7/GĐ8, có test vitest MSW.
- **Lỗi form:** báo ngay dưới trường qua `FormField` + `aria-describedby`; lỗi bước đặt lịch nhận focus.
- **Biểu đồ:** web hiện không có biểu đồ. Số liệu admin (tài chính, trợ giảng AI) trình bày bằng ô số + bảng `<table>` có `caption`, đúng gợi ý "bảng là phương án truy cập chính" của `--domain chart`. Trạng thái luôn có chữ, không chỉ dựa vào màu (`StatusBadge`).
- **CLS:** ảnh đại diện vẽ SVG kích thước cố định; skeleton đúng hình; font tự host (`@fontsource`). Chưa đo CLS bằng Lighthouse.

## Ngoại lệ có chủ đích (vẫn < 44px)
- "Bỏ qua, tới nội dung chính": chỉ hiện khi dùng bàn phím, không phải mục tiêu chạm.
- Tên gia sư trong thẻ (23px): liên kết có lớp `after:absolute inset-0` phủ cả thẻ, nên vùng bấm thực là cả thẻ.
- Radio 20px ở bước 1 đặt lịch: nằm trong `<label>` thẻ lựa chọn cao ≥ 64px, bấm đâu trên thẻ cũng chọn.

## Còn tồn tại
- **Chưa rà:** trang thanh toán và trang kết quả thanh toán. Hai trang này chỉ chạy qua trong E2E đặt lịch/CSP, chưa có lượt đo axe riêng ở 390.
- **Không đổi màn hình đã chuẩn:** màn hình ≥ 640px giữ nút 36px, đạt mức WCAG 2.2 AA 24px.
- **Chưa đo:** Lighthouse/CLS và Dynamic Type (phóng chữ 200%).
- **Mobile Flutter chưa rà:** máy dev không chạy được emulator, và `flutter_tester` bị Smart App Control chặn (xem `docs/PROGRESS.md`).

## Kiểm thử sau khi sửa
- `npm run lint`: sạch. `tsc -b`: sạch.
- vitest: 38 file, 407/407 xanh.
- Build: xanh.
- Playwright E2E: 49/49 xanh (API Docker, AI Fake, bí mật tạm).
- CSP trên bản build qua máy chủ mô phỏng Pages: 5/5 xanh.
