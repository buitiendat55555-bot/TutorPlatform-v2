# Nâng cấp giao diện web — nhật ký

Ngày 13–14/11/2026, nhánh `chat-luong-ra-soat-toan-he-thong`. Chuẩn bắt buộc: skill `ui-design-system` (token, Lora + Be Vietnam Pro, Phosphor, danh sách CẤM mục 2, chữ ký component mục 8). Không lấy màu, font hay style nào từ `ui-ux-pro-max`.

## Cách đo
- API chạy trong Docker từ mã đã commit (`git archive | docker build -f infra/Dockerfile.api`; ảnh "sau" và E2E dùng commit backend 17f535f), `AI__Provider=Fake`, cổng thanh toán giả lập, Postgres tạm (project compose `tpui`, cổng 5180/55434), mật khẩu demo/admin và khoá JWT sinh bằng `openssl rand`. Không nạp `web/.env.e2e`, không đọc `.env` thật.
- Web: Vite dev cổng 5174, `VITE_API_BASE_URL=http://localhost:5180`.
- Ảnh: script Playwright (scratchpad) chụp 1440×900 và 390×844, sáng và tối; lưu `docs/screenshots/nang-cap-ui/<màn>-<1440|390>-<sang|toi>-<truoc|sau>.png`. 18 màn: trang chủ, tìm gia sư, hồ sơ gia sư, đặt lịch (bước 1/2/3), thanh toán, kết quả thanh toán, lịch học, ví, tin nhắn, phòng học (sảnh + ngăn trợ giảng; thông tin phòng giả lập vì seed không có buổi đang mở), trợ giảng (chat, tài liệu, ôn tập), dashboard gia sư, admin. 72 ảnh trước + 72 ảnh sau.

## Tiến độ
- [x] Lượt 1: trang chủ, thẻ gia sư + tìm gia sư, hồ sơ gia sư, tóm tắt đặt lịch, ví, kết quả thanh toán (kèm mục 6).
- [x] Lượt 2: lịch học, trợ giảng, bỏ vạch lề trang chủ, "Đặt lại" về đúng gia sư, chạy `search.py`, axe cho thanh toán + kết quả.
- [x] Đã soát, không sửa (lý do ở mục "Lượt 2"): tin nhắn, phòng học, dashboard gia sư, admin.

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

### Lượt 2 (14/11)
- **Lịch học** (`BookingRow.tsx`): ô ngày thành "trang lịch" có dải thứ nền `primary-soft` (buổi đã qua: `muted`); giờ học in đậm màu chữ chính vì trước đó giờ chìm trong dòng chữ phụ; dòng có nền nhẹ khi rê. Không nhóm theo ngày: ô ngày đã mang thông tin này, nhóm thêm sẽ lặp và đổi cấu trúc danh sách mà test đang dựa vào.
- **Trợ giảng** (`AssistantThread.tsx`, `AssistantPage.tsx`): câu hỏi thành đề mục serif 18px (kiểu sổ ghi chép); ở màn hẹp cột trái bị ẩn khi mở hội thoại nên nhãn "Chạy trên máy · không gửi dữ liệu ra ngoài" trước đây biến mất — nay hiện ngay dưới tiêu đề hội thoại. Trích dẫn `[n]` và khối trả lời trên "giấy" đã đúng chữ ký, giữ nguyên. Không phủ `bg-ruled` lên vùng hội thoại vì vạch kẻ chạy sau chữ đề mục làm khó đọc. Ảnh mới `tro-giang-thread-*-sau.png` (hội thoại có câu trả lời từ AI Fake; không có ảnh "trước" tương ứng).
- **Trang chủ**: bỏ vạch lề `highlight` trên tờ giấy; điểm nhấn cam còn gạch eyebrow và sao đánh giá.
- **Đã nạp vào ví**: "Đặt lại" tra `tutorId` qua `GET /api/bookings/{id}` (API sẵn có, học viên là chủ lịch) và dẫn tới `/dat-lich/{tutorId}`; chưa tra được thì về tìm gia sư. Test vitest đã cập nhật.
- **Tin nhắn — không sửa**: bong bóng theo đúng thiết kế §4.14 (của mình `primary-soft`, đối phương `surface` viền, góc phía người gửi 4px, giờ theo nhóm 5 phút); đây là chat người–người nên bong bóng là hợp lý, chỉ trợ giảng mới cấm.
- **Phòng học — không sửa**: thanh điều khiển, bảng trắng và ngăn trợ giảng đúng token, không vi phạm mục CẤM.
- **Dashboard gia sư, admin — không sửa**: số liệu đã serif `tabular-nums`, lưới chặt. Còn thưa ở 1440px vì dữ liệu seed ít; không thêm ô số liệu khi API chưa có số thật.

### Rà bằng `ui-ux-pro-max` (`search.py --domain ux`, chạy qua Docker `python:3-slim`)
| Truy vấn | Gợi ý chính | Đối chiếu |
|---|---|---|
| focus visible keyboard | vòng focus cho mọi điều khiển, không bỏ outline | Đạt: link kéo giãn của thẻ gia sư, nút mới đều có `focus-visible:ring-2 ring-primary/40` |
| touch target size | web theo WCAG 24×24, native 44/48 | Đạt: nút mới dùng `Button` (44px ở màn hẹp) |
| empty state action | thông điệp + hành động | Không đổi trạng thái rỗng trong đợt này |
| reduced motion animation | tôn trọng `prefers-reduced-motion`, 1–2 phần tử chuyển động | Đạt: chỉ thêm transition màu/opacity 150–200ms, quy tắc chung trong `index.css` vẫn áp |
| loading skeleton feedback | skeleton giữ bố cục | Đã chỉnh skeleton thẻ gia sư theo kích thước ảnh mới 112px |
| hover feedback transition | không dựa riêng vào hover cho hành động chính | Đạt: mũi tên ở thẻ ô chỉ trang trí, cả thẻ vẫn là link; cũng hiện khi focus |

Không có gợi ý nào đòi sửa thêm. Không lấy màu, font hay style từ skill này.

## Điều chưa ưng / chưa làm
- Thẻ gia sư chưa có "khung giờ trống gần nhất" (chữ ký mục 8): `TutorSummaryDto` không trả lịch rảnh, cần backend.
- Avatar vẫn là hình vẽ vì API chưa có `avatarUrl`; hero dùng minh hoạ nét thay ảnh thật.
- Commit ee13718 (trang chủ) chứa bản `Money` tách span làm 6 test vitest đỏ; đã sửa ở b7f6753.
- Skill `ui-design-system` CHƯA được cập nhật: tệp trong `.claude/skills/` là chỉ dẫn cho agent, cần người dùng trực tiếp đồng ý mới sửa. Đề xuất thêm vào mục 9 (Web): "utility `bg-ruled` (giấy kẻ dòng, vạch 1px màu `border`, chỉ cho motif sổ ghi chép); họ font `TP Dong` đứng đầu `--font-serif`, chỉ phủ U+20AB để ký hiệu ₫ dùng glyph Be Vietnam Pro".
- Ảnh chụp cả trang ở 390px có thanh dính đáy nằm giữa ảnh (do cách chụp, không phải lỗi bố cục).

## Kiểm thử (14/11/2026, sau commit mã cuối e33a0ec)
- `npm run lint`: sạch. `prettier --check src`: sạch. `tsc -b`: sạch.
- vitest: 38 tệp, 409/409.
- `npm run build`: thành công.
- Playwright E2E: 49/49 (API Docker ở 17f535f, AI Fake, bí mật tạm). `e2e:pages` (CSP): 5/5.
- axe (wcag2a/2aa/21a/21aa/22aa, mọi mức độ): 0 vi phạm / 52 lượt (13 trang × 1440/390 × sáng/tối), không trang nào cuộn ngang.
- axe trong luồng thật: trang thanh toán (lịch đang giữ chỗ), trang kết quả có mã giao dịch (thành công), hội thoại trợ giảng có câu trả lời — mỗi trang 4 biến thể, không vi phạm nào được báo. Trạng thái "Đã nạp vào ví" chỉ có test vitest, chưa đo axe trên trình duyệt.
