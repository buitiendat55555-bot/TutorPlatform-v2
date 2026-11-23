---
marp: true
theme: default
paginate: true
size: 16:9
---

<!--
Xuất PowerPoint: npx @marp-team/marp-cli docs/bao-ve/slide.md -o slide.pptx --allow-local-files
(xuất PDF: thay -o slide.pdf). Mỗi slide ngăn bằng ---, ghi chú người thuyết trình nằm sau "Note:".
Lưu ý: Marp không có khái niệm "Note:" nên các khối Note sẽ hiện trên slide; trước khi xuất, đổi chúng thành chú thích HTML (ghi chú người nói của Marp) hoặc xoá, hoặc xuất bằng công cụ hiểu "Note:" như reveal.js.
Ảnh dùng đường dẫn ../screenshots/... (tính từ docs/bao-ve/). Số liệu lấy từ docs/PROGRESS.md, docs/BAO-CAO-DEM.md, ADR 0014.
-->

## Nền tảng kết nối gia sư trực tuyến, ứng dụng di động và trợ giảng AI chạy cục bộ

- Đồ án chuyên ngành
- Sinh viên: (điền họ tên, MSSV)
- Giảng viên hướng dẫn: (điền)
- Trường, năm học: (điền)

Note: Chào hội đồng, nêu tên đề tài và thời lượng khoảng 15 đến 20 phút gồm trình bày và demo. Nhắc rằng đây là bản làm lại từ đầu của một đồ án trước.

---

## 1. Vấn đề

- Tìm gia sư rời rạc: người quen, nhóm mạng xã hội, trung tâm
- Đặt lịch, thu học phí, hoàn tiền thủ công, thiếu bảo vệ hai bên
- Sau buổi học ít hỗ trợ ôn tập, tài liệu rải rác
- Bản cũ: ASP.NET MVC đơn khối, AI gọi Groq cloud, không có API cho mobile

Note: Ba vấn đề của người dùng và ba điểm yếu của bản cũ (logic trong controller, sửa schema bằng SQL thô lúc khởi động, AI gửi dữ liệu ra cloud). Dẫn ADR 0001 và 0012.

---

## 2. Mục tiêu và phạm vi

- Backend API + web + mobile + trợ giảng AI chạy cục bộ
- Chạy hoàn toàn trên máy bằng Docker Compose; demo công khai bằng gói miễn phí
- Nhóm Must: làm đủ; Should: làm hầu hết; Could: blog và Quiz Battle
- Ngoài phạm vi: tiền thật, FCM, đa ngôn ngữ, AI đám mây

Note: Nói trước phạm vi làm và không làm. Năm tác nhân: khách, học viên, gia sư, quản trị, trợ giảng AI. Đa ngôn ngữ nhóm Could chưa làm.

---

## 3. Kiến trúc

- Clean Architecture 4 lớp, CQRS nhẹ (Command/Query + Handler)
- Một API cho web và mobile; 4 hub SignalR
- PostgreSQL + pgvector; Ollama và Whisper chạy cục bộ
- Dịch vụ ngoài đều sau interface, có bản cài cục bộ

Note: Mở sơ đồ docs/diagrams/kien-truc.md (sơ đồ 1). Nhấn: Application không biết Ollama; endpoint chỉ nhận request, gửi lệnh, trả kết quả; test kiến trúc giữ chiều phụ thuộc. ADR 0001, 0003.

---

## 4. Công nghệ

- Backend: ASP.NET Core 10, EF Core, Identity + JWT, SignalR
- Web: React 19, TypeScript, Vite, TanStack Query, Tailwind
- Mobile: Flutter, Riverpod, go_router, dio
- AI: Ollama (qwen2.5 7B, nomic-embed-text), Whisper.net
- Hạ tầng: Docker Compose, GitHub Actions

Note: Mọi thư viện đều tra tài liệu mới nhất trước khi dùng. Client web sinh từ OpenAPI. Nói ngắn, không đọc hết.

---

## 5. Chức năng chính

- Học viên: tìm, lọc gia sư, đặt lịch đơn/định kỳ, thanh toán, chat, học, đánh giá
- Gia sư: hồ sơ, lịch rảnh, xác nhận, chốt buổi, rút tiền
- Quản trị: duyệt gia sư, khiếu nại, rút tiền, đối soát, trợ giảng AI
- Chống đặt trùng giờ bằng exclusion constraint của PostgreSQL

![h:260](../screenshots/phase-5/tim-gia-su-1440-sang.png)

Note: Luồng tìm, đặt, thanh toán, xác nhận, học, đánh giá, giải ngân có test tích hợp và E2E Playwright. ADR 0004 về chống trùng lịch ngay ở mức CSDL.

---

## 6. Trợ giảng AI cục bộ

- Hỏi đáp streaming, 3 chế độ: Gợi ý, Giải thích, Trả lời
- RAG: tài liệu buổi học, pgvector, trích dẫn nguồn `[n]` được server kiểm
- Quiz, flashcard, tóm tắt, kế hoạch học, gợi ý gia sư bằng embedding, giọng nói
- Không gọi AI đám mây; kiểm duyệt vào ra, hạn mức ngày

![h:240](../screenshots/phase-7/web-tro-giang-1440-sang.png)

Note: Lọc quyền tài liệu trước khi tìm vector (chống IDOR). ADR 0012, 0013. Sơ đồ docs/diagrams/seq-tro-giang-rag.md.

---

## 7. Trợ giảng AI: số đo thật

- Eval với 7B: Recall@5 0,97; trả lời đạt 0,97; trích dẫn hợp lệ 1,00; injection 1,00
- Offline: test CI và mạng Docker `internal` đạt; **tắt Wi-Fi thật chưa làm**
- **TTFT < 3 s chưa đạt**: 7B nóng p50 9,25 s, 3B nóng p50 3,55 s
- Máy đo: RTX 3050 4 GB, 16 GB RAM; chưa đo GPU 8 GB

Note: Nói thẳng điều chưa đạt trước khi hội đồng hỏi. Chỉ số "có trích dẫn" 0,90 đúng bằng ngưỡng. Whisper tiếng Việt chưa đo độ chính xác. ADR 0014.

---

## 8. Thanh toán escrow và sổ cái

- Trả trước, tiền giữ trong ví escrow tới khi buổi học xong và hết cửa sổ khiếu nại 24 giờ
- Sổ cái ghi sổ kép: mọi journal cân bằng 0, kiểm toàn vẹn cho admin
- IPN idempotent, kiểm chữ ký; cổng giả lập chạy cùng handler với VNPay
- Mã giảm giá: nền tảng chịu phần giảm qua tài khoản `PromotionExpense`

Note: Sơ đồ seq-thanh-toan-ipn và seq-ma-giam-gia. ADR 0006, 0007, 0016. Chưa thử VNPay sandbox thật; chưa khai IPN trên sandbox.

---

## 9. Realtime

- SignalR: chat 1-1, thông báo, phòng học (bảng trắng, WebRTC), Quiz Battle
- Nguyên tắc: lưu trước, phát sau commit
- Web và mobile dùng chung hub
- Trạng thái phòng và presence trong bộ nhớ: đúng cho một instance

![h:240](../screenshots/phase-5/phong-hoc-1440-sang.png)

Note: ADR 0008, 0009. Video WebRTC P2P, chỉ có STUN nên có link Jitsi dự phòng; chưa thử camera/mic qua NAT/TURN.

---

## 10. Ứng dụng di động Flutter

- Đăng nhập (kể cả Google), tìm gia sư, đặt lịch, thanh toán WebView, lịch học, chat
- Trợ giảng AI, ngăn trợ giảng trong phòng học, trình xem tài liệu
- Có widget test và contract test với backend thật
- Chưa chạy các màn mới trên emulator; ảnh mới là golden

![h:260](../screenshots/phase-6/emulator-lich-hoc.png)

Note: Ảnh emulator chụp ở giai đoạn 6. Emulator Pixel_8 không boot được ở các giai đoạn sau nên ảnh các màn mới là ảnh golden từ widget test. Chưa có FCM.

---

## 11. Chức năng mở rộng (1): gamification và bài tập

- XP, cấp độ, huy hiệu; mỗi sự kiện cộng đúng một lần (chỉ mục duy nhất)
- Bài tập: giao, nộp, AI chấm sơ bộ (chỉ tham khảo), gia sư chấm cuối
- Điểm chốt luôn do gia sư; lỗi AI không lưu gì

![h:240](../screenshots/gamification/thanh-tich-1440-sang.png)

Note: Sơ đồ seq-bai-tap. Chưa có eval chất lượng cho prompt chấm bài, vì vậy giao diện ghi rõ "chỉ tham khảo".

---

## 12. Chức năng mở rộng (2): mã giảm giá, blog, Quiz Battle

- Mã giảm giá: học viên trả tối thiểu 10.000 đồng, mỗi lịch một mã, chống dò mã
- Blog công khai: Markdown an toàn, không render HTML thô
- Quiz Battle: đấu 1-1, server giữ đáp án và đồng hồ, kết quả ghi một lần
- Mất kết nối quá 30 giây bị xử thua, không XP (chống farm)

![h:230](../screenshots/quiz-battle/web-cau-hoi-1440-sang.png)

Note: ADR 0016 và 0018, sơ đồ seq-quiz-battle. Hạn chế Quiz Battle: trạng thái sống ở một instance, khởi động lại API giữa trận thì mất trận đó.

---

## 13. Bảo mật

- Chống IDOR: kiểm quyền sở hữu ở mọi handler; rate limit; CORS chặt
- JWT 15 phút, refresh xoay vòng; **thu hồi access token tức thì** (claim `sst`, cache tối đa 60 giây)
- Refresh cookie HttpOnly: có, nhưng **tắt mặc định** vì web và API khác site
- Rà soát giai đoạn 8: 0 Nghiêm trọng, 0 Cao; còn 2 Trung bình, 13 Thấp

Note: ADR 0017. Giới hạn: kết nối SignalR đang mở không bị cắt khi thu hồi; cookie chưa thử trên trình duyệt thật; chưa chạy DAST.

---

## 14. Kiểm thử (số thật)

- Backend: 1595 unit, 944 integration (PostgreSQL thật), 26 eval; 0 lỗi
- Web: Vitest 535; E2E Playwright 77/77 (axe WCAG AA sáng/tối), chạy trước khi có blog
- Mobile: 689 đạt, 18 bỏ qua (golden); chưa chạy lại sau blog và Quiz Battle
- API đọc: p95 tối đa 38,4 ms (k6, 20 VU, máy dev); chưa đo đường ghi

Note: Nguồn docs/BAO-CAO-DEM.md và PROGRESS.md. Nói thẳng: chưa có lần chạy tổng hợp sau Quiz Battle, chưa đo độ phủ mã, CI GitHub chưa chạy lại vì chưa push.

---

## 15. Triển khai miễn phí: đã làm và còn dở

- Đã chạy thật: Neon (Postgres + pgvector), Render (API), Cloudflare Pages (web)
- Đăng nhập admin và 6 tài khoản demo trên cloud đã kiểm
- Còn dở: VNPay sandbox thật, Cloudflare Tunnel (AI trên cloud), Brevo, APK trên GitHub Releases
- Bản cloud chưa có chức năng mới: 5 migration chưa áp

Note: Docs/diagrams/trien-khai.md mục 4. Render Free ngủ sau 15 phút. Buổi bảo vệ chạy hoàn toàn trên máy. ADR 0015.

---

## 16. Demo

- Chạy cục bộ: `bash infra/scripts/demo-local.sh` (docs/CHAY-DEMO-LOCAL.md)
- Kịch bản 10 bước: docs/bao-ve/kich-ban-demo.md
- Luồng: tìm, đặt (có mã), thanh toán giả lập, xác nhận realtime, trợ giảng AI, bài tập, Quiz Battle, admin

Note: Thao tác theo kich-ban-demo.md. Có ảnh dự phòng trong docs/screenshots nếu sự cố.

---

## 17. Hạn chế

- TTFT AI chưa đạt 3 s trên GPU 4 GB; offline lớp (c) chưa làm
- Chưa thử VNPay sandbox thật, Google Client ID thật, camera qua NAT/TURN
- Chưa chạy chức năng mới trên emulator hoặc thiết bị thật
- Cloud chưa cập nhật bản mới; chưa có FCM, Sentry, Cloudinary

Note: Mọi hạn chế được ghi trong báo cáo mục 4.7. Trình bày chủ động, không đợi bị hỏi.

---

## 18. Hướng phát triển

- GPU 8 GB, giảm TopK và ngữ cảnh để đạt TTFT mục tiêu
- Backplane Redis cho SignalR và Quiz Battle nhiều instance; TURN cho WebRTC
- VNPay sandbox thật, hoàn tiền qua API; bật refresh cookie với domain cùng site
- Eval chất lượng AI chấm bài; đa ngôn ngữ; FCM

Note: Ưu tiên theo mức rủi ro: đo và chứng minh trước, thêm tính năng sau.

---

## 19. Kết luận

- Nền tảng đủ luồng nghiệp vụ, trên một API dùng chung cho web và mobile
- Trợ giảng AI cục bộ đạt ngưỡng chất lượng với 7B; điểm yếu TTFT được nêu thẳng
- 18 ADR, bộ sơ đồ, kiểm thử tự động ở ba lớp
- Cảm ơn hội đồng đã lắng nghe

Note: Chốt 3 ý: kiến trúc, AI cục bộ có đo đạc, trung thực về giới hạn.

---

## 20. Hỏi đáp

- Câu hỏi dự kiến: docs/bao-ve/cau-hoi-du-kien.md
- Sơ đồ: docs/diagrams/
- Báo cáo: docs/bao-cao/

Note: Chuẩn bị sẵn ADR 0006, 0014, 0016, 0017, 0018 để mở khi được hỏi sâu.
