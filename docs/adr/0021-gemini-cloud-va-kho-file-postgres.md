# ADR 0021 — AI Gemini cho bản cloud, kho file trong PostgreSQL, TURN credential tĩnh

Ngày: 2026-11-24. Trạng thái: chấp nhận.

## Bối cảnh
Bản cloud (Render + Neon) không có máy chạy Ollama. Cloudinary chưa có API key thật (`CLOUDINARY_URL` trong tệp bí mật còn là mẫu `<your_api_key>`), Brevo chưa có địa chỉ gửi đã xác minh, TURN thuê (Metered) cấp username/credential cố định.

## Quyết định
1. **`AI__Provider=Gemini`** (ngoài Ollama/Fake/Disabled). Gọi qua điểm cuối tương thích OpenAI của Google bằng `Microsoft.Extensions.AI.OpenAI`, vẫn sau `IChatClient`/`IEmbeddingGenerator`. Mặc định vẫn là Ollama cục bộ; Gemini chỉ bật khi đặt biến môi trường (cờ tường minh như CLAUDE.md yêu cầu). Embedding `gemini-embedding-001` với `dimensions=768` ⇒ **không đổi schema** `vector(768)`. Model chat có chuỗi dự phòng (`AI:Gemini:FallbackChatModels`) vì model Gemini hay trả 503/429; mức suy luận đặt thấp để trần token không bị "thinking" ăn hết.
2. **`Storage__Provider=Database`**: bảng `stored_files` (bytea). Bền vững qua lần khởi động lại của Render (đĩa tạm), dùng khi chưa có Cloudinary. Cloudinary vẫn là lựa chọn khi có khoá thật.
3. **TURN credential tĩnh** (`Classroom__Turn__Username/Credential`) bên cạnh chế độ secret dùng chung (TURN REST API); hai chế độ loại trừ nhau.
4. **`Auth__AutoConfirmEmail`** (mặc định tắt): khi chưa có email gửi đi được, tài khoản mới dùng được ngay. Phải tắt khi Brevo hoạt động.
5. **Return URL VNPay tự chốt giao dịch** bằng đúng luồng IPN (idempotent, khoá dòng payment, chữ ký HMAC) để đúng cả khi IPN không về.

## Hệ quả
- Dữ liệu câu hỏi/tài liệu rời khỏi hệ thống tới Google khi dùng Gemini; chính sách riêng tư và nhãn UI đã được sửa tương ứng (không còn khẳng định "không gửi dữ liệu ra ngoài").
- Lưu tệp trong Postgres tốn dung lượng Neon free (0,5 GB); chấp nhận cho demo, chuyển Cloudinary khi có khoá.
- Ngưỡng `AI:Rag:MaxDistance` (0,55) chỉnh cho nomic-embed-text; chưa hiệu chỉnh lại cho Gemini.

## Cập nhật 2026-11-24 (có khoá thật)
- Cloudinary đã bật (`Storage__Provider=Cloudinary`); kho Postgres giữ làm lựa chọn dự phòng.
- Email Brevo qua **cổng 2525**: Render Free chặn SMTP 25/465/587 (timeout), 2525 thông.
- `Auth__AutoConfirmEmail=false` trở lại.
- Thanh toán: mỗi lần bấm "Thanh toán" sau cửa sổ 20 giây tạo `vnp_TxnRef` mới (VNPay từ chối trùng TxnRef khi lượt trước đã tới bước OTP, mã 01).
