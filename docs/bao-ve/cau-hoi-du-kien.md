# Câu hỏi dự kiến khi bảo vệ

Mỗi câu có câu trả lời ngắn và nơi dẫn chứng (ADR, sơ đồ, tài liệu). Số liệu chỉ lấy từ [../PROGRESS.md](../PROGRESS.md), [../BAO-CAO-DEM.md](../BAO-CAO-DEM.md) và [ADR 0013](../adr/0013-rag-pgvector.md), [ADR 0014](../adr/0014-model-va-phan-cung.md); không có số nào ngoài các nguồn đó. Hai điều cần nói thẳng, không né: **TTFT dưới 3 giây chưa đạt** và **chạy offline lớp (c), tắt Wi-Fi thật, chưa làm**. Xem thêm mục "Ba hạn chế" trong [kich-ban-demo.md](kich-ban-demo.md).

## Kiến trúc và công nghệ

**1. Vì sao chọn Clean Architecture và CQRS nhẹ?**
Bản cũ là ASP.NET MVC đơn khối: logic nằm trong controller, schema bị sửa bằng SQL thô lúc khởi động. Bản mới tách bốn lớp `Domain <- Application <- Infrastructure, Api`; endpoint chỉ nhận request, gửi Command/Query rồi trả kết quả; chiều phụ thuộc được giữ bằng test kiến trúc. Dẫn chứng: [ADR 0001](../adr/0001-monorepo-clean-architecture.md), [ADR 0003](../adr/0003-cqrs-mediator-result.md), [sơ đồ kiến trúc](../diagrams/kien-truc.md).

**2. Vì sao dùng thư viện Mediator khác MediatR? Và `Result` thay cho exception?**
MediatR sang bản thương mại, nên dùng `Mediator` (MIT, source generator). Lỗi nghiệp vụ trả `Result`/`Error` rồi ánh xạ sang ProblemDetails (400/404/409...), exception chỉ cho lỗi bất ngờ, giúp luồng lỗi rõ và test được. Dẫn chứng: [ADR 0003](../adr/0003-cqrs-mediator-result.md).

**3. Tại sao một API cho cả web và mobile?**
Mobile cần API ngay từ đầu (bản cũ không có). Một backend, một client OpenAPI sinh tự động cho web, dùng chung ba hub SignalR cho web và Flutter nên hành vi luôn thống nhất. Dẫn chứng: [ADR 0001](../adr/0001-monorepo-clean-architecture.md), [ADR 0008](../adr/0008-realtime-signalr-va-phat-sau-commit.md).

**4. Schema CSDL được quản lý thế nào?**
Chỉ bằng EF Core migration (cấm `ExecuteSqlRaw` để ALTER lúc khởi động như bản cũ). Production để `Database:MigrateOnStartup=false` và áp migration bằng bundle ở bước triển khai. Dẫn chứng: [ERD](../diagrams/erd.md), [DEPLOY-CHECKLIST](../DEPLOY-CHECKLIST.md), [ADR 0001](../adr/0001-monorepo-clean-architecture.md).

## Bảo mật và xác thực

**5. Xác thực hoạt động ra sao? Vì sao refresh token không dùng cookie?**
Identity + JWT 15 phút; refresh token mờ 256 bit, chỉ lưu SHA-256, xoay vòng mỗi lần dùng, phát hiện dùng lại sau 30 giây ân hạn thì thu hồi cả chuỗi. Không dùng cookie vì mobile không có cookie jar tự nhiên và web khác domain với API sẽ cần `SameSite=None` cùng chống CSRF. Dẫn chứng: [ADR 0002](../adr/0002-xac-thuc-jwt-refresh-token.md).

**6. Lưu token trên web có an toàn không?**
Access token chỉ trong bộ nhớ; refresh token ở `localStorage`, nên rủi ro là XSS đọc được. Giảm nhẹ bằng CSP chặt sinh lúc build (`script-src 'self'`). Phương án cookie HttpOnly nay đã cài nhưng **tắt mặc định** (xem câu 41). Mobile dùng secure storage (Keystore/Keychain). Dẫn chứng: [ADR 0010](../adr/0010-luu-token-tren-web.md), [ADR 0011](../adr/0011-luu-token-tren-mobile.md).

**7. Chống truy cập tài nguyên của người khác (IDOR) thế nào?**
Id người dùng luôn lấy từ claim `sub`, không nhận từ client; mọi truy vấn lọc theo chủ sở hữu và trả 404 (không phải 403) để không lộ sự tồn tại. Có kiểm cả ở tầng AI: tài liệu chỉ đọc được khi của mình hoặc thuộc buổi học đã thanh toán của mình. Dẫn chứng: [ADR 0002](../adr/0002-xac-thuc-jwt-refresh-token.md), [ADR 0013](../adr/0013-rag-pgvector.md), [README](../../README.md).

**8. Rủi ro bảo mật còn lại mà nhóm đã biết?**
(a) Access token còn hiệu lực tối đa 15 phút sau khi bị khoá (JWT không trạng thái); (b) `register` cho phép dò email đã đăng ký, giảm nhẹ bằng rate limit; (c) refresh token ở `localStorage` trên web. Cả ba được ghi là rủi ro chấp nhận trong ADR. Dẫn chứng: [ADR 0002](../adr/0002-xac-thuc-jwt-refresh-token.md), [ADR 0010](../adr/0010-luu-token-tren-web.md).

## Đặt lịch và thanh toán

**9. Hai học viên đặt cùng khung giờ thì sao?**
Handler khoá lịch của gia sư và học viên bằng advisory lock rồi kiểm trùng; chốt cuối là exclusion constraint của PostgreSQL trên `booking_sessions`, nên thua cuộc nhận 409 `booking.slot_taken` thay vì deadlock. Dẫn chứng: [ADR 0004](../adr/0004-chong-dat-trung-lich-bang-exclusion-constraint.md), [seq-dat-lich](../diagrams/seq-dat-lich.md).

**10. Vì sao trả tiền trước khi gia sư xác nhận?**
Để tiền nằm trong escrow ngay, gia sư xác nhận một lịch đã chắc chắn có tiền; nếu từ chối, huỷ hợp lệ hoặc hết hạn thì hoàn 100% vào ví. Giữ chỗ 15 phút. Dẫn chứng: [ADR 0007](../adr/0007-thanh-toan-truoc-va-cong-gia-lap.md), [state-booking](../diagrams/state-booking.md).

**11. Làm sao bảo đảm số dư ví luôn đúng?**
Mọi biến động tiền là bút toán ghi sổ kép (journal luôn cân bằng, số dư người dùng không âm bằng ràng buộc CHECK, khoá tài khoản theo thứ tự id để tránh deadlock). Endpoint admin `finance/integrity` kiểm lại trên dữ liệu thật (tổng số dư bằng 0, escrow bằng tiền các buổi đang giữ). Có kiểm thử ngẫu nhiên 3 seed x 150 thao tác đối chiếu với mô hình tiền độc lập (PROGRESS giai đoạn 3). Dẫn chứng: [ADR 0006](../adr/0006-vi-escrow-so-cai-ghi-so-kep.md).

**12. IPN đến hai lần, đến trễ hoặc giả mạo thì sao?**
Handler khoá dòng payment, kiểm chữ ký HMAC-SHA512, mã website và số tiền; payment không còn `Pending` thì trả `02 already confirmed` nên idempotent. IPN là nguồn sự thật, return URL chỉ để hiển thị. URL thanh toán bị phát lại làm IPN giả cũng bị từ chối (`97`). Dẫn chứng: [seq-thanh-toan-ipn](../diagrams/seq-thanh-toan-ipn.md), [ADR 0007](../adr/0007-thanh-toan-truoc-va-cong-gia-lap.md).

**13. Đã thử với VNPay thật chưa?**
Chưa. Mới kiểm bằng test IPN giả lập, kiểm thử biên và cổng giả lập `Simulated` (chạy cùng handler IPN). Chưa có tài khoản sandbox gắn với URL công khai. Hoàn tiền qua API VNPay chưa làm (hoàn vào ví nội bộ). Dẫn chứng: [PROGRESS](../PROGRESS.md) giai đoạn 3, [DEPLOY-CHECKLIST](../DEPLOY-CHECKLIST.md) mục VNPay.

**14. Tiền chia như thế nào? Gia sư quên chốt buổi học thì sao?**
Giải ngân sau cửa sổ khiếu nại 24 giờ, trừ phí nền tảng (phần trăm chốt lúc học viên trả tiền, mặc định 10%). Gia sư không chốt thì 48 giờ sau giờ kết thúc hệ thống tự hoàn thành (vẫn qua cửa sổ khiếu nại) nên tiền không kẹt. Khiếu nại dừng giải ngân, admin chọn release hoặc refund. Dẫn chứng: [ADR 0006](../adr/0006-vi-escrow-so-cai-ghi-so-kep.md), [state-booking](../diagrams/state-booking.md).

## Realtime

**15. Vì sao "lưu trước, phát sau commit"?**
Để không bao giờ phát sự kiện cho dữ liệu chưa lưu hoặc đã rollback, và người nhận offline vẫn thấy tin/thông báo sau. Handler xếp hàng sự kiện, chỉ khi giao dịch commit thì mới đẩy qua hub. Dẫn chứng: [ADR 0008](../adr/0008-realtime-signalr-va-phat-sau-commit.md), [seq-signalr-chat](../diagrams/seq-signalr-chat.md).

**16. Có mở rộng ra nhiều instance được không?**
Chưa. Presence, trạng thái phòng học và limiter nằm trong bộ nhớ của một instance; nhiều instance cần Redis backplane (đang ở backlog). Bản demo Render Free chạy một instance nên đủ. Dẫn chứng: [PROGRESS](../PROGRESS.md) giai đoạn 4, [DEPLOY-CHECKLIST](../DEPLOY-CHECKLIST.md).

**17. Video call làm bằng gì, có chạy qua mọi mạng không?**
WebRTC P2P, signaling qua SignalR, hiện chỉ có STUN công cộng nên một số mạng (NAT đối xứng, mạng chặn UDP) không nối được; khi đó dùng link Jitsi dự phòng. Chưa thử camera/mic thật qua NAT/TURN, và chưa kiểm video hai chiều trên emulator. Dẫn chứng: [ADR 0009](../adr/0009-phong-hoc-webrtc-p2p.md), [PROGRESS](../PROGRESS.md) giai đoạn 6.

## Trợ giảng AI

**18. Vì sao AI phải chạy cục bộ?**
Dữ liệu học tập (câu hỏi, tài liệu buổi học) không được gửi ra ngoài; bản cũ gọi Groq cloud. Ứng dụng chỉ chấp nhận `AI:Endpoint` cục bộ (loopback, `host.docker.internal`...), trừ khi bật rõ `AI:AllowRemoteEndpoint` kèm header xác thực cho tunnel. Không dùng API kiểm duyệt đám mây. Dẫn chứng: [ADR 0012](../adr/0012-tro-giang-ai-cuc-bo.md).

**19. Vì sao chọn qwen2.5 7B và nomic-embed-text? Có đạt chất lượng không?**
Chỉ 7B đạt mọi ngưỡng đánh giá (Recall@5 0,97; câu trả lời đạt 0,97; trích dẫn hợp lệ 1,00; chống injection 1,00 trên 6 câu; gợi ý gia sư 5/5). Bản 3B không đạt (câu trả lời đạt 0,70; có trích dẫn 0,77). Embedding 768 chiều chạy tốt cả trên CPU. Dẫn chứng: [ADR 0013](../adr/0013-rag-pgvector.md), [ADR 0014](../adr/0014-model-va-phan-cung.md).

**20. Mục tiêu token đầu dưới 3 giây có đạt không?**
**Không đạt** trên máy dev (RTX 3050 4 GB, 16 GB RAM): với 5 đoạn RAG (~2 670 token vào), 7B nóng p50 9,25 s, p95 9,62 s, lạnh 22,8 s; 3B nóng p50 3,55 s, lạnh 10,7 s. Thời gian chủ yếu là xử lý prompt. Chưa có máy GPU 8 GB để đo cấu hình mục tiêu (dự kiến prefill dưới 1 s nhưng chưa kiểm). Câu hỏi ngắn không RAG nhanh hơn (ADR 0013 ghi TTFT trung vị 2,5 s qua API, hội thoại ngắn). Không hạ mục tiêu, ghi là giới hạn phần cứng. Dẫn chứng: [ADR 0014](../adr/0014-model-va-phan-cung.md).

**21. "Chạy hoàn toàn offline" đã chứng minh đến đâu?**
Ba lớp: (a) test CI: từ chối endpoint không cục bộ, chặn host lạ, Application không tham chiếu provider; (b) mạng Docker `internal: true`: `curl https://example.com` thất bại, nhưng đăng nhập, SSE (131 delta), tài liệu, trích dẫn, quiz, STT đều đạt (nhật ký `offline-smoke.txt`); (c) **tắt Wi-Fi thật: chưa làm**. Lớp (b) chạy 3B trên CPU, không phải 7B. Dẫn chứng: [ADR 0014](../adr/0014-model-va-phan-cung.md), [trien-khai](../diagrams/trien-khai.md).

**22. RAG hoạt động thế nào? Vì sao dùng pgvector chứ không phải vector DB riêng?**
Tài liệu được chia đoạn khoảng 1500 ký tự, embedding bằng nomic, lưu trong cột `vector(768)` với chỉ mục HNSW cosine ngay trong PostgreSQL; truy vấn lọc quyền tài liệu trước rồi mới lấy top-k, sau đó xác nhận từ khoá để câu hỏi ngoài tài liệu không nhận đoạn bừa. Dùng pgvector để dữ liệu và quyền truy cập ở cùng một CSDL, không thêm dịch vụ, và Neon cũng hỗ trợ. Dẫn chứng: [ADR 0013](../adr/0013-rag-pgvector.md), [seq-tro-giang-rag](../diagrams/seq-tro-giang-rag.md).

**23. Làm sao biết model không bịa trích dẫn?**
Model trích `[n]`, server gỡ mọi `[n]` không tồn tại trước khi lưu; chỉ số "trích dẫn hợp lệ" 1,00 (30/30). Câu hỏi ngoài tài liệu dùng prompt riêng, nhãn "Không dựa trên tài liệu"; chỉ số "không bịa nguồn" 1,00 (6/6) nhờ bước xác nhận từ khoá (chỉ dùng vector thuần thì 0,00). Lưu ý "có trích dẫn khi cần" là 0,90 (27/30), đúng ngưỡng nên nhạy với dao động; đổi prompt/model phải đo lại. Dẫn chứng: [ADR 0013](../adr/0013-rag-pgvector.md), [ADR 0014](../adr/0014-model-va-phan-cung.md).

**24. Chế độ "Gợi ý" có thật sự không lộ đáp án?**
Đo được 1,00 (6/6) ở chế độ Gợi ý; chế độ Giải thích nêu đáp án cuối 0,75 (3/4) vì chủ ý giải đầy đủ. Bộ mẫu nhỏ (6 và 4 câu) nên chỉ là chỉ báo, không phải bảo đảm thống kê. Dẫn chứng: [ADR 0014](../adr/0014-model-va-phan-cung.md).

**25. Chống prompt injection và jailbreak thế nào?**
Nhiều lớp: lọc đầu vào (danh sách chặn tiếng Việt, che PII, heuristic jailbreak, trả câu mẫu không gọi model), tài liệu được coi là dữ liệu trong thẻ riêng và đoạn nghi vấn bị gắn cảnh báo, **không cấp tool cho model** nên tác động tối đa là câu trả lời sai, lọc đầu ra, truy xuất đã lọc quyền nên không rò dữ liệu người khác. Bộ đánh giá injection đạt 1,00 trên 6 câu (nhỏ). Dẫn chứng: [ADR 0012](../adr/0012-tro-giang-ai-cuc-bo.md), [ADR 0013](../adr/0013-rag-pgvector.md).

**26. Nếu Ollama sập giữa chừng hoặc quá tải?**
Ngắt mạch sau 3 lỗi kết nối liên tiếp: trả ngay 503 `ai.unavailable` trong 30 giây; health AI báo Degraded nên `/health` vẫn 200; hàng đợi sinh giới hạn (mặc định 1 lượt đồng thời); lượt bị ngắt lưu `Cancelled` và hạn mức được hoàn khi lỗi do máy. Dẫn chứng: [ADR 0012](../adr/0012-tro-giang-ai-cuc-bo.md).

**27. Giọng nói (Whisper) chính xác đến đâu?**
Chưa đo được. Tệp mẫu `ai/eval/audio/cau-hoi-mau.wav` không có giọng người thật (văn bản nhận dạng rỗng), nên mới kiểm được luồng kỹ thuật (STT trả 200), chưa có độ chính xác tiếng Việt của Whisper `base`. Cần thu mẫu giọng thật. Dẫn chứng: [PROGRESS](../PROGRESS.md) giai đoạn 7, [ADR 0014](../adr/0014-model-va-phan-cung.md).

**28. Dữ liệu hội thoại AI có được bảo vệ và xoá không? Admin xem được nội dung không?**
Hội thoại là riêng tư theo chủ sở hữu. Log chỉ ghi model, chế độ, số token, thời gian, mã lỗi, không ghi nội dung (có test bắt log). Có job xoá cuộc trò chuyện không hoạt động quá `AI:RetentionDays` (mặc định 180 ngày). Trang tổng quan AI của admin chỉ trả số liệu, không trả nội dung. Dẫn chứng: [ADR 0012](../adr/0012-tro-giang-ai-cuc-bo.md), [PROGRESS](../PROGRESS.md).

## Chất lượng, kiểm thử, triển khai

**29. Kiểm thử gồm những gì, kết quả bao nhiêu?**
Theo PROGRESS giai đoạn 7 (2026-11-12): backend unit 1303/1303, integration 777/777 (Testcontainers PostgreSQL), bộ eval AI không cần Ollama 26/26, tổng 2106 đạt, 0 lỗi, build 0 cảnh báo. Giai đoạn 5: web vitest 352/352, Playwright E2E 31/31 (tìm, đặt, thanh toán, chat 2 tab, axe WCAG AA 14 trang). Giai đoạn 6: Flutter `analyze` sạch, 471 test đạt. Lần chạy toàn nhánh mới nhất (sau blog, [BAO-CAO-DEM](../BAO-CAO-DEM.md)): backend 1595 unit, 944 integration, 26 eval; web Vitest 535; mobile 689 đạt, 18 bỏ qua; E2E 77/77 (trước blog). Đây là số tại các mốc đó, **chưa có lần chạy tổng hợp sau Quiz Battle**. Dẫn chứng: [PROGRESS](../PROGRESS.md).

**30. Vì sao test chạy trong Docker?**
Máy dev Windows có Smart App Control chặn nạp DLL vừa build (lỗi chính sách máy, không phải lỗi code), nên có `backend/scripts/test-in-docker.sh` chạy giống CI; Flutter cũng chạy trong container vì `flutter_tester.exe` bị chặn. Dẫn chứng: [HUONG-DAN-CHAY](../HUONG-DAN-CHAY.md) mục sự cố.

**31. Triển khai công khai thế nào và giới hạn?**
Dựng miễn phí: Neon (Postgres + pgvector), Render Free (API, ngủ sau 15 phút, đĩa tạm), Cloudflare Pages (web), Cloudflare Tunnel + Caddy kiểm header bí mật để API đến Ollama trên máy nhà, APK qua GitHub Releases. Đã có đủ tệp cấu hình và workflow tự bỏ qua khi thiếu khoá, nhưng Đã triển khai thật Neon, Render và Cloudflare Pages (đăng nhập admin và 6 tài khoản demo chạy được); chưa làm VNPay sandbox thật, Tunnel cho Ollama, Brevo, GitHub secrets, APK trên Releases; bản cloud chưa có chức năng mới vì 5 migration chưa áp. Buổi bảo vệ chạy hoàn toàn trên máy. Dẫn chứng: [trien-khai](../diagrams/trien-khai.md), [DEPLOY-CHECKLIST](../DEPLOY-CHECKLIST.md).

**32. Mobile đã chạy thật chưa? Còn thiếu gì?**
Đã chạy trên Android emulator với backend thật ở giai đoạn 6 (đăng nhập, đặt lịch, thanh toán WebView, ví, chat hai chiều, thông báo realtime). Còn thiếu: thông báo đẩy FCM, video hai chiều chưa kiểm, ảnh emulator cho màn AI chưa chụp (emulator không boot trên máy 16 GB sau đó; ảnh là golden test), chưa có ghi nhận chạy trên iOS. Dẫn chứng: [PROGRESS](../PROGRESS.md) giai đoạn 6 và 7, [ADR 0011](../adr/0011-luu-token-tren-mobile.md).

**33. Hạn chế và hướng phát triển?**
Hạn chế thật: TTFT chưa đạt 3 s; offline lớp (c) chưa làm; chưa thử VNPay sandbox thật, Google Client ID thật, camera qua NAT/TURN; bản cloud chưa cập nhật chức năng mới; Whisper tiếng Việt chưa đo; realtime một instance; tệp trên Render mất khi khởi động lại (chưa có Cloudinary); chưa có FCM, Sentry; chưa chạy các màn mới trên emulator hay thiết bị thật. Hướng phát triển: GPU 8 GB hoặc giảm số đoạn RAG để đạt TTFT, Redis backplane, hoàn tiền qua API VNPay, TURN riêng, backplane cho Quiz Battle nhiều instance, eval cho AI chấm bài. Dẫn chứng: [PROGRESS](../PROGRESS.md), [ADR 0014](../adr/0014-model-va-phan-cung.md), [DEPLOY-CHECKLIST](../DEPLOY-CHECKLIST.md).

**34. Điểm nào của đồ án là đóng góp chính so với bản cũ?**
Từ MVC đơn khối gọi AI cloud sang hệ thống có API sạch, ví escrow ghi sổ kép đối soát được, realtime, ứng dụng di động, và trợ giảng AI cục bộ có RAG kèm trích dẫn kiểm được và bộ đánh giá đo lường. Dẫn chứng: [ADR 0001](../adr/0001-monorepo-clean-architecture.md), [ADR 0006](../adr/0006-vi-escrow-so-cai-ghi-so-kep.md), [ADR 0013](../adr/0013-rag-pgvector.md).

**35. Dữ liệu demo có "thật" không? Thời gian lưu thế nào?**
Dữ liệu là seed giả (tài khoản `demo.tutorplatform.local`, thanh toán qua cổng giả lập), tính thời gian tương đối theo lúc seed nên cần chạy `reset-demo` trước buổi bảo vệ. Thời gian lưu UTC (`DateTimeOffset`) và hiển thị theo `Asia/Ho_Chi_Minh`; tiền dùng `decimal`/số nguyên VND, không dùng số thực. Dẫn chứng: [HUONG-DAN-CHAY](../HUONG-DAN-CHAY.md), [../../README.md](../../README.md) mục Seed dữ liệu.

## Chức năng mở rộng và bảo mật nâng cao

**36. Mã giảm giá ảnh hưởng thế nào đến sổ cái? Ai chịu phần giảm?**
Học viên trả `gross - discount`, gia sư nhận như không có mã, **nền tảng chịu phần giảm**. Phần giảm ghi bằng tài khoản hệ thống `PromotionExpense` trong đúng một journal `Release`, nên mọi journal vẫn cân bằng 0 và kiểm toàn vẹn không đổi; lãi gộp thực là `PlatformRevenue + PromotionExpense`. Hoàn tiền trả đúng số học viên đã trả. Dẫn chứng: [ADR 0016](../adr/0016-ngu-nghia-tien-cua-coupon.md), [seq-ma-giam-gia](../diagrams/seq-ma-giam-gia.md).

**37. Hai người cùng dùng nốt lượt cuối của một mã thì sao? Có dò mã được không?**
Áp mã nằm trong cùng giao dịch tạo lịch và khoá dòng mã (`FOR NO KEY UPDATE`) nên không vượt giới hạn; test 6 yêu cầu song song khi còn 2 lượt cho đúng 2 thành công. Kiểm mã bị giới hạn 10 lần mỗi phút và mọi lỗi (không có, tắt, chưa tới hạn) cùng trả `coupon.not_found`. Hạn chế thật: học viên luôn trả tối thiểu 10.000 đồng, mỗi lịch một mã, IPN đến muộn sau khi lịch hết hạn không khôi phục lượt, và **chưa thử với VNPay sandbox thật**. Dẫn chứng: ADR 0016.

**38. Điểm AI chấm bài có đáng tin không? Học viên bị tính điểm theo AI à?**
Không. Điểm AI (`ai_score`) chỉ để tham khảo và giao diện ghi rõ; điểm chốt (`final_score`) luôn do gia sư nhập, và chỉ điểm chốt kích hoạt XP chấm bài. AI lỗi (tắt, ngoại tuyến, sai schema JSON) thì không lưu gì. Nói thẳng: prompt chấm chưa có bộ eval chất lượng và chưa thử với Ollama thật, nên chưa có số liệu độ chính xác. Dẫn chứng: [seq-bai-tap](../diagrams/seq-bai-tap.md).

**39. Quiz Battle chống gian lận thế nào? Mất mạng giữa trận thì sao?**
Server giữ đáp án đúng và đồng hồ; câu hỏi gửi không kèm đáp án; đáp án chỉ nhận lần đầu và trước hạn; client chỉ đếm ngược từ `deadline`. Mất kết nối quá 30 giây thì xử thua, người còn lại không được cộng XP và không vào bảng xếp hạng để chống farm bằng hai tài khoản; nối lại trong hạn thì nhận lại câu đang mở. Người không thuộc trận không được vào group nhận sự kiện (chống IDOR). Dẫn chứng: [ADR 0018](../adr/0018-quiz-battle.md), [seq-quiz-battle](../diagrams/seq-quiz-battle.md).

**40. Quiz Battle chạy nhiều instance được không? Khởi động lại API thì sao?**
Chưa. Trạng thái trận sống trong bộ nhớ một instance (giống bảng trắng); nhiều instance cần sticky session hoặc backplane và chuyển trạng thái phòng sang nơi dùng chung. Khởi động lại giữa trận thì trận đó bị đóng `Abandoned`, không XP; chấp nhận được cho một trò chơi ngắn và vì Render Free chạy một instance. CSDL chỉ giữ kết quả cuối, ghi một lần trong một giao dịch. Dẫn chứng: ADR 0018.

**41. "Thu hồi token" là gì? Vì sao refresh cookie HttpOnly lại tắt mặc định?**
Access token mang claim `sst` (HMAC của security stamp), được kiểm ở `OnTokenValidated` với cache tối đa 60 giây; khoá tài khoản hoặc đặt lại mật khẩu thì token cũ nhận 401 ngay trên cùng instance, thay vì sống tới 15 phút. Refresh cookie HttpOnly đã cài (có chống CSRF bằng header `X-Client` và kiểm `Origin`) nhưng tắt mặc định vì web (`*.pages.dev`) và API (`*.onrender.com`) khác site: cookie bên thứ ba bị Safari/Firefox chặn nên đăng nhập có thể hỏng im lặng; cần domain cùng site trước khi bật. Chưa thử trên trình duyệt thật. Dẫn chứng: [ADR 0017](../adr/0017-refresh-token-cookie.md).

**42. Thu hồi token còn lỗ hổng nào?**
Ba điểm đã ghi: (a) kết nối SignalR đang mở không bị cắt (chỉ kết nối mới bị từ chối); (b) token phát hành trước khi có claim `sst` sống tới hết 15 phút, một lần khi triển khai; (c) nếu CSDL lỗi khi tra cứu thì coi token còn hiệu lực (fail-open có chủ đích, có log cảnh báo) để sự cố thoáng qua không đá người dùng hợp lệ ra. Hiện chạy một instance nên bộ nhớ đệm không lệch. Dẫn chứng: ADR 0017.

**43. Gamification chống cộng XP trùng thế nào?**
`xp_events` có chỉ mục duy nhất `(user_id, kind, ref_id)`, XP và huy hiệu ghi trong cùng giao dịch với sự kiện gốc (hoàn thành buổi, đánh giá, nộp và chấm bài, Quiz Battle), nên thử lại hay xử lý lặp không cộng hai lần. Cấp = `floor(sqrt(XP/100)) + 1`. Dẫn chứng: [erd](../diagrams/erd.md) mục 5.

**44. Blog có nguy cơ XSS không? Ảnh bìa lấy từ đâu?**
Server không render HTML; web dùng `react-markdown` và mobile `flutter_markdown_plus`, bỏ HTML thô, liên kết chỉ http, https, mailto, ảnh chỉ https, không dùng WebView. Đánh đổi thật: CSP web mở `img-src https:` để hiện ảnh bìa từ host bất kỳ, nên chủ host ảnh thấy được IP người xem; có thể siết lại trong `web/build/pagesHeaders.ts`. Blog trên mobile chỉ đọc.

**45. Đăng nhập Google đã chạy thật chưa?**
Có đủ mã ở backend (`POST /api/auth/google`), web (Google Identity Services) và mobile (`google_sign_in` 7) và có test với bộ kiểm token giả; nút ẩn khi chưa cấu hình Client ID. **Chưa thử với Client ID thật** vì cần tạo trong Google Cloud Console. Dẫn chứng: [VIEC-CUA-TOI](../VIEC-CUA-TOI.md), [BAO-CAO-DEM](../BAO-CAO-DEM.md).
