# Đối chiếu video giới thiệu với tính năng nổi bật (Đợt 21)

Video: `C:\DoAn\video-gioi-thieu\GiaSuViet-gioi-thieu.mp4` (không vào git). Kịch bản: `tools/video/scenes.mjs`.
Cột "Trước Đợt 21" là bản 10,01 phút của Đợt 19. Cột "Đợt 21" là bản dựng lại.

| # | Tính năng | Trước Đợt 21 | Đợt 21 | Cảnh |
|---|---|---|---|---|
| 1 | Giao diện "Vở ô li" sáng/tối + logo | Có: trang chủ, đổi sáng ↔ tối; logo ở góc mọi cảnh và thẻ mở đầu | Giữ | 00, 01 |
| 2 | Tìm gia sư bằng câu tự nhiên → đặt lịch → thanh toán VNPay | Có (cổng giả lập, lời đọc nói rõ không có tiền thật) | Giữ | 02 |
| 3 | Phòng học 1-1: mức hiểu bài | Có (Đã hiểu → thanh mức hiểu bài bên gia sư) | Giữ | 03 |
| 4 | Nút Đã hiểu / **Chậm lại** / **Giơ tay** | Thiếu: chỉ bấm Đã hiểu; Chậm lại, Giơ tay chỉ thấy nút | **Đã quay thêm** (6/6 nhịp): bấm Chậm lại (gia sư thấy số lần), Giơ tay (gia sư thấy tên) | 03b |
| 5 | Giải lao có chuông | Có (đồng hồ đồng bộ, bài Nhìn xa; máy ảo tắt âm nên chuông không nghe được, lời đọc nói "máy reo, rung") | Giữ | 03 |
| 6 | Bảng trắng **ký hiệu toán** | Thiếu một phần: gõ "Δ = b² − 4ac" bằng bàn phím, chưa thấy bảng ký hiệu | **Đã quay thêm**: chèn Δ, ≥ từ bảng ký hiệu, chữ hiện trên máy học viên | 03, 03b |
| 7 | Lời giảng Whisper | Có | Đã quay lại cùng cảnh 04 | 04 |
| 8 | "Em chưa hiểu" | Có | Đã quay lại cùng cảnh 04 | 04 |
| 9 | Kiểm tra nhanh trong lớp (quiz) | Có, nhưng câu 3B có lúc cụt ("Δ ≥" thiếu vế) | **Đã quay lại** bằng 7B mặc định: "Phương trình x² − 6x + 9 = 0 có nghiệm khi nào?", 4 lựa chọn đủ ý; soạn 64 s (tua, ghi thời gian thật). Sửa gốc lỗi "Δ ≥ không" ở backend | 04 |
| 10 | Tạo bài ôn từ buổi học | Có | Giữ | 05 |
| 11 | Lớp nhóm | Có | Giữ | 06 |
| 12 | Mời khách bằng QR | Có (khoá máy chiếu được làm mờ) | Giữ | 07 |
| 13 | Quiz kiểu Kahoot + bảng xếp hạng | Có (khách trả lời, bảng xếp hạng trên máy chiếu) | Giữ | 07 |
| 14 | Hỏi đáp ẩn danh | Có | Giữ | 07 |
| 15 | Bình chọn nhanh | Có | Giữ | 07 |
| 16 | Màn trình chiếu | Có | Giữ | 07 |
| 17 | Chụp bài, gợi ý từng bước, nhãn **"đã kiểm"** | Thiếu ý chính: ảnh phương trình bậc hai luôn ra "chưa chắc" | **Vẫn thiếu**: định quay lại bằng bài hình chữ nhật nhưng máy mất ổ D: (model Ollama + máy ảo) giữa chừng. Video dùng bản quay Đợt 19 (nhãn "Máy chưa chắc") | 08 |
| 18 | Hỏi bằng giọng nói | Có | Giữ (bản Đợt 19) | 08 |
| 19 | Học tập trung | Có | Giữ | 09 |
| 20 | Thẻ ôn (Leitner) | Có | Giữ | 09 |
| 21 | Huy hiệu / chuỗi ngày | Có (màn Thành tích) | Giữ | 09 |
| 22 | Widget "Buổi học tới" | Có | Giữ | 09 |
| 23 | **Web quản trị** | Thiếu | **Đã quay thêm** (3/3 nhịp) (Playwright, phiên đăng nhập nạp sẵn, không quay màn đăng nhập): tổng quan + dòng tiền 30 ngày, duyệt gia sư, tài chính | 09b |
| 24 | Kiểm thử | Có (thẻ số liệu) | Cập nhật: Unit 2247 (Đợt 21), Integration 1151, AiEval 49, mobile 1235, web 694 | 10 |

## Kết quả (2026-12-20)

- Đủ **23/24** mục. Còn thiếu mục 17 (nhãn "đã kiểm"), chờ cắm lại ổ D: để quay lại cảnh 08.
- Video dài **10,75 phút** (≤ 11 phút), 14 cảnh, 11 bước.
- Chi tiết: `docs/BAO-CAO-DOT-21.md`.
