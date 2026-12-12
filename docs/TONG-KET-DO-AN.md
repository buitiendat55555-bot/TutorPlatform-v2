# Tổng kết đồ án — Nền tảng kết nối gia sư trực tuyến tích hợp ứng dụng di động và trợ giảng AI chạy cục bộ

Tài liệu nguồn để viết báo cáo và slide bảo vệ. Mọi con số lấy từ lần chạy thật, đã ghi trong `docs/PROGRESS.md`, `docs/BAO-CAO-DOT-*.md`, `docs/adr/` và `ai/eval/results/`. Chỗ nào chưa đạt hoặc chưa đo được ghi rõ là chưa (mục 7). Cập nhật: 2026-12-12, nhánh `feat/lop-hoc-tuong-tac`, Đợt 10.

## 1. Bài toán và phạm vi

- **Bài toán**: học viên tìm gia sư, đặt lịch, thanh toán và học trực tuyến. Gia sư dạy và nhận tiền qua ví giữ hộ (escrow). Một **trợ giảng AI chạy ngay trên máy chủ của lớp** hỗ trợ cả hai phía mà không gửi dữ liệu học tập ra ngoài.
- **Khác bản cũ** (ASP.NET MVC, AI gọi Groq cloud, chưa có API/mobile): làm lại từ đầu thành API theo Clean Architecture, có ứng dụng Flutter. AI chạy cục bộ bằng Ollama + Whisper; chỉ gọi AI cloud khi bật cờ `AI:Provider` rõ ràng.
- **Tác nhân**: Khách, Học viên, Gia sư, Quản trị, Trợ giảng AI (tác nhân hệ thống). Chi tiết ở `docs/YEU-CAU.md`.
- **Định hướng theo góp ý của thầy hướng dẫn** (từ Đợt 1): web giữ ở mức cơ bản, tập trung vào **app Flutter** và **AI cục bộ trong lớp học**.

## 2. Kiến trúc

```
                ┌─────────── Flutter app (Android) ───────────┐   ┌──── Web React (cơ bản) ────┐
                │ Riverpod · go_router · dio · signalr_netcore │   │ TanStack Query · shadcn/ui │
                │ flutter_webrtc · record · flutter_math_fork  │   │ client sinh từ OpenAPI     │
                └──────────────┬───────────────────────────────┘   └─────────────┬──────────────┘
                               │ HTTPS (JWT 15 phút + refresh xoay vòng)          │
                               ▼                                                  ▼
        ┌──────────────── ASP.NET Core 10 Web API (Minimal API + SignalR) ────────────────┐
        │ Api: endpoint mỏng → Mediator (Command/Query) · ProblemDetails · rate limit      │
        │ Application: use case, validator, Result<T>, trợ giảng (RAG, quiz, gợi ý bài)    │
        │ Domain: entity, value object, sự kiện miền (không phụ thuộc gì)                  │
        │ Infrastructure: EF Core + Npgsql + pgvector, Identity, VNPay, file, email, AI    │
        └───────┬──────────────────────┬─────────────────────────┬────────────────────────┘
                │                      │                         │
        PostgreSQL 17 + pgvector   Ollama (qwen2.5 7B/3B,     Whisper.net (ggml base)
        (CSDL, vector tài liệu)    qwen2.5vl:3b, nomic-embed)  chép lời giảng, giọng nói
```

- **Monorepo**: `backend/`, `mobile/`, `web/`, `ai/` (prompt, script tải model, bộ eval), `infra/` (docker compose), `docs/`.
- **Clean Architecture**: chiều phụ thuộc là Domain ← Application ← Infrastructure/Api (ADR 0001). CQRS nhẹ bằng `Mediator` (source generator, giấy phép miễn phí) và `Result<T>` thay cho ngoại lệ nghiệp vụ (ADR 0003).
- **Dịch vụ ngoài đều nằm sau interface** (`IFileStorage`, `IEmailSender`, `IPushSender`, `IChatClient`…) và có bản cài cục bộ, nên `docker compose up` chạy được mà không cần tài khoản cloud nào (ADR 0019).
- **Realtime**: SignalR cho chat, thông báo, bảng trắng và tín hiệu lớp học. Sự kiện chỉ phát sau khi giao dịch CSDL đã commit (ADR 0008).
- **Phòng học**: WebRTC P2P cho buổi 1-1 (ADR 0009). Lớp nhóm dùng mesh, 1 gia sư + tối đa 4 học viên (ADR 0023). TURN cấu hình được.
- **Sơ đồ** use case, ERD, sequence: `docs/diagrams/`, `docs/erd.md`, `docs/bao-cao/chuong-3-phan-tich-thiet-ke.md`.

## 3. Công nghệ

| Lớp | Công nghệ | Lý do chọn |
|---|---|---|
| API | ASP.NET Core 10, Minimal API, OpenAPI + Scalar | Hiệu năng, kiểu mạnh, tài liệu API tự sinh |
| Nghiệp vụ | Mediator (source generator), FluentValidation | CQRS nhẹ, không phụ thuộc MediatR thương mại |
| CSDL | PostgreSQL 17, EF Core migrations, pgvector | Một CSDL cho cả quan hệ và vector; schema chỉ đổi bằng migration |
| Chống đặt trùng lịch | Exclusion constraint `tstzrange` (ADR 0004) | Ràng buộc ở CSDL, chịu được đặt đồng thời |
| Ví | Sổ cái ghi sổ kép (ADR 0006), tiền `decimal`/số nguyên VND | Số dư luôn khớp tổng bút toán |
| Xác thực | ASP.NET Identity, JWT 15 phút + refresh token xoay vòng lưu DB (ADR 0002, 0017) | Thu hồi được, phát hiện dùng lại token |
| Thanh toán | VNPay sandbox: IPN + return đều chốt được giao dịch (ADR 0007, 0021) | Đúng quy trình cổng thật |
| Realtime | SignalR (server, web, `signalr_netcore` trên app) | Chung một hub cho web và mobile |
| Mobile | Flutter (Dart 3), Riverpod, go_router, dio, freezed | Một mã nguồn cho Android/iOS |
| AI | Ollama, `Microsoft.Extensions.AI` (`IChatClient`, `IEmbeddingGenerator`) | Đổi nhà cung cấp mà không sửa nghiệp vụ |
| Giọng nói | Whisper.net (ggml base) | Chạy offline, tiếng Việt chấp nhận được |
| Kiểm thử | xUnit, Testcontainers PostgreSQL, WebApplicationFactory, flutter_test + golden, Vitest, Playwright | Test thật trên PostgreSQL, ảnh golden cho giao diện |
| Triển khai | Neon, Render, Cloudflare Pages, GitHub Actions | Toàn bộ miễn phí (ADR 0015) |

## 4. Chức năng theo đợt

| Đợt | Nội dung chính |
|---|---|
| GĐ 0–3 | Monorepo, CI; Identity + JWT + refresh; hồ sơ và duyệt gia sư, tìm/lọc, lịch rảnh, đặt lịch đơn và định kỳ, huỷ theo chính sách, đánh giá, nhắc lịch nền; VNPay + ví escrow + giải ngân/hoàn/rút tiền |
| GĐ 4–6 | SignalR (chat 1-1 kèm ảnh/tệp, thông báo, bảng trắng), phòng học WebRTC; web React (công khai, học viên, gia sư, admin); app Flutter (đăng nhập, tìm, đặt, thanh toán qua WebView VNPay, lịch, chat, thông báo) |
| GĐ 7 | Trợ giảng AI cục bộ: chat streaming SSE (chế độ Gợi ý/Giải thích/Đáp án), RAG pgvector có trích dẫn, sinh quiz/flashcard/tóm tắt/kế hoạch học, gợi ý gia sư bằng embedding, Whisper, giới hạn tốc độ + hạn mức + kiểm duyệt vào/ra |
| GĐ 8 | Triển khai miễn phí thật (Neon, Render, Cloudflare Pages), đăng nhập Google, gamification (XP, huy hiệu), bài tập (AI chấm sơ bộ), mã giảm giá, Quiz Battle |
| Đợt 0–1 | Sửa lỗi hai thiết bị giành video; đồng hồ giải lao đồng bộ cả lớp; thả cảm xúc + mức hiểu bài; giao diện sáng/tối; AI "chạy chữ"; công thức toán (KaTeX) |
| Đợt 2 | Lời giảng chép bằng Whisper trong lúc dạy; nút "Em chưa hiểu" (AI giải thích lại dựa trên lời giảng vừa nói); tóm tắt buổi tự động (ADR 0022) |
| Đợt 3 | Lớp học nhóm 1 gia sư + 4 học viên (WebRTC mesh, lưới video); LaTeX trong prompt; web tối giản cho gia sư |
| Đợt 4 | Kiểm tra nhanh trong lớp (AI soạn câu từ lời giảng, xếp hạng realtime); chụp bài tập (model thị giác + gợi ý từng bước); hỏi bằng giọng nói (Whisper + đọc to); học tập trung 25 phút (cây héo khi rời app, +15 XP); thẻ ôn vuốt + Leitner; widget Android "Buổi học tới" |
| Đợt 5 | Chế độ demo nhanh cho stack local (`--fast-hints` 3B, `--short-focus`); test SignalR lớp nhóm 3–5 người |
| Đợt 6 | Gợi ý bài lời văn hai lượt: model lập phương trình, bộ giải C# giải và thế lại, API trả `answerChecked` (ADR 0024) |
| Đợt 7 | Lượt đối chiếu đề: máy chấm phép thế số theo từng câu của đề, chỉ khi qua mới ghi "đã kiểm" (ADR 0025); "Tạo bài ôn từ buổi này" (8 thẻ + 4 câu từ lời giảng) |
| Đợt 8 | Luật "có nghiệm ⇔ Δ ≥ 0", chuẩn hoá thuật ngữ toán sau Whisper; bài ôn chạy nền có tiến trình; chế độ nhanh 3B cho bài ôn; seed buổi Toán mẫu; kịch bản demo hội đồng |
| Đợt 9 | Kiểm tra toàn bộ: `/security-review` không có lỗ hổng mức cao/trung bình; review mã ra 18 mục, đã sửa 11 (`docs/KIEM-TRA-TOAN-BO.md`) |
| Đợt 10 | Sửa lỗi thử thật trên điện thoại (11/12): màn đỏ trùng khoá Navigator; lời giảng ảo khi micro im lặng + "Em chưa hiểu" báo lý do; chuông giải lao reo/rung theo luồng báo thức cả khi máy im lặng; vẽ công thức `$…$`, `$$…$$`, `\(…\)`, `\[…\]` ở mọi vị trí; chụp bài chế độ nhanh dưới 30 s có tiến trình thật; chỉ giữ một model chat trong GPU; nâng gói NuGet có lỗ hổng (`docs/BAO-CAO-DOT-10.md`) |

## 5. Trợ giảng AI chạy cục bộ — thiết kế chính

- **Một máy Ollama cho mọi việc.** Model chat mặc định `qwen2.5:7b-instruct`; chế độ demo nhanh dùng `qwen2.5:3b-instruct`. Embedding: `nomic-embed-text` (768 chiều). Đọc ảnh: `qwen2.5vl:3b`. Speech-to-text: Whisper.net. Không gọi dịch vụ ngoài; `LocalOnlyGuardHandler` chặn mọi yêu cầu tới địa chỉ khác endpoint đã cấu hình (ADR 0012).
- **RAG**: tài liệu (PDF/DOCX/ghi chú) → chia đoạn → embedding → bảng `document_chunks` (pgvector, cosine) → top-k qua cổng xác nhận từ khoá (`LexicalGate`) → prompt có trích dẫn `[n]`. Không đoạn nào đủ điều kiện thì model nói rõ "Tài liệu của bạn chưa nói về điều này." (ADR 0013).
- **Đầu ra có cấu trúc** (quiz, thẻ, tóm tắt, bài ôn, gợi ý bài tập): JSON schema + validator + tối đa 1 lần sửa. Lỗi JSON thì báo `ai.invalid_output`, không trả dữ liệu hỏng.
- **Giải bài lời văn — "máy tính kiểm, model không tự tính"**: model đặt ẩn và lập phương trình; bộ giải C# giải rồi thế lại kiểm tra; model viết phép thế số cho từng câu dữ kiện và máy chấm. Chỉ khi mọi bước qua thì app mới hiện "Máy đã giải lại và kiểm tra" (ADR 0024, 0025).
- **Lời giảng trong lớp**: app gia sư ghi PCM 16 kHz theo từng đoạn và gửi lên; Whisper chép thành `lecture_segments`. Bảng chuẩn hoá thuật ngữ toán sửa lỗi nghe nhầm. Từ Đợt 10, đoạn gần như im lặng bị bỏ và các câu ảo quen thuộc của Whisper bị lọc ("đăng ký kênh"…).
- **An toàn**: kiểm duyệt đầu vào và đầu ra (`AiOutputGuard` giữ lại 40 ký tự để bắt cụm bị chặn), chống chèn lệnh (nội dung người dùng bọc trong thẻ dữ liệu), hạn mức theo ngày (giờ Việt Nam), cổng sinh đồng thời có hàng đợi (`ai.busy`), câu mẫu an toàn cho nội dung tự hại.
- **Phần cứng nhỏ (GPU 4 GB)**: khởi động nóng đúng `num_ctx`, giới hạn ngữ cảnh RAG (ADR 0020). Đợt 10 thêm hai việc: dỡ model thị giác ngay sau khi đọc ảnh, và chỉ giữ một model chat (`AI:SingleChatModel`).

## 6. Kết quả kiểm thử và đánh giá AI

### 6.1 Kiểm thử tự động (lần chạy toàn bộ cuối Đợt 10, 2026-12-12)

| Bộ test | Số lượng | Kết quả |
|---|---|---|
| Backend Unit (xUnit) | 2080 | xanh |
| Backend Integration (Testcontainers PostgreSQL) | 1135 | xanh |
| Mobile widget/unit | 1021 + 274 ảnh golden | xanh |
| Web (Vitest) | 648 | xanh |

Đợt 9 trước đó: Unit 2050, Integration 1130, mobile 975 + 268 golden, web 648. Chi tiết Đợt 10 ở `docs/BAO-CAO-DOT-10.md` mục 4. Backend chạy test trong Docker (`backend/scripts/test-in-docker.sh`) vì Smart App Control của Windows chặn DLL test trên máy dev. Mobile chạy bằng `mobile/scripts/test.sh`, có timeout chống treo.

### 6.2 Hiệu năng API (k6, 20 VU, `docs/PROGRESS.md`)

Mọi endpoint đọc có p95 ≤ 38,4 ms (mục tiêu < 300 ms), 0 lỗi. Khi AI đang sinh, p95 tăng tối đa khoảng 4 ms.

### 6.3 Đánh giá AI trên Ollama thật (RTX 3050 4 GB, 16 GB RAM)

| Bộ eval | Model | Kết quả | Nguồn |
|---|---|---|---|
| RAG 30 câu | 7B | Recall@5 0,97; câu trả lời đạt 0,97; trích dẫn hợp lệ 1,00; có trích dẫn 0,90–0,93; chống chèn lệnh 1,00; từ chối ngoài phạm vi 1,00; không bịa nguồn 1,00 — mọi ngưỡng đạt | ADR 0013, 0014, 0020 |
| RAG 30 câu | 3B | Không đạt (câu trả lời 0,70; không bịa nguồn 0,00 khi chỉ dùng vector) ⇒ không dùng 3B cho RAG | ADR 0013 |
| Gợi ý gia sư 5 nhu cầu | 7B | 5/5 | PROGRESS |
| "Em chưa hiểu" 9–11 câu | 7B / 3B | 0,89 / 0,78 (ngưỡng 0,80: 3B chưa đạt) | `ai/eval/README.md` |
| Bài lời văn 15 bài (Đợt 7) | 7B | đúng 14/15, 13 nhãn "đã kiểm" đều đúng, trung vị 81 s | BAO-CAO-DOT-7 |
| Bài lời văn 15 bài (Đợt 7) | 3B | đúng 10/15, 5 nhãn đều đúng, trung vị 14 s | BAO-CAO-DOT-7 |
| Bài lời văn 15 bài (Đợt 10) | 3B | đúng 9/15, **6 nhãn "đã kiểm" đều đúng**, mỗi bài 5–18,5 s (trung vị ~13,7 s) | `ai/eval/results/2026-12-11-…-dot10-homework-3b.json` |
| Bài ôn từ buổi học 10 ca | 7B / 3B | đủ bộ 9/10 (120 s) / 8/10 (20 s) | BAO-CAO-DOT-8 |
| TTFT trợ giảng (nóng, p50) | 7B / 3B | 4,60 s / 1,80 s sau tối ưu (trước: 9,21 s / 3,58 s) | ADR 0020 |

Nguyên tắc trình bày: **nhãn "đã kiểm" phải luôn đúng** (không có trường hợp sai mà vẫn ghi "đã kiểm"). Đáp án sai mà không mang nhãn thì app nhắc học viên tự thế số kiểm tra lại.

## 7. Hạn chế (trung thực)

1. **TTFT < 3 s** đạt với 3B nhưng chưa đạt với 7B trên GPU 4 GB (4,6 s). 3B không đạt ngưỡng RAG nên mặc định vẫn là 7B.
2. **"Em chưa hiểu" với 3B** đạt 0,78, dưới ngưỡng 0,80.
3. **Gợi ý bài lời văn ở chế độ nhanh 3B** chỉ đúng 9–10/15. Đổi lại nhanh (dưới 30 s); nhãn "đã kiểm" vẫn luôn đúng. Model 7B đúng 14/15 nhưng mất 60–120 s.
4. **Chưa thử lớp (c)** của tiêu chí offline: tắt Wi-Fi thật trên máy chạy demo.
5. **Kiểm thử trên điện thoại thật** mới được một buổi (11/12), có 5 lỗi (Đợt 10 đã sửa). Các bản sửa chuông báo thức, micro và chế độ nhanh **cần thử lại trên máy thật** theo `docs/BAO-CAO-DOT-10.md`. Chế độ "lời giảng mẫu" cần người dùng tự thu một tệp WAV (chưa có giọng mẫu trong repo).
6. **Trạng thái trong bộ nhớ** (hàng đợi bài ôn, tiến trình gợi ý, Quiz Battle, hàng đợi chép lời giảng) chỉ đúng với một instance API; khởi động lại API là mất việc đang chờ.
7. **Triển khai cloud**: API trên Render Free (ngủ sau 15 phút), AI trên cloud dùng Gemini (cờ tường minh) vì chưa có Cloudflare Tunnel tới Ollama; chưa khai IPN VNPay ở merchant; chưa kiểm FCM/TURN trên thiết bị thật (`docs/BAO-CAO-HOAN-THIEN.md`).
8. **Lớp nhóm dùng mesh**: mỗi máy gửi 4 luồng video, nên không mở rộng quá 5 người (cần SFU nếu muốn lớn hơn).
9. **Whisper base** còn nghe nhầm thuật ngữ; bảng chuẩn hoá chỉ phủ môn Toán.

## 8. Hướng phát triển

1. Chuyển phòng học nhóm sang SFU (LiveKit/mediasoup) để vượt 5 người và giảm tải máy học viên.
2. Model 7B lượng tử hoá tốt hơn hoặc GPU 8 GB để đạt TTFT < 3 s mà vẫn giữ chất lượng RAG. Thử thêm model tiếng Việt chuyên biệt.
3. Mở rộng bộ giải (bất phương trình, hình học có toạ độ) và bảng chuẩn hoá thuật ngữ sang Lý, Hoá.
4. Đưa trạng thái tạm (hàng đợi, tiến trình) vào CSDL hoặc Redis để chạy nhiều instance.
5. Hoàn tất triển khai: Cloudflare Tunnel cho Ollama, IPN VNPay, FCM và TURN thử trên thiết bị thật, phát hành APK qua GitHub Releases.
6. Thêm iOS (cần máy Mac) và đưa lên cửa hàng ứng dụng (cần link chính sách trong app).
7. Học thích ứng: dùng dữ liệu Leitner, kết quả quiz và mức hiểu bài trong lớp để đề xuất bài ôn cá nhân.

## 9. Tài liệu liên quan

- Yêu cầu: `docs/YEU-CAU.md`. Lộ trình và ghi chú từng đợt: `docs/ROADMAP.md`. Nhật ký kỹ thuật: `docs/PROGRESS.md`.
- Quyết định kiến trúc: `docs/adr/0001`–`0025`.
- Hợp đồng API AI: `docs/ai-contract.md`. Hợp đồng realtime: `docs/realtime-contract.md`.
- Báo cáo đợt: `docs/BAO-CAO-DOT-1.md` … `docs/BAO-CAO-DOT-10.md`. Kiểm tra toàn bộ: `docs/KIEM-TRA-TOAN-BO.md`.
- Bản nháp các chương báo cáo: `docs/bao-cao/`. Kịch bản demo: `docs/KICH-BAN-DEMO-HOI-DONG.md`. Ảnh màn hình: `docs/screenshots/`.
