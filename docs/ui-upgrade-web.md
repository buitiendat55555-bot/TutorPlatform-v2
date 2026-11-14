# Nâng cấp giao diện web — nhật ký

Ngày 13–14/11/2026, nhánh `chat-luong-ra-soat-toan-he-thong`. Chuẩn bắt buộc: skill `ui-design-system` (token, Lora + Be Vietnam Pro, Phosphor, danh sách CẤM mục 2, chữ ký component mục 8). Không lấy màu, font hay style nào từ `ui-ux-pro-max`.

## Cách đo
- API chạy trong Docker từ mã đã commit (`git archive | docker build -f infra/Dockerfile.api`; ảnh "sau" và E2E dùng commit backend 17f535f), `AI__Provider=Fake`, cổng thanh toán giả lập, Postgres tạm (project compose `tpui`, cổng 5180/55434), mật khẩu demo/admin và khoá JWT sinh bằng `openssl rand`. Không nạp `web/.env.e2e`, không đọc `.env` thật.
- Web: Vite dev cổng 5174, `VITE_API_BASE_URL=http://localhost:5180`.
- Ảnh: script Playwright (scratchpad) chụp 1440×900 và 390×844, sáng và tối; lưu `docs/screenshots/nang-cap-ui/<màn>-<1440|390>-<sang|toi>-<truoc|sau>.png`. 18 màn: trang chủ, tìm gia sư, hồ sơ gia sư, đặt lịch (bước 1/2/3), thanh toán, kết quả thanh toán, lịch học, ví, tin nhắn, phòng học (sảnh + ngăn trợ giảng; thông tin phòng giả lập vì seed không có buổi đang mở), trợ giảng (chat, tài liệu, ôn tập), dashboard gia sư, admin. 72 ảnh trước + 72 ảnh sau.

## Tiến độ
- [x] Đã sửa: trang chủ, thẻ gia sư + tìm gia sư, hồ sơ gia sư, tóm tắt đặt lịch, ví (dòng giao dịch), kết quả thanh toán (kèm mục 6).
- [ ] Chưa sửa (có ảnh trước/sau để đối chiếu; khác biệt chỉ là avatar và ký hiệu ₫): lịch học, tin nhắn, phòng học, trợ giảng, dashboard gia sư, admin.

## Đã đổi gì và vì sao

### Nền chung
- Ký hiệu `₫` trong chữ serif: thêm họ font `TP Dong` (`@font-face` chỉ phủ U+20AB bằng Be Vietnam Pro tự host) đứng đầu `--font-serif` trong `tokens.css`. Lý do: glyph `₫` của Lora (đ gạch chân đậm) lấn át con số ở cỡ lớn (ảnh `vi-1440-sang-truoc`). Bản đầu tách `₫` thành `<span>` làm hỏng 6 test `getByText` nên đã bỏ; cách unicode-range giữ nguyên một nút văn bản. Không thêm font mới.
- `index.css`: utility `bg-ruled` — giấy kẻ dòng bằng vạch ngang 1px màu `border` (70 %) cách 2rem, cho motif "sổ ghi chép" (skill mục 8). Là hoạ tiết kẻ dòng, không phải nền gradient màu. Hiện dùng ở hero và khối trợ giảng của trang chủ.
- `main.tsx`: nạp thêm Lora italic (tự host) cho phần nhấn tiêu đề.

### Trang chủ (`HomePage.tsx`, `Illustrations.tsx`, `public.ts`)
- Trước: minh hoạ bàn học nhỏ trong ô `primary-soft` phẳng; khối AI còn câu "Đang hoàn thiện, sẽ có trong bản tiếp theo" đã lỗi thời.
- Sau: tiêu đề 56px có phần nhấn "gia sư thật" in nghiêng Lora màu `primary`; dưới ô tìm nhanh là 3 cam kết có thật (escrow, hoàn 100 %, AI chạy trên máy), không có số liệu. Cột phải là "tờ giấy" kẻ dòng với vạch lề `highlight/50` và minh hoạ nét đơn sắc mới `StudyCornerIllustration` (cửa sổ, cây, laptop, vở, ghế), lệch 1rem ra ngoài lưới; thẻ gia sư thật (từ API) nổi chồng mép trái dưới. Khối AI: 3 điểm đánh số serif, nút "Mở trợ giảng" tới `/tro-giang`.

### Thẻ gia sư + tìm gia sư (`TutorCard.tsx`, `Avatar.tsx`, `SearchPage.tsx`)
- Trước: 12 gia sư gần như cùng một chân dung, giá sans, "Xem hồ sơ" tĩnh.
- Sau: `Avatar` chọn theo hash id thêm nền (`primary-soft`/`muted`), cổ áo, kính, có viền `ring-border`; vẫn không dùng chữ viết tắt. Thẻ hàng: ảnh 112px, giá/giờ serif `tabular-nums` căn phải, "Xem hồ sơ" có mũi tên và sáng `primary-soft` khi rê cả thẻ (200ms, không phóng to). Thẻ ô: mũi tên hiện khi rê/focus. Số kết quả lên serif 22px.

### Hồ sơ gia sư (`TutorProfilePage.tsx`)
- Sau: nhãn "Hồ sơ đã được duyệt" (đúng sự thật: chỉ hồ sơ admin duyệt mới công khai), tên serif 36/48px, dải 3 ô đánh giá / kinh nghiệm / hình thức; thẻ đặt lịch có vạch `primary`, học phí serif, ghi chú escrow ngăn bằng viền đứt.

### Đặt lịch và ví (`BookingSummary.tsx`, `TransactionList.tsx`)
- Tóm tắt đặt lịch: vạch `primary` trên, tổng tiền serif sau đường đứt nét — cùng họ "biên lai" với thẻ số dư ví. Lưới tuần giữ nguyên (đã đúng chữ ký: ô trống viền đứt, ô chọn nền `primary`).
- Ví dưới 768px: mỗi giao dịch còn 3 dòng (ngày + trạng thái; nội dung + số tiền; số dư sau), số tiền thẳng cột phải; rê chuột có nền nhẹ 150ms.

### Kết quả thanh toán (`PaymentResultPage.tsx`, `PaymentOutcome.tsx`) — mục 6
- Client sinh lại từ API dựng ở commit backend 17f535f: `PaymentDto` có `outcome` và `bookingStatus`.
- `status=Succeeded` + `outcome=CreditedToWallet`: tiêu đề "Đã nạp vào ví", nêu số tiền, "Trạng thái lịch: …", nút "Đặt lại" và "Xem ví"; không còn "Thanh toán thành công" hay link tới lịch. Thêm 2 test vitest.
- Khối kết quả thành biên lai trên `surface` với vạch màu theo kết quả.

## Tự chấm theo danh sách CẤM (sau khi sửa)
- Gradient / blob / glass: không có.
- Bo góc và bóng đồng loạt: thẻ 12px, nút 8px, ảnh 16px; bóng chỉ ở thẻ gia sư nổi trên hero.
- Lưới 3 thẻ icon tròn: không có; 3 cam kết ở hero là danh sách chữ có dấu kiểm.
- Icon Phosphor, không emoji, không icon trong ô màu lặp lại.
- Font Lora + Be Vietnam Pro, tiêu đề căn trái.
- Không số liệu bịa, không ảnh stock. Không thêm ảnh ngoài nên `docs/credits.md` không đổi.

## Điều chưa ưng / chưa làm
- Chưa nâng cấp: lịch học, tin nhắn, phòng học, trợ giảng (vùng hội thoại chưa dùng `bg-ruled`), dashboard gia sư, admin. Dashboard gia sư và admin còn thưa.
- Thẻ gia sư chưa có "khung giờ trống gần nhất" (chữ ký mục 8): `TutorSummaryDto` không trả lịch rảnh, cần backend.
- Avatar vẫn là hình vẽ vì API chưa có `avatarUrl`; hero dùng minh hoạ nét thay ảnh thật.
- Trang chủ có 3 loại điểm nhấn cam (gạch eyebrow, vạch lề tờ giấy, sao đánh giá) — nếu áp chặt quy tắc 1–2 chỗ thì nên bỏ vạch lề.
- Nút "Đặt lại" ở màn "Đã nạp vào ví" dẫn tới tìm gia sư, chưa về đúng gia sư cũ (DTO không có `tutorId`).
- Commit ee13718 (trang chủ) chứa bản `Money` tách span làm 6 test vitest đỏ; đã sửa ở b7f6753.
- Skill `ui-design-system` chưa được cập nhật để ghi `bg-ruled` và `TP Dong`.
- Chưa chạy `search.py` của `ui-ux-pro-max`; phần soát chỉ gồm axe, cuộn ngang và soi ảnh.
- Ảnh chụp cả trang ở 390px có thanh dính đáy nằm giữa ảnh (do cách chụp, không phải lỗi bố cục).

## Kiểm thử (14/11/2026, sau commit cuối về mã)
- `npm run lint`: sạch. `prettier --check src`: sạch. `tsc -b`: sạch.
- vitest: 38 tệp, 409/409.
- `npm run build`: thành công.
- Playwright E2E: 49/49 (API Docker ở 17f535f, AI Fake, bí mật tạm).
- `e2e:pages` (CSP): 5/5.
- axe (wcag2a/2aa/21a/21aa/22aa, mọi mức độ): 0 vi phạm / 52 lượt (13 trang × 1440/390 × sáng/tối); không trang nào cuộn ngang. Trang kết quả thanh toán chỉ được đo ở trạng thái "thiếu mã giao dịch"; trang thanh toán chưa đo axe riêng.
