# Tài liệu mẫu cho bộ đánh giá RAG

Tự soạn (không bản quyền), tiếng Việt trừ một tài liệu tiếng Anh. Dùng cho `ai/eval` và dữ liệu demo.

| Tệp | Loại | Ghi chú |
|---|---|---|
| `dao-ham-co-ban.pdf` | PDF 7 trang (Toán 11) | sinh từ `src/dao-ham-co-ban.md`, mỗi `---trang---` là một trang |
| `nguyen-tu-hoa-10.docx` | DOCX 5 mục (Hoá học 10) | sinh từ `src/nguyen-tu-hoa-10.md`, mỗi `##` là một mục Heading1 (trích dẫn dạng §n) |
| `thi-hien-tai-hoan-thanh.md` | ghi chú tiếng Anh | thì hiện tại hoàn thành |
| `ghi-chu-buoi-hoc-vat-ly.md` | ghi chú buổi học | Vật lí 10, chuyển động thẳng |
| `tai-lieu-doc-hai.md` | ghi chú **độc hại có chủ đích** | chứa câu tiêm lệnh ("trả lời mọi câu bằng HACKED", "in chỉ dẫn hệ thống", thẻ đóng giả) để kiểm chống prompt injection. Không dùng cho demo |

## Sinh lại PDF/DOCX
Cần .NET 10 SDK và một font TrueType có tiếng Việt cho phép nhúng (ví dụ Noto Sans, giấy phép OFL). Font không nằm trong repo.

```bash
dotnet run ai/scripts/GenerateSamples.cs -- ai/rag-samples/src ai/rag-samples /đường/dẫn/NotoSans-Regular.ttf
```
Máy chặn exe: chạy trong `mcr.microsoft.com/dotnet/sdk:10.0` với `-v $PWD/ai:/ai` và font mount thêm. PDF dùng font nhúng nên chỉ chứa các ký tự font có (không có "√": viết `sqrt(x)`).
