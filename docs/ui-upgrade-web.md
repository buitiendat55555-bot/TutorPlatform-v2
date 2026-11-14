# Nâng cấp giao diện web — nhật ký

Ngày bắt đầu 13/11/2026, nhánh `chat-luong-ra-soat-toan-he-thong`. Chuẩn bắt buộc: skill `ui-design-system` (token, Lora + Be Vietnam Pro, Phosphor, danh sách CẤM mục 2, chữ ký component mục 8). `ui-ux-pro-max` chỉ dùng để soát UX/truy cập/trạng thái/chuyển động, không lấy màu/font/style.

## Cách đo
- API chạy trong Docker từ `HEAD` (`git archive | docker build -f infra/Dockerfile.api`), `AI__Provider=Fake`, cổng thanh toán giả lập, Postgres tạm (project compose `tpui`, cổng 5180/55434), mật khẩu demo/admin và khoá JWT tự sinh bằng `openssl rand`. Không nạp `web/.env.e2e`, không đọc `.env` thật.
- Web: Vite dev cổng 5174, `VITE_API_BASE_URL=http://localhost:5180`.
- Ảnh: script Playwright riêng (scratchpad) chụp 1440×900 và 390×844, sáng và tối, cả trang; lưu `docs/screenshots/nang-cap-ui/<màn>-<1440|390>-<sang|toi>-<truoc|sau>.png`. Màn: trang chủ, tìm gia sư, hồ sơ gia sư, đặt lịch (bước 1/2/3), thanh toán, kết quả thanh toán, lịch học, ví, tin nhắn, phòng học (sảnh + ngăn trợ giảng; thông tin phòng giả lập vì seed không có buổi đang mở), trợ giảng (chat, tài liệu, ôn tập), dashboard gia sư, admin.

## Tiến độ
- [x] Ảnh TRƯỚC (72 ảnh web) và SAU (72 ảnh) cho 18 màn × 1440/390 × sáng/tối.
- [x] Đã sửa: trang chủ, thẻ gia sư + tìm gia sư, hồ sơ gia sư, tóm tắt đặt lịch, ví (dòng giao dịch), kết quả thanh toán (kèm mục 6).
- [ ] Chưa sửa (chỉ chụp trước/sau để đối chiếu, khác biệt duy nhất là avatar và ký hiệu ₫): lịch học, tin nhắn, phòng học, trợ giảng, dashboard gia sư, admin.

## Đã đổi gì và vì sao

### Nền chung
- Ký hiệu `₫` trong chữ serif: thêm họ font `TP Dong` (`@font-face` phủ riêng U+20AB bằng Be Vietnam Pro tự host) đứng đầu `--font-serif`. Lý do: glyph `₫` của Lora (đ gạch chân đậm) lấn át con số ở cỡ lớn (ảnh `vi-1440-sang-truoc`). Bản đầu tách `₫` thành `<span>` làm hỏng 6 test `getByText` nên đã bỏ; cách unicode-range giữ nguyên một nút văn bản. Đây là thay đổi token (`tokens.css`), không thêm font mới.
- `index.css`: thêm utility `bg-ruled` — giấy kẻ dòng bằng vạch ngang màu `border` (70 %) cách 2rem. Đây là hoạ tiết cho motif "sổ ghi chép" (skill mục 8), không phải gradient màu; dùng cho hero, khối trợ giảng và vùng hội thoại trợ giảng.
- `main.tsx`: nạp thêm Lora italic (tự host) cho phần nhấn tiêu đề.

### Trang chủ (`HomePage.tsx`, `Illustrations.tsx`, `public.ts`)
- Trước: minh hoạ bàn học nhỏ trong ô `primary-soft` phẳng, thẻ gia sư nổi dính góc phải; khối AI có câu "Đang hoàn thiện, sẽ có trong bản tiếp theo" đã lỗi thời (GĐ7 xong).
- Sau: tiêu đề 56px có phần nhấn "gia sư thật" in nghiêng Lora màu `primary` (phân cấp serif); dưới ô tìm nhanh là 3 cam kết thật (escrow, hoàn 100 %, AI chạy trên máy) — không bịa số liệu. Cột phải là "tờ giấy" kẻ dòng (`bg-surface` + `bg-ruled`, vạch lề dọc `highlight/50` — điểm nhấn cam thứ 2 và cuối của màn) với minh hoạ góc học tập mới `StudyCornerIllustration` (cửa sổ, nắng, cây, laptop, vở, ghế), lệch nhịp −1rem so với mép lưới; thẻ gia sư thật nổi chồng lên mép trái dưới. Khối AI: 3 điểm đánh số serif, nút "Mở trợ giảng" thật tới `/tro-giang`, minh hoạ sổ đặt trên giấy kẻ dòng.
- Ảnh: `trang-chu-{1440,390}-{sang,toi}-{truoc,sau}.png`.

### Thẻ gia sư + tìm gia sư (`TutorCard.tsx`, `Avatar.tsx`, `SearchPage.tsx`)
- Trước: 12 gia sư cùng một chân dung (4 kiểu tóc, cùng nền), giá sans, "Xem hồ sơ" tĩnh.
- Sau: `Avatar` chọn theo hash id thêm nền (`primary-soft`/`muted`), cổ áo (3), kính — mỗi người một dáng, có `ring-1 ring-border` để khung ảnh rõ trên `surface`; vẫn không dùng chữ viết tắt (API chưa có `avatarUrl`). Thẻ dạng hàng: ảnh 112px, giá/giờ serif 28px `tabular-nums` căn phải (cùng giọng với thẻ số dư ví), "Xem hồ sơ" có mũi tên và sáng `primary-soft` khi rê cả thẻ (`group-hover`, 200ms); chip môn nền `background` để tách khỏi thẻ. Thẻ dạng ô (trang chủ): mũi tên góc phải hiện khi rê/focus. Số kết quả "12 gia sư phù hợp" lên serif 22px cho phân cấp rõ.
- Ảnh: `tim-gia-su-*`, `trang-chu-*`.

### Hồ sơ gia sư ()
- Trước: tên + một dòng chữ phụ, thẻ giá phẳng.
- Sau: nhãn "Hồ sơ đã được duyệt" (đúng sự thật: chỉ hồ sơ admin duyệt mới công khai), tên serif 36/48px, dải 3 ô đánh giá / kinh nghiệm / hình thức; thẻ đặt lịch có vạch , học phí serif 36px, ghi chú escrow ngăn bằng viền đứt (kiểu vé). Ảnh .

### Đặt lịch và ví (, )
- Tóm tắt đặt lịch: vạch  trên, tổng tiền serif 28px sau đường đứt nét — cùng họ "biên lai" với thẻ số dư ví. Lưới tuần giữ nguyên (đã đúng chữ ký: ô trống viền đứt, ô chọn nền ).
- Ví < 768px: mỗi giao dịch từ 5 dòng rời còn 3 dòng (ngày + trạng thái; nội dung + số tiền; số dư sau), số tiền luôn thẳng cột phải; rê chuột có nền nhẹ 150ms. Ảnh , .

### Kết quả thanh toán (, ) — mục 6
- Client sinh lại từ API dựng ở commit backend 17f535f:  có  và .
-  + : tiêu đề "Đã nạp vào ví", nêu số tiền, "Trạng thái lịch: …", nút "Đặt lại" (tới tìm gia sư, vì DTO không có tutorId) và "Xem ví"; không còn "Thanh toán thành công" hay link tới lịch. Thêm 2 test vitest.
- Khối kết quả thành biên lai trên  với vạch màu theo kết quả. Ảnh .

## Tự chấm theo danh sách CẤM (sau khi sửa)
- Gradient/blob/glass: không có.  là vạch kẻ 1px màu , không phải nền gradient màu.
- Bo góc/bóng đồng loạt: thẻ 12px, nút 8px, ảnh 16px; bóng chỉ ở thẻ gia sư nổi trên hero.
- Lưới 3 thẻ icon tròn: không có; 3 cam kết ở hero là danh sách chữ có dấu kiểm.
- Icon: Phosphor; không emoji; không icon trong ô màu lặp lại.
- Font: Lora (thêm italic) + Be Vietnam Pro; tiêu đề căn trái.
- Số liệu bịa / ảnh stock: không có. Không thêm ảnh ngoài nên  không đổi.
-  ≤ 2 chỗ/màn: trang chủ dùng gạch eyebrow + vạch lề tờ giấy, cộng sao đánh giá trong thẻ gia sư (sao là ngoại lệ đã có từ trước) — sát ngưỡng, xem mục dưới.

## Điều chưa ưng / chưa làm
- Chưa nâng cấp: lịch học, tin nhắn, phòng học, trợ giảng (vùng hội thoại chưa dùng ), dashboard gia sư, admin. Các màn này vốn đã đúng token, nhưng dashboard gia sư và admin còn thưa.
- Thẻ gia sư chưa có "khung giờ trống gần nhất" (chữ ký mục 8):  không trả lịch rảnh, cần backend.
- Avatar vẫn là hình vẽ vì API chưa có ; hero dùng minh hoạ nét thay ảnh thật.
- Trang chủ: điểm nhấn cam xuất hiện 3 loại (eyebrow, vạch lề, sao) — nếu chặt theo quy tắc 1–2 chỗ thì nên bỏ vạch lề.
- Nút "Đặt lại" ở màn "Đã nạp vào ví" dẫn tới tìm gia sư chứ chưa về đúng gia sư cũ.
- Commit ee13718 (trang chủ) chứa bản  tách span làm 6 test vitest đỏ; đã sửa ở b7f6753.
- Chưa chạy lại  ; chỉ đo axe + cuộn ngang.

## Kiểm thử
(điền bên dưới)
