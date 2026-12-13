# Những chỗ nhóm phải tự bổ sung trước khi nộp

Lập ở Đợt 14 (2026-12-13), sau khi đọc lại toàn bộ `docs/bao-cao-do-an/` theo cách một giảng viên chấm bài. Claude không tự điền những mục dưới đây: chúng là thông tin cá nhân, ý kiến riêng của nhóm, hoặc dữ liệu nhóm chưa tự kiểm chứng.

## 1. Thông tin cá nhân và hình thức

| Mục | Vị trí |
|---|---|
| Trang bìa: tên trường, khoa, tên đề tài, họ tên và mã số sinh viên, lớp, giảng viên hướng dẫn, nơi và năm | Đầu cuốn báo cáo |
| Lời cảm ơn | Đầu cuốn; chỗ giữ trong `chuong-5-ket-luan.md` §5.4 |
| Lời cam đoan, nếu trường yêu cầu | Đầu cuốn |
| Nhận xét của giảng viên hướng dẫn và giảng viên phản biện | Theo biểu mẫu của trường |
| Ngày hoàn thành | `chuong-5-ket-luan.md` §5.4 |
| Slide 1: tên đề tài, nhóm, giảng viên hướng dẫn, ngày bảo vệ | `SLIDE-BAO-VE.md` |
| Slide cuối: lời cảm ơn | `SLIDE-BAO-VE.md` |
| Video demo quay sẵn, dự phòng khi máy ảo hoặc mạng gặp sự cố | `SLIDE-BAO-VE.md` |
| Đối chiếu định dạng với mẫu khoa phát. Bản Word đã dàn sẵn: font, lề, giãn dòng, đánh số trang/hình/bảng, mục lục và danh mục tự động, sơ đồ thành ảnh | `C:\DoAn\BaoCao-GiaSuViet.docx`, sinh bằng `xuat-word/` |
| Điền mọi chỗ **[CẦN ĐIỀN]** tô vàng trong bản Word; khi mở tệp chọn cập nhật trường để có số trang chính xác | Bản Word |

## 2. Nội dung cần nhóm tự kiểm chứng

- **Khảo sát hệ thống tương tự (§1.5).** Bản nháp cố ý không nêu tên sản phẩm hay số liệu thị trường. Nhóm cần tự khảo sát 3–5 sản phẩm, ghi tên, tính năng, mô hình thu phí, ngày khảo sát và nguồn.
- **Tài liệu tham khảo** (`docs/bao-cao/tai-lieu-tham-khao.md`). Nhóm cần:
  - thêm ngày truy cập cho mọi nguồn trực tuyến;
  - đối chiếu lại số trang và năm của các bài báo [1]–[7], [10];
  - kiểm tra trường có bắt buộc kiểu IEEE hay không.
- **Cấu hình máy đo (§4.1).** Kiểm tra lại cấu hình máy là đúng máy dùng để đo: RTX 3050 Laptop 4 GB, 16 GB RAM.
- **Mật khẩu trên cloud.** `docs/QUET-BI-MAT.md` ghi rằng mật khẩu admin và demo trên cloud phải khác giá trị mẫu trong test. Nhóm cần tự xác nhận điều này trước khi public repo.

## 3. Đã sửa trong lần đọc lại (Đợt 14)

1. Chương 1 dẫn tới "mục 2.6.5" cho Gemini, nhưng đó là §2.5.6. Đã sửa.
2. Chương 1 ghi "13 đợt cải tiến"; thực tế có 14 đợt (Đợt 0–13). Đã sửa.
3. Chương 1 ghi ba chế độ trợ giảng là "gợi ý, giải thích, đáp án"; mã nguồn dùng "trả lời nhanh". Đã sửa cho khớp tên trong ứng dụng.
4. Chương 1 và Chương 5 ghi kiểm tra nhanh "soạn từ lời giảng". Thực tế nguồn gồm lời giảng, tài liệu và chữ trên bảng trắng; lớp nhóm dùng bảng trắng, như bước 10b của kịch bản demo. Đã sửa.
5. Chương 3 §3.7 ghi "release bắt buộc https" mà chưa nhắc ngoại lệ bản thử LAN của Đợt 13. Đã bổ sung.
6. Chương 5 nhắc "kịch bản demo tự động" hai lần trong cùng danh sách. Đã gộp làm một và thêm kết quả: tìm ra 4 lỗi.
7. Chương 5 §5.2 ghi "Em chưa hiểu" chỉ đạt 0,78 mà không nói rõ đó là số của 3B. Đã ghi thêm rằng 7B đạt 0,89.
8. Chương 5 §5.2, hạn chế "thử trên thiết bị thật": đã ghi rằng bản release mới chạy trên máy ảo x86_64, bản arm64 chưa chạy trên điện thoại.
9. Tài liệu tham khảo [8], [17] và [18] có trong danh mục nhưng chưa được trích trong bài. Đã trích ở §2.2.1, §2.5.2 và §2.7.

Các mục sau đã đối chiếu với mã nguồn và khớp:

- 26 ADR, 30 migration;
- chia đoạn RAG 1500/150 ký tự;
- `AiOutputGuard` giữ lại 40 ký tự;
- mô hình thị giác `qwen2.5vl:3b`, Whisper `ggml-base`;
- số test 5 059 = 2092 + 1137 + 37 + 1143 + 650;
- 332 ảnh golden;
- Recall@5 0,97;
- TTFT 7B 4,6 s và 3B 1,8 s;
- p95 38,4 ms.

Mọi tham chiếu "mục x.y" đều trỏ tới tiêu đề có thật, và mọi đường dẫn ảnh hay tệp trong báo cáo đều tồn tại.
