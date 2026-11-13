# Nâng cấp giao diện web — nhật ký

Ngày bắt đầu 13/11/2026, nhánh `chat-luong-ra-soat-toan-he-thong`. Chuẩn bắt buộc: skill `ui-design-system` (token, Lora + Be Vietnam Pro, Phosphor, danh sách CẤM mục 2, chữ ký component mục 8). `ui-ux-pro-max` chỉ dùng để soát UX/truy cập/trạng thái/chuyển động, không lấy màu/font/style.

## Cách đo
- API chạy trong Docker từ `HEAD` (`git archive | docker build -f infra/Dockerfile.api`), `AI__Provider=Fake`, cổng thanh toán giả lập, Postgres tạm (project compose `tpui`, cổng 5180/55434), mật khẩu demo/admin và khoá JWT tự sinh bằng `openssl rand`. Không nạp `web/.env.e2e`, không đọc `.env` thật.
- Web: Vite dev cổng 5174, `VITE_API_BASE_URL=http://localhost:5180`.
- Ảnh: script Playwright riêng (scratchpad) chụp 1440×900 và 390×844, sáng và tối, cả trang; lưu `docs/screenshots/nang-cap-ui/<màn>-<1440|390>-<sang|toi>-<truoc|sau>.png`. Màn: trang chủ, tìm gia sư, hồ sơ gia sư, đặt lịch (bước 1/2/3), thanh toán, kết quả thanh toán, lịch học, ví, tin nhắn, phòng học (sảnh + ngăn trợ giảng; thông tin phòng giả lập vì seed không có buổi đang mở), trợ giảng (chat, tài liệu, ôn tập), dashboard gia sư, admin.

## Tiến độ
- [x] Dựng môi trường, chụp ảnh TRƯỚC.
- [ ] Trang chủ
- [ ] Thẻ gia sư + tìm gia sư
- [ ] Hồ sơ gia sư
- [ ] Đặt lịch
- [ ] Ví
- [ ] Lịch học, tin nhắn, phòng học, trợ giảng, dashboard gia sư, admin
- [ ] Kết quả thanh toán: `outcome=CreditedToWallet` (mục 6, backend 17f535f)
- [ ] Chụp ảnh SAU, lint/tsc/vitest/build/e2e/axe

## Đã đổi gì và vì sao

### Nền chung
- `Money`: ký hiệu `₫` tách thành `<span>` chữ sans, cỡ 0,72em. Lý do: ở ví và thẻ gia sư số tiền dùng Lora cỡ lớn, glyph `₫` của Lora (chữ đ gạch chân đậm) lấn át con số (ảnh `vi-1440-sang-truoc`). `textContent` không đổi nên test/E2E giữ nguyên.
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

## Điều chưa ưng / chưa làm
(điền cuối)
