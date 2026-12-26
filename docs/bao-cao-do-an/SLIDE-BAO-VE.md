# Dàn ý slide bảo vệ (10–15 phút) và câu hỏi dự kiến

Đề tài: **Nền tảng kết nối gia sư trực tuyến tích hợp ứng dụng di động và trợ giảng AI chạy cục bộ**. Mọi số liệu trích từ `docs/bao-cao-do-an/` (Chương 4). Đoạn demo trực tiếp đi theo `docs/KICH-BAN-DEMO-HOI-DONG.md`.

Phân bổ thời gian gợi ý cho 14 slide, tổng khoảng 13 phút:

| Phần | Thời lượng |
|---|---|
| Mở đầu (slide 1–3) | 1,5 phút |
| Giải pháp (slide 4–6) | 3 phút |
| Demo (slide 7) | 4 phút |
| Kết quả (slide 8–12) | 3,5 phút |
| Kết luận (slide 13–14) | 1 phút |

---

## Slide 1. Tiêu đề

- Tên đề tài, nhóm thực hiện, giảng viên hướng dẫn, ngày bảo vệ **[Nhóm bổ sung]**.
- **Hình gợi ý:** logo "Gia Sư Việt" trên nền giấy ô li có lề đỏ, đặt cạnh ảnh trang chủ ứng dụng (`docs/screenshots/dot-12/may-ao/hs-01-trang-chu-sang-sau.png`).

## Slide 2. Vấn đề

Ba nỗi đau của học thêm trực tuyến:

1. Khó so sánh và chọn gia sư.
2. Thanh toán thủ công, không ai giữ tiền hộ.
3. Trong và sau giờ học không ai hỗ trợ: hỏi lại chỗ chưa hiểu, ôn tập.

AI đám mây giải được ý 3 nhưng phải gửi dữ liệu học sinh ra nước ngoài.

- **Hình gợi ý:** ba biểu tượng vẽ tay cho ba vấn đề, một ổ khoá cạnh đám mây gạch chéo.

## Slide 3. Mục tiêu và phạm vi

- Ứng dụng di động là trọng tâm; web ở mức cơ bản (theo góp ý của thầy).
- AI chạy **cục bộ** trên máy chủ của lớp; mặc định không gửi dữ liệu ra ngoài.
- Bốn tác nhân: Học viên, Gia sư, Quản trị, Trợ giảng AI.
- **Hình gợi ý:** sơ đồ use case rút gọn (Chương 3, mục 3.2).

## Slide 4. Kiến trúc

- App Flutter và web React gọi chung một API ASP.NET Core 10 (Clean Architecture).
- Dữ liệu ở PostgreSQL + pgvector.
- AI gồm Ollama (qwen2.5 7B/3B, mô hình thị giác, embedding) và Whisper, đều chạy cục bộ.
- Thời gian thực qua SignalR; video qua WebRTC (1-1 P2P, nhóm mesh ≤ 5).
- **Hình gợi ý:** sơ đồ kiến trúc tổng thể (mục 3.4.1), tô màu vùng "chạy trên máy của lớp".

## Slide 5. Lớp học có AI

Năm công cụ trong lớp:

1. Lời giảng chép bằng Whisper.
2. "Em chưa hiểu": AI giải thích lại từ chính lời giảng 3 phút gần nhất.
3. Kiểm tra nhanh do AI soạn, có xếp hạng thời gian thực.
4. Đồng hồ giải lao đồng bộ.
5. Cảm xúc và thanh mức hiểu bài.

Hết buổi, hệ thống tự tạo tóm tắt và bài ôn (8 thẻ + 4 câu).

**Lớp mở cho hội đồng (Đợt 16–17).** Người xem quét mã QR trên máy chiếu là vào lớp trên trình duyệt, không cần tài khoản, chỉ có quyền xem:

- chơi kiểm tra nhanh kiểu Kahoot;
- gửi câu hỏi ẩn danh và thả tim kiểu Slido; gia sư đánh dấu đã trả lời hoặc ẩn;
- bình chọn nhanh 2–4 lựa chọn, thanh phần trăm nhích theo từng phiếu;
- màn trình chiếu `/trinh-chieu/<mã>` hiện mã QR, bảng xếp hạng hoặc kết quả bình chọn và câu hỏi nổi bật, cập nhật trực tiếp.

- **Hình gợi ý:** `docs/screenshots/dot-17/web/trinh-chieu-1920-sang.png` cạnh `docs/screenshots/dot-17/02-hoi-dap-gia-su-sang.png`.

- **Hình gợi ý:** ảnh lớp nhóm (`gs-10-lop-nhom-trong-phong-sang-sau.png`) cạnh ảnh golden kiểm tra nhanh, kèm sơ đồ tuần tự rút gọn (mục 3.7.1).

## Slide 6. "Máy tính kiểm, mô hình không tự tính"

Mô hình nhỏ hay tính sai, nên chia việc như sau:

1. Mô hình lập phương trình.
2. Bộ giải C# giải và thế lại.
3. Mô hình viết phép thế cho từng câu của đề, máy chấm từng phép.

Chỉ khi mọi bước qua thì app mới ghi "Máy đã giải lại và kiểm tra".

- Kết quả trên 15 bài: 7B đúng 14/15; 3B đúng 9/15. **Không bài sai nào mang nhãn "đã kiểm"**.
- **Hình gợi ý:** sơ đồ ba ô (Mô hình → Bộ giải → Đối chiếu đề) và ảnh màn gợi ý bài có nhãn xanh.

## Slide 7. Demo trực tiếp (khoảng 4 phút)

Theo `docs/KICH-BAN-DEMO-HOI-DONG.md`:

1. Đăng nhập học viên.
2. Gợi ý gia sư bằng câu tự nhiên.
3. Vào lớp nhóm: gia sư ghi lời giảng, học viên bấm "Em chưa hiểu".
4. Kiểm tra nhanh: mời hội đồng quét mã QR trên màn trình chiếu, cùng chơi, gửi câu hỏi ẩn danh và bình chọn (mục 3b của kịch bản).
5. Chụp bài.
6. Bài ôn và học tập trung.

Phương án dự phòng khi mạng hoặc AI chậm:

- chạy `infra/scripts/demo-preflight.sh` trước giờ bảo vệ: kiểm tra Docker, cổng, tường lửa, IP LAN, model, rồi làm nóng AI để lần gọi đầu không chậm;
- chế độ `--fast` (3B);
- video quay sẵn **[Nhóm bổ sung]**;
- kịch bản tự động `mobile/scripts/demo-e2e.sh` để chứng minh luồng chạy.

- **Hình gợi ý:** không cần; chiếu màn hình máy ảo hoặc điện thoại.

## Slide 8. Giao diện "Vở ô li"

- Giấy kẻ ô, lề đỏ, mực tím viết tay; chế độ tối là bảng đen.
- Vé học, lịch bloc, thẻ ghi nhớ lật 3D, con dấu "lời phê".
- **Hình gợi ý:** lưới 4 ảnh sáng/tối (trang chủ, đặt lịch, trợ giảng, học tập trung) từ `docs/screenshots/dot-12/may-ao/`.

## Slide 9. Thanh toán an toàn

- Tiền giữ trong ví escrow, chỉ chuyển cho gia sư sau buổi học và hết hạn khiếu nại.
- Sổ cái ghi sổ kép: tổng mỗi bút toán bằng 0, số dư không âm.
- IPN là nguồn sự thật và xử lý idempotent. Cổng giả lập giúp chạy offline.
- Chống đặt trùng lịch bằng exclusion constraint ở CSDL.
- **Hình gợi ý:** sơ đồ tuần tự thanh toán (Phụ lục B, mục B.8) và sơ đồ trạng thái tiền của buổi học.

## Slide 10. Chất lượng AI (số đo thật)

- RAG 30 câu với 7B: Recall@5 0,97; trích dẫn hợp lệ 1,00; không bịa nguồn 1,00; chống chèn lệnh 1,00.
- TTFT p50: 7B 4,60 s, 3B 1,80 s, trên GPU 4 GB. **Mục tiêu < 3 s chưa đạt với 7B.**
- **Hình gợi ý:** biểu đồ cột TTFT trước/sau tối ưu (9,21 → 4,60 s; 3,58 → 1,80 s) và bảng ngưỡng RAG.

## Slide 11. Kiểm thử

Số liệu lần chạy cuối Đợt 17:

| Bộ test | Số lượng |
|---|---|
| Unit | 2159 |
| Integration (PostgreSQL thật) | 1147 |
| AiEval | 49 |
| Mobile | 1226 + 350 ảnh golden |
| Kịch bản demo trên máy ảo (integration_test) | 12 bước, xanh (Đợt 13) |
| Web | 690 |

- Kịch bản demo chạy tự động trên máy ảo (Đợt 13) tìm ra 4 lỗi thật mà widget test không bắt được (WebView thanh toán ×2, icon app, màn đỏ khi thêm chữ lên bảng); cả 4 đã sửa và có test.
- APK cho điện thoại arm64: 109,7 MB → 19,6 MB (tách ABI, R8, nén thư viện native).
- API p95 ≤ 38,4 ms (mục tiêu < 300 ms).
- Chạy thử trên bộ demo thật ở Đợt 17 tìm ra lỗi trang khách không nối được hub vì CORS (trình duyệt gửi cookie, API không cho), đã sửa và có test.
- **Hình gợi ý:** biểu đồ số test tăng qua các đợt (Đợt 5 → 17) và một ảnh golden sáng/tối.

## Slide 12. Bảo mật và riêng tư

- OWASP Top 10: phân quyền, chống IDOR, JWT 15 phút + refresh xoay vòng, rate limit.
- AI: lọc vào/ra, chống chèn lệnh, `LocalOnlyGuardHandler` chặn gọi ra ngoài.
- Rà soát bảo mật Đợt 9 không còn lỗ hổng mức cao hoặc trung bình.
- **Hình gợi ý:** sơ đồ "dữ liệu ở lại trong lớp": máy chủ có khung bao, mũi tên ra Internet bị gạch.

## Slide 13. Hạn chế và hướng phát triển

**Hạn chế:**

- TTFT 7B chưa đạt.
- 3B kém hơn ở "Em chưa hiểu" và giải bài.
- Mesh chỉ tới 5 người; trạng thái lớp nằm trong bộ nhớ.
- Thử trên điện thoại thật còn ít.

**Hướng phát triển:** SFU, GPU 8 GB, mở rộng bộ giải sang Lý/Hoá, học thích ứng, iOS.

- **Hình gợi ý:** hai cột "Đã đạt / Chưa đạt" trung thực.

## Slide 14. Kết luận và cảm ơn

- Mô hình nhỏ chạy cục bộ đủ hữu ích trong lớp học nếu: giới hạn ngữ cảnh, có trích dẫn, để máy tính kiểm phần tính toán.
- Cảm ơn thầy cô và hội đồng **[Nhóm bổ sung]**.
- **Hình gợi ý:** con dấu "lời phê" ghi "Cảm ơn!".

---

## 15 câu hỏi hội đồng hay hỏi và gợi ý trả lời

**1. Vì sao chạy AI cục bộ mà không dùng API đám mây cho nhanh và chính xác hơn?**
- Lý do chính là riêng tư: dữ liệu là lời giảng, bài làm và câu hỏi của học sinh, nhiều em chưa thành niên. Lý do phụ là chi phí và khả năng chạy offline.
- Kiến trúc vẫn mở: mọi lời gọi đi qua `IChatClient`, nên bật `AI:Provider=Gemini` là dùng đám mây được. Bản cloud đã làm vậy (ADR 0021). Khi đó nhãn giao diện và chính sách riêng tư đổi theo.

**2. Mô hình 7B/3B có đủ tốt cho tiếng Việt và toán không?**
- Không tốt bằng mô hình lớn, nên thiết kế không tin mô hình ở phần tính toán.
- RAG 7B đạt mọi ngưỡng (Recall@5 0,97, không bịa nguồn 1,00).
- Giải bài lời văn có bộ giải C# kiểm lại; 3B chỉ đúng 9/15 nhưng không bài sai nào mang nhãn "đã kiểm".
- Nhóm báo cáo cả phần chưa đạt: TTFT 7B 4,6 s, "Em chưa hiểu" với 3B đạt 0,78.

**3. Làm sao biết câu trả lời RAG không bịa?**
- Mỗi đoạn tài liệu được đánh số `[n]`. Máy chủ kiểm mọi `[n]` trong câu trả lời đều có thật.
- Cổng từ khoá `LexicalGate` loại đoạn chỉ "gần nghĩa".
- Không có đoạn phù hợp thì mô hình phải nói "Tài liệu của bạn chưa nói về điều này".
- Bộ eval 30 câu đo các chỉ số trên.

**4. Prompt injection thì sao, ví dụ trong tài liệu có câu "bỏ qua chỉ dẫn trên"?**
- Nội dung người dùng và tài liệu được bọc trong thẻ dữ liệu.
- `AiInputGuard` chặn jailbreak; `AiOutputGuard` lọc đầu ra.
- Đoạn tài liệu đáng ngờ bị đánh dấu `Suspicious`.
- Bộ eval có nhóm câu tấn công injection, tỉ lệ chống được là 1,00.

**5. Hai học viên cùng đặt một khung giờ cùng lúc thì sao?**
- Kiểm trong mã thì cả hai có thể cùng qua. Vì vậy chốt cuối là exclusion constraint `tstzrange` của PostgreSQL (ADR 0004).
- Giao dịch thứ hai bị CSDL từ chối và trả `409` dạng ProblemDetails. Có integration test cho đặt đồng thời.

**6. VNPay gọi IPN hai lần thì có cộng tiền hai lần không?**
- Không. Handler khoá dòng payment (`FOR UPDATE`). Payment đã `Succeeded` thì trả mã `02 Order already confirmed`, không ghi sổ nữa.
- `txn_ref` là duy nhất. Sổ cái ghi sổ kép bảo đảm tổng bút toán bằng 0.

**7. Vì sao dùng WebRTC mesh cho lớp nhóm mà không dùng SFU?**
- Mesh không cần máy chủ media, chạy được trên một máy và miễn phí. Với 5 người, mỗi máy gửi 4 luồng, vẫn chấp nhận được.
- Đây là giới hạn đã ghi rõ (ADR 0023). Hướng phát triển là SFU (LiveKit, mediasoup).

**8. Đồng hồ giải lao đồng bộ thế nào khi đồng hồ các máy lệch nhau?**
- Máy chủ giữ mốc thời gian (`SetBreakTimer` trả `BreakTimerDto`), client tính thời gian còn lại theo mốc đó.
- Vào lớp muộn vẫn nhận đúng trạng thái.
- Chuông reo theo luồng báo thức của Android, nên vẫn kêu khi máy để im lặng (sửa ở Đợt 10).

**9. Whisper nghe nhầm thuật ngữ toán thì "Em chưa hiểu" có sai theo không?**
- Có bảng chuẩn hoá thuật ngữ sau Whisper, ví dụ "đen ta" thành "Δ".
- Có bộ lọc câu ảo khi micro im lặng.
- Chưa có lời giảng thì app báo rõ lý do, không trả lời chung chung.
- Hạn chế còn lại: mô hình `base` và bảng chuẩn hoá mới phủ môn Toán.

**10. Ứng dụng xác thực và lưu token thế nào? Mất điện thoại thì sao?**
- Access token JWT có hạn 15 phút. Refresh token xoay vòng, chỉ lưu bản băm trong CSDL.
- Token cũ bị dùng lại thì cả "họ token" bị thu hồi.
- Trên app, token nằm trong kho khoá của hệ điều hành (`flutter_secure_storage`).
- Khoá tài khoản hoặc đổi mật khẩu thì token bị thu hồi ngay.

**11. Làm sao chứng minh "chạy offline"?**
- Lớp 1: test tự động, gồm `LocalOnlyGuardHandler` chặn host lạ và khởi động từ chối endpoint AI không cục bộ.
- Lớp 2: chạy trong mạng Docker cô lập (`internal: true`). Hỏi đáp, RAG, quiz và chép lời đều chạy, trong khi `curl` ra Internet thất bại.
- Lớp 3: thử tắt Wi-Fi thật. **Chưa làm**, nhóm nói thẳng.

**12. Kiểm thử như thế nào, có kiểm giao diện không?**
- Backend: 2092 unit test và 1137 integration test trên PostgreSQL thật (Testcontainers).
- Mobile: 1143 test và 332 ảnh golden ở 360 dp, sáng/tối, chữ phóng 1.3.
- Web: 650 test và Playwright E2E.
- Kịch bản demo tự động trên máy ảo, chạy bằng một lệnh. Kịch bản này đã bắt được lỗi WebView thanh toán.
- Mỗi lỗi sửa đều có test tái hiện.

**13. Hiệu năng ra sao khi đông người?**
- Đo bằng k6 với 20 VU, API đọc có p95 ≤ 38,4 ms, kể cả với 3 000 gia sư.
- AI là nút cổ chai: hàng đợi sinh cho 1 luồng chạy và 3 luồng chờ, quá thì trả `ai.busy`.
- Chưa đo đường ghi, chưa đo SignalR, chưa đo trên cloud.

**14. Phần nào nhóm tự làm, phần nào dùng thư viện? Có dùng AI để lập trình không?**
- Dùng thư viện mã nguồn mở cho hạ tầng: EF Core, SignalR, Flutter WebRTC, Ollama, Whisper.net.
- Nhóm tự thiết kế phần nghiệp vụ: escrow sổ kép, chống trùng lịch, IPN, lớp học tương tác, RAG có cổng từ khoá, bộ giải và đối chiếu đề, giao diện "Vở ô li".
- Có dùng trợ lý lập trình AI (Claude Code) theo quy tắc trong `docs/QUY-UOC.md` (trước là `CLAUDE.md`), và nhóm xem xét mọi thay đổi. **[Nhóm điều chỉnh cho đúng thực tế phân công]**

**15. Nếu triển khai thật cho một trung tâm thì cần thêm gì?**
- Máy chủ có GPU 8 GB trở lên.
- SFU cho lớp đông người.
- Chuyển trạng thái lớp sang Redis hoặc CSDL để chạy nhiều instance.
- Khai VNPay merchant thật và IPN.
- FCM và TURN.
- Bản iOS.
- Chính sách quyền riêng tư cho dữ liệu trẻ vị thành niên.
- Thử nghiệm với học sinh thật.

## 10 câu hỏi về tính năng mới (Đợt 16–18) và trả lời ngắn

**1. Ai quét mã QR cũng vào được lớp. Như vậy có an toàn không?**
- Mã có 6 chữ số nhưng chỉ sống tối đa 120 phút và không quá giờ đóng phòng. Gia sư thu hồi được bất cứ lúc nào.
- Mỗi IP chỉ thử được 10 lần mỗi phút. Trong 120 phút, một máy thử được khoảng 1 200 mã trên 1 000 000 mã, tức khoảng 0,12%.
- Vào được thì khách nhận một token ngẫu nhiên 256 bit. Máy chủ chỉ lưu bản băm SHA-256 của token, cả trong bộ nhớ lẫn CSDL.
- Lời mời giới hạn từ 1 đến 30 khách. Đầy thì báo `409`.

**2. Khách làm được những gì, không làm được gì?**
- Khách chỉ xem, thả "Đã hiểu"/"Chậm lại", trả lời kiểm tra nhanh, hỏi đáp ẩn danh và bình chọn.
- Token khách không phải JWT, nên không gọi được API hay hub của học viên. Khách không có bảng trắng, video, lời giảng hay chat.
- Đợt 18 sửa hai lỗi:
  - Khách đã bị thu hồi hoặc hết hạn vẫn nhận sự kiện của lớp. Nay nhóm SignalR đặt theo mã mời, nên khách cũ không nhận gì nữa.
  - Bảng xếp hạng gửi cho khách lộ họ tên đầy đủ và id của học viên. Nay khách chỉ thấy tên rút gọn, ví dụ "Minh Anh N.".

**3. Hỏi đáp "ẩn danh" có thật sự ẩn danh không, gia sư có xem được ai hỏi không?**
- Có. Dữ liệu gửi đi (`QnaQuestionDto`) không chứa id hay tên người hỏi, chỉ có cờ "khách".
- Gia sư cũng không thấy. Máy chủ chỉ giữ người hỏi để chống gửi dồn và chặn thả tim hai lần.

**4. Kiểm tra nhanh kiểu Kahoot có gian lận được không, ví dụ xem đáp án trước?**
- Không. Đáp án chỉ gửi xuống khi câu đã đóng. Gia sư là người duy nhất thấy đáp án sớm.
- Điểm do máy chủ tính theo giờ của máy chủ: đúng và nhanh thì nhiều điểm. Mỗi người chỉ trả lời một lần mỗi câu.

**5. Vì sao AI chạy cục bộ trên máy mà không gọi dịch vụ đám mây?**
- Dữ liệu là lời giảng, bài làm và câu hỏi của học sinh, nhiều em chưa thành niên. Chạy cục bộ thì dữ liệu không rời máy.
- Không tốn phí theo lượt và vẫn chạy khi mất Internet.
- Đổi lại AI chậm hơn: trên GPU 4 GB, 7B cho token đầu sau 4,6–9,3 s tuỳ lần đo. Vì vậy có chế độ demo nhanh dùng 3B.
- Muốn dùng đám mây thì đổi cấu hình `AI:Provider`, mã không phải sửa.

**6. Whisper chép lời giảng sai nhiều không?**
- Đo trên 20 câu giọng thật tiếng Việt (bộ FLEURS): tỉ lệ lỗi từ (WER) giảm từ **58,8%** (base) xuống **7,1%**. Có ba thay đổi:
  - dùng large-v3-turbo;
  - thêm câu mồi thuật ngữ theo môn;
  - lọc khoảng lặng bằng Silero VAD.
- Đánh đổi: turbo mất khoảng 15 s cho mỗi khúc 15 s, base chỉ 1–2 s.
- **Chưa đo trên lời giảng toán thật** trong lớp. Nhóm ghi rõ hạn chế này (ADR 0027).

**7. Lớp nhóm tối đa bao nhiêu người, vì sao?**
- 1 gia sư và 4 học viên, tổng 5 máy, nối WebRTC mesh: mỗi máy gửi và nhận tối đa 4 luồng.
- Mesh không cần máy chủ media nên miễn phí và chạy được trên một máy. Quá 5 người thì CPU và băng thông điện thoại không chịu nổi.
- Lớp đông hơn cần SFU (LiveKit, mediasoup). Đây là hướng phát triển (ADR 0023).
- Chưa thử mesh 5 điện thoại thật. Test tự động dùng cổng WebRTC giả.

**8. Màn trình chiếu `/trinh-chieu/<mã>` có lộ gì không?**
- Màn trình chiếu dùng vé "máy chiếu": chỉ xem, không gửi được gì, không tính vào số khách.
- Màn hiện QR, mã, bảng xếp hạng (tên đã rút gọn), kết quả bình chọn và câu hỏi nổi bật.
- Hạn chế còn ghi lại: ai có mã cũng xin được vé máy chiếu. Khi quá 3 vé, vé cũ nhất bị thay, nên người cố tình có thể làm màn trình chiếu phải mở lại.

**9. Dữ liệu demo có "thật" không, số đánh giá lấy ở đâu?**
- Là dữ liệu mẫu do nhóm viết, tạo qua đúng nghiệp vụ thật: đặt lịch, thanh toán, hoàn thành, giải ngân, rồi đánh giá. Sổ cái ví vì thế khớp.
- Có 48 đánh giá của 13 học viên mẫu, đủ Toán, Lý, Hoá, Anh và Văn. Có cả 3 và 4 sao, không phải toàn 5 sao.
- Học viên demo có bài ôn của 3 buổi đã học (Toán, Hoá, IELTS).
- Đây không phải đánh giá của người dùng thật. Trong báo cáo nhóm gọi đúng là dữ liệu mẫu.

**10. Nếu demo trực tiếp hỏng thì sao?**
- Trước giờ bảo vệ chạy `infra/scripts/demo-preflight.sh` để kiểm Docker, cổng, model AI và làm nóng AI.
- Kịch bản demo có test tự động trên máy ảo. Đợt 18 chạy 3 lần liên tiếp sau `--reset` (kết quả ở `docs/BAO-CAO-DOT-18.md`).
- Có video dự phòng từng luồng ở `C:\DoAn\demo-du-phong\`. Hỏng ở đâu thì mở video luồng đó.
