---
name: bao-cao-do-an
description: Viết báo cáo đồ án chuyên ngành tiếng Việt theo biểu mẫu của trường từ chính mã nguồn và tài liệu dự án (chương, sơ đồ UML/ERD bằng Mermaid, bảng use case, kết quả kiểm thử). Dùng khi người dùng yêu cầu viết/cập nhật báo cáo, slide bảo vệ, phiếu tiến độ.
---
# Báo cáo đồ án chuyên ngành

Nguồn dữ liệu: docs/YEU-CAU.md, docs/ROADMAP.md, docs/adr/, docs/plans/, mã nguồn, kết quả test, ảnh chụp màn hình (`docs/screenshots/`, chụp bằng MCP playwright cho web).
Biểu mẫu của trường (file .doc trong `docs/bieu-mau/`): đọc file "Hướng dẫn viết DACN" để lấy đúng định dạng; dùng skill `docx` khi cần xuất Word.

Bố cục mặc định (sửa theo hướng dẫn của trường nếu khác):
1. **Chương 1 - Tổng quan**: lý do chọn đề tài, mục tiêu, phạm vi, đối tượng, phương pháp, khảo sát hệ thống tương tự.
2. **Chương 2 - Cơ sở lý thuyết**: ASP.NET Core, Clean Architecture, PostgreSQL/pgvector, SignalR, Flutter, React, LLM cục bộ (Ollama, lượng tử hoá GGUF), RAG, Whisper, JWT, VNPay.
3. **Chương 3 - Phân tích & thiết kế**: tác nhân, sơ đồ use case, đặc tả use case chính (bảng), sơ đồ hoạt động/tuần tự (đặt lịch, thanh toán IPN, hỏi trợ giảng AI có RAG), ERD, kiến trúc hệ thống, thiết kế API.
4. **Chương 4 - Cài đặt & kết quả**: môi trường, cấu trúc mã, ảnh màn hình web + mobile, kết quả kiểm thử (số test, độ phủ), đánh giá AI (độ chính xác bộ câu hỏi, thời gian phản hồi theo phần cứng).
5. **Kết luận & hướng phát triển**; Tài liệu tham khảo (IEEE); Phụ lục (hướng dẫn cài đặt).

Quy tắc: văn phong học thuật, không bịa số liệu - mọi con số lấy từ lệnh chạy thật (`dotnet test`, đo thời gian), ghi rõ cấu hình máy đo. Sơ đồ viết bằng Mermaid trong `docs/diagrams/*.md` để sửa được.
