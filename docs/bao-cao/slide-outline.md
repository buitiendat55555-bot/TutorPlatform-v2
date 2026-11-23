# Dàn ý slide bảo vệ (18 slide, khoảng 15 đến 20 phút)

> Bản dàn ý cũ (18 slide, trước đợt hoàn thiện). Bản dùng để bảo vệ là [../bao-ve/slide.md](../bao-ve/slide.md) (20 slide, đã cập nhật chức năng mới, số liệu và hạn chế).

Ảnh lấy từ `docs/screenshots/` (đường dẫn tính từ `docs/bao-cao/`). Sơ đồ lấy từ `docs/diagrams/`. Kịch bản demo trực tiếp: `docs/bao-ve/kich-ban-demo.md`; câu hỏi dự kiến: `docs/bao-ve/cau-hoi-du-kien.md`. Mọi số liệu trích từ `docs/PROGRESS.md`, ADR 0014, `perf/results`. Chưa dựng file PowerPoint vì chưa có biểu mẫu của trường.

---

### Slide 1. Trang bìa
- Tên đề tài: Nền tảng kết nối gia sư trực tuyến tích hợp ứng dụng di động và trợ giảng AI chạy cục bộ
- Họ tên, MSSV, giảng viên hướng dẫn (**điền**), trường, năm học
- Ghi chú người nói: chào, nêu tên đề tài, thời lượng dự kiến.

### Slide 2. Bối cảnh và vấn đề
- Tìm gia sư rời rạc; đặt lịch, thu tiền thủ công; thiếu hỗ trợ ôn tập sau buổi học
- Bản cũ: ASP.NET MVC đơn khối, AI gọi cloud (Groq), không có API cho mobile
- Ghi chú: nhấn mạnh động lực làm lại từ đầu (ADR 0001, 0012).

### Slide 3. Mục tiêu và phạm vi
- Backend + web + mobile + trợ giảng AI cục bộ
- Năm tác nhân; Must làm gần đủ; Should làm một phần; Could ngoài phạm vi
- Ghi chú: nói trước những gì không làm (bài tập, mã giảm giá, gamification, FCM).

### Slide 4. Kiến trúc tổng thể
- Sơ đồ: `docs/diagrams/kien-truc.md` (sơ đồ 1)
- Ghi chú: một API cho web và mobile; ba hub SignalR; AI và CSDL đều cục bộ.

### Slide 5. Clean Architecture và CQRS nhẹ
- Sơ đồ: `kien-truc.md` (sơ đồ 2 và 3)
- Bốn lớp, test kiến trúc giữ chiều phụ thuộc; endpoint chỉ gửi Command/Query
- Ghi chú: ADR 0001, 0003; ví dụ: Application không biết Ollama.

### Slide 6. Cơ sở dữ liệu
- Sơ đồ: `erd.md` (sơ đồ 1 hoặc 2); 18 migration
- Ghi chú: exclusion constraint chống trùng giờ, `xmin`, CHECK số dư không âm.

### Slide 7. Demo 1: tìm, đặt lịch
- Ảnh: `../screenshots/phase-5/tim-gia-su-1440-sang.png`, `../screenshots/phase-5/dat-lich-buoc-2-1440-sang.png`
- Ghi chú: demo trực tiếp bước 2 và 3 trong kịch bản; giữ chỗ 15 phút.

### Slide 8. Thanh toán và ví escrow
- Sơ đồ: `seq-thanh-toan-ipn.md`, `state-booking.md` (sơ đồ 3)
- Ảnh: `../screenshots/phase-5/vi-1440-sang.png`
- Ghi chú: IPN là nguồn sự thật; ghi sổ kép; giải ngân sau 24 giờ; cổng giả lập gọi cùng handler. Nói thẳng: chưa thử VNPay sandbox thật.

### Slide 9. Realtime: chat, thông báo, phòng học
- Sơ đồ: `kien-truc.md` (sơ đồ 4)
- Ảnh: `../screenshots/phase-5/tin-nhan-1440-sang.png`, `../screenshots/phase-5/phong-hoc-1440-sang.png`
- Ghi chú: lưu trước, phát sau commit; WebRTC P2P. Nói thẳng: chưa kiểm camera thật qua NAT/TURN.

### Slide 10. Ứng dụng di động Flutter
- Ảnh emulator: `../screenshots/phase-6/emulator-tim-gia-su.png`, `emulator-vnpay-webview.png`, `emulator-chat-nhan-realtime.png`
- Ghi chú: cùng API và hub; thanh toán qua WebView; refresh token ở secure storage (ADR 0011). Nói thẳng: màn AI trên mobile chưa có ảnh emulator.

### Slide 11. Trợ giảng AI: kiến trúc
- Sơ đồ: `kien-truc.md` (sơ đồ 5)
- Ghi chú: `IChatClient`/`IEmbeddingGenerator`, cờ `AI:Provider`, endpoint chỉ cục bộ (ADR 0012).

### Slide 12. RAG có trích dẫn
- Sơ đồ: `seq-tro-giang-rag.md` (sơ đồ 2)
- Ảnh: `../screenshots/phase-7/web-tro-giang-1440-sang.png`, `../screenshots/phase-7/web-tai-lieu-1440-sang.png`
- Ghi chú: lọc quyền trước top-k, pgvector HNSW cosine, trích dẫn `[n]` được máy chủ kiểm (ADR 0013).

### Slide 13. Các tính năng AI khác
- Ảnh: `../screenshots/phase-7/web-quiz-1440-sang.png`, `web-flashcard-truoc-1440-sang.png`, `web-goi-y-gia-su-1440-sang.png`, `web-ghi-am-1440-sang.png`
- Ghi chú: quiz chấm ở máy chủ; gợi ý gia sư = embedding + bộ lọc cứng; Whisper STT. Whisper tiếng Việt chưa đo độ chính xác.

### Slide 14. Chất lượng AI (eval)
- Bảng: Recall@5 0,97; câu trả lời đạt 0,97; trích dẫn hợp lệ 1,00; có trích dẫn 0,90 (đúng ngưỡng); injection 1,00; JSON hợp lệ 1,00; gợi ý gia sư 5/5
- Cấu hình: 7B + nomic-embed-text, nhiệt độ 0, 2026-11-12
- Ghi chú: 3B không đạt (0,70 và 0,77); bộ eval nhỏ nên có nhiễu.

### Slide 15. Hiệu năng và TTFT: điều chưa đạt
- Số: TTFT 7B p50 9,25 s, 3B p50 3,55 s trên RTX 3050 4 GB, **chưa đạt < 3 s**
- API: mọi endpoint đọc p95 ≤ 38,4 ms (20 VU × 2 phút, k6, cùng một máy)
- Ghi chú: giải thích prefill phụ thuộc số token RAG; chưa đo GPU 8 GB; chưa đo đường ghi/SignalR/Render. Nói rõ trước khi được hỏi.

### Slide 16. Kiểm thử và bảo mật
- 2106 test backend đạt (1303 + 777 + 26); web 352 Vitest và 31 E2E (số ghi ở giai đoạn 5); mobile 471 test (giai đoạn 6)
- Rà soát mã và bảo mật mỗi giai đoạn; mục Cao đã sửa
- Audit giai đoạn 8: 0 Nghiêm trọng, 0 Cao, 2 Trung bình, 13 Thấp; NuGet/npm/pub không có lỗ hổng, gitleaks 8 dương tính giả, trivy 0 HIGH/CRITICAL (`docs/security-audit-phase-8.md`)
- Nói rõ: chưa chạy DAST, chưa kiểm trên Render/Neon thật; M1 nên sửa trước khi deploy
- Ghi chú: không có số độ phủ vì chưa đo.

### Slide 17. Chạy offline và triển khai
- Sơ đồ: `trien-khai.md` (sơ đồ 2)
- Lớp (a), (b) đã làm; lớp (c) tắt Wi-Fi thật chưa làm; chưa triển khai cloud
- Ghi chú: buổi bảo vệ chạy hoàn toàn trên máy; log `docs/screenshots/phase-7/offline-smoke.txt`.

### Slide 18. Kết luận, hạn chế, hướng phát triển
- Đạt: luồng nghiệp vụ trọn vẹn, escrow, AI cục bộ đạt ngưỡng chất lượng
- Hạn chế: TTFT, offline lớp (c), cloud, ảnh emulator AI, VNPay thật
- Hướng: GPU 8 GB, triển khai và đo lại, Redis backplane, FCM, bài tập
- Ghi chú: cảm ơn, mời đặt câu hỏi.

### Slide dự phòng (không trình chiếu nếu thiếu giờ)
- D1. Sơ đồ use case (`use-case.md`); D2. ERD thanh toán; D3. bảng p50/p95/p99 đầy đủ (`perf/README.md`); D4. ảnh quản trị `../screenshots/phase-5/admin-tai-chinh-1440-sang.png`
