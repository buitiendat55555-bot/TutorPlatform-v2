# Xuất cuốn báo cáo ra Word

Gộp 5 chương `docs/bao-cao-do-an/chuong-*.md`, tài liệu tham khảo (`docs/bao-cao/tai-lieu-tham-khao.md`) và phụ lục (`docs/bao-cao/phu-luc-cai-dat.md`) thành một tệp `.docx`.

```bash
cd docs/bao-cao-do-an/xuat-word
npm ci
npm run so-do     # vẽ lại sơ đồ khi Chương 3 đổi (cần Playwright đã cài trong web/node_modules)
npm run build     # ghi C:\DoAn\BaoCao-GiaSuViet.docx; truyền đường dẫn khác: npm run build -- ra.docx
```

## Định dạng

Định dạng theo mẫu đồ án chuyên ngành HUTECH, cần đối chiếu lại với mẫu khoa phát:

- **Trang:** A4; lề trên 2 cm, dưới 2 cm, trái 3 cm, phải 2 cm.
- **Chữ thường:** Times New Roman 13, giãn dòng 1,5, căn đều hai bên, thụt dòng đầu 1 cm.
- **Tiêu đề chương:** "CHƯƠNG N. …", chữ hoa 14, căn giữa, sang trang mới. Mục x.y in đậm; mục x.y.z in đậm nghiêng.
- **Hình và bảng:**
  - đánh số theo chương ("Hình 3.1", "Bảng 4.2");
  - tên hình đặt dưới hình, tên bảng đặt trên bảng;
  - chữ trong bảng cỡ 12, hàng tiêu đề in đậm, lặp lại khi bảng sang trang.
- **Đánh số trang:** trang bìa không đánh số; phần đầu đánh số La Mã (i, ii…); từ Chương 1 đánh lại từ 1.
- **Mục lục, danh mục hình, danh mục bảng:** là trường tự động của Word.
  - Script điền sẵn số trang ước lượng.
  - Khi mở tệp, Word hỏi cập nhật trường; chọn **Yes** để có số trang chính xác.
  - Nếu sau đó thêm hoặc sửa nội dung, bấm chuột phải vào mục lục → Update Field → Update entire table.
- **Chỗ nhóm phải tự điền:** ghi **[CẦN ĐIỀN]** tô vàng, gồm:
  - trang bìa;
  - lời cam đoan, lời cảm ơn;
  - khảo sát hệ thống tương tự;
  - kết quả CI;
  - ngày truy cập tài liệu;
  - hai ảnh còn thiếu ở phụ lục.

## Nội dung bản Word khác bản Markdown

- **Bỏ các ghi chú chỉ dành cho bản nháp**, ví dụ "Bản nháp, cập nhật…" hay "đường dẫn ảnh tính từ…".
- **Sơ đồ không vẽ thẳng từ khối Mermaid trong chương.** Nhiều sơ đồ quá rộng để in, chữ còn 3–5 pt, nên được vẽ lại từ `so-do/`, cùng nội dung:
  - sơ đồ use case và kiến trúc vẽ tay bằng SVG theo ký hiệu UML (`*.svg.mjs`);
  - ERD tách 4 phần (`3-2a…d.mmd`);
  - sơ đồ tuần tự bỏ số thứ tự tự động.

  Ảnh ra nằm ở `../hinh/`.
- **Thêm 4 bộ ảnh chụp màn hình** (danh sách `extraFigures` trong `xuat-word.mjs`):
  - nhận diện sáng/tối ở §3.6;
  - công cụ lớp học ở §4.2.2;
  - chụp bài, tóm tắt, bài ôn ở §4.2.3;
  - bản release LAN ở §4.3.4.
- **Thêm danh mục từ viết tắt.**

## Kiểm tra bản in

Máy dev không có Word. Bản in được kiểm bằng LibreOffice chạy trong Docker: dựng PDF rồi xem từng trang.

- Phông thay thế là Liberation Serif, cùng số đo với Times New Roman.
- Số trang trong Word có thể lệch 1–2 trang, nên cần cập nhật trường như nói ở trên.
