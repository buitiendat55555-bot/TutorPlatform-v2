# Kịch bản demo bảo vệ

Thời lượng dự kiến 15 đến 20 phút. Nguyên tắc: **demo chạy hoàn toàn trên máy** (không phụ thuộc Internet, Render hay Neon). Bản cloud chỉ nhắc đến như phụ lục ([../DEPLOY-CHECKLIST.md](../DEPLOY-CHECKLIST.md)). Cách chạy từng thành phần: [../HUONG-DAN-CHAY.md](../HUONG-DAN-CHAY.md). Danh sách tài khoản demo: mục "Seed dữ liệu" trong [../../README.md](../../README.md). Mật khẩu **không** nằm trong tài liệu: xem bằng `dotnet user-secrets list --project backend/src/TutorPlatform.Api` (khoá `Seed:AdminPassword`, `Seed:DemoPassword`).

## A. Chuẩn bị (làm trước giờ bảo vệ)

| Mốc | Việc | Lệnh / ghi chú |
|---|---|---|
| Hôm trước | Chạy toàn bộ một lần để chắc mọi thứ lên | mục 2 của HUONG-DAN-CHAY; chạy `backend/scripts/test-in-docker.sh` nếu muốn có số mới |
| Hôm trước | Cài APK debug lên điện thoại thật cùng Wi-Fi, hoặc kiểm emulator có boot được | emulator Pixel_8 từng không boot nổi trên máy 16 GB RAM; điện thoại thật chắc hơn |
| Hôm trước | Có sẵn ảnh chụp và nhật ký dự phòng | `docs/screenshots/`, `docs/screenshots/phase-7/offline-smoke.txt` |
| **Khoảng 60 phút trước giờ demo** | Đặt lại dữ liệu demo | `infra/scripts/reset-demo.sh` (hoặc `.ps1`), gõ `reset`, rồi chạy API (tự migrate + seed). Phải làm đủ sớm vì phòng học chỉ mở từ 15 phút trước giờ bắt đầu buổi, và lịch "sắp tới" trong seed bắt đầu khoảng 1 giờ sau lúc seed |
| 30 phút trước | Bật Ollama (nếu chưa), nạp sẵn model | hỏi trợ giảng một câu để tránh lượt lạnh (7B lạnh khoảng 23 s; API có warmup khi `AI:WarmupOnStartup=true`) |
| 30 phút trước | Mở sẵn các cửa sổ | trình duyệt A (học viên), trình duyệt B hoặc cửa sổ ẩn danh (gia sư), tab Mailpit `http://localhost:8025`, tab Scalar `http://localhost:5080/scalar`, tab admin, mobile |
| 10 phút trước | Kiểm tra nhanh | `curl http://localhost:5080/health` trả 200; admin vào được "Tổng quan trợ giảng AI" thấy Ollama sẵn sàng |
| Trước khi vào | Đóng ứng dụng nặng | RAM 16 GB: tắt bớt để Ollama không swap |

Nếu máy yếu: chạy `AI__ChatModel=qwen2.5:3b-instruct` để nhanh hơn (TTFT khoảng 3,5 s) và **nói rõ** chất lượng thấp hơn, chưa đạt ngưỡng đánh giá (ADR 0013, 0014).

## B. Kịch bản từng bước

Tài khoản: học viên `minhanh.nguyen@demo.tutorplatform.local`, học viên thứ hai `khanhlinh.le@...`, gia sư `lan.nguyen@...` (Toán THPT), `quan.tran@...` (IELTS), admin `admin@tutorplatform.local`, hồ sơ chờ duyệt `ducanh.vo@...`.

| # | Phút | Việc | Điểm cần nói | Sơ đồ / ADR |
|---|---|---|---|---|
| 1 | 0-2 | Mở sơ đồ kiến trúc, nêu 3 điểm: Clean Architecture, AI chạy cục bộ, một API cho web và mobile | bản cũ là ASP.NET MVC gọi Groq cloud; bản mới có API, mobile, AI cục bộ | [kien-truc](../diagrams/kien-truc.md), ADR 0001, 0012 |
| 2 | 2-4 | Khách (chưa đăng nhập): trang chủ, tìm gia sư lọc "Toán" + cấp THPT + khoảng giá, sắp xếp theo đánh giá, mở hồ sơ | bộ lọc đồng bộ URL; hồ sơ công khai không lộ email/userId | [use-case](../diagrams/use-case.md) |
| 3 | 4-7 | Học viên `minhanh`: đặt lịch với `lan.nguyen`, chọn buổi trống, "giữ chỗ"; mở trang thanh toán giả lập, bấm **thành công**; vào Lịch học thấy "Chờ xác nhận"; vào Ví thấy tiền "Đang giữ" | trả trước, tiền nằm trong escrow; giữ chỗ 15 phút; trùng giờ bị exclusion constraint chặn; cổng giả lập gọi **cùng handler IPN** như VNPay | [seq-dat-lich](../diagrams/seq-dat-lich.md), [seq-thanh-toan-ipn](../diagrams/seq-thanh-toan-ipn.md), ADR 0004, 0006, 0007 |
| 4 | 7-9 | Cửa sổ gia sư `lan.nguyen`: thấy lịch mới, bấm **xác nhận**; quay lại cửa sổ học viên: **toast thông báo xuất hiện không cần tải lại** | thông báo lưu DB và phát sau khi commit | [seq-signalr-chat](../diagrams/seq-signalr-chat.md), ADR 0008 |
| 5 | 9-10 | Chat: `khanhlinh` nhắn `quan.tran` ở hai cửa sổ, gửi thêm một ảnh | tin nhắn hiện ngay ở bên kia; đã đọc, đang gõ; người nhận offline thì nhận thông báo | ADR 0008 |
| 6 | 10-11 | Phòng học (chỉ vào được trong cửa sổ giờ học): hai cửa sổ vào phòng, vẽ trên bảng trắng, bên kia thấy ngay; bật video nếu có camera | WebRTC P2P, signaling qua SignalR; chỉ có STUN nên có link Jitsi dự phòng; **chưa thử camera/mic thật qua NAT/TURN** | ADR 0009 |
| 7 | 11-15 | **Trợ giảng AI** (học viên): (a) hỏi một bài Toán ở chế độ **Gợi ý**: không đưa thẳng đáp án; (b) chọn tài liệu ghi chú demo và hỏi theo tài liệu: câu trả lời có `[1]` bấm mở đoạn trích; (c) sinh quiz, làm bài, xem điểm; (d) gợi ý gia sư: gõ "tìm gia sư Toán lớp 11 ngân sách 300.000 đ"; (e) bấm ghi âm đặt câu hỏi bằng giọng nói | stream SSE từng token; RAG lọc quyền trước khi tìm; trích dẫn được server kiểm; quiz chấm ở server; gợi ý gia sư là embedding + bộ lọc cứng. **Nói thẳng**: token đầu mất khoảng 9 s với 7B trên máy 4 GB VRAM, mục tiêu dưới 3 s chưa đạt; độ chính xác tiếng Việt của Whisper chưa đo (chưa có mẫu giọng thật) | [seq-tro-giang-rag](../diagrams/seq-tro-giang-rag.md), ADR 0012, 0013, 0014 |
| 8 | 15-16 | Chứng minh offline: mở `docs/screenshots/phase-7/offline-smoke.txt` (mạng Docker cô lập, `curl https://example.com` thất bại mà AI vẫn trả lời). Nếu đã tập: tắt Wi-Fi rồi hỏi lại một câu | **nói thẳng**: lớp (c) tắt Wi-Fi thật chưa làm trong tài liệu; chỉ làm live nếu đã tập trước, vì Ollama phải chạy sẵn | ADR 0014 |
| 9 | 16-18 | Mobile (điện thoại hoặc emulator): đăng nhập, tìm gia sư, Lịch học, chat, màn trợ giảng | cùng API và cùng hub với web; thanh toán qua WebView; chưa có thông báo đẩy FCM | ADR 0011 |
| 10 | 18-20 | Admin: duyệt hồ sơ chờ duyệt `ducanh.vo`; mở khiếu nại đang mở; mở yêu cầu rút tiền chờ duyệt (gia sư Lan); mở **kiểm toàn vẹn sổ cái**; mở **Tổng quan trợ giảng AI** | sổ cái ghi sổ kép, tổng số dư bằng 0; trang AI không trả nội dung hội thoại, chỉ số liệu | [state-booking](../diagrams/state-booking.md), ADR 0006 |

## B2. Phần bổ sung cho chức năng mới (5 đến 6 phút, thêm vào hoặc thay mục 5, 6)

Cách dựng nhanh: `bash infra/scripts/demo-local.sh` ([../CHAY-DEMO-LOCAL.md](../CHAY-DEMO-LOCAL.md)); web http://localhost:5174, API http://localhost:5081, Mailpit http://localhost:8126; mật khẩu chung của tài khoản demo nằm trong `C:\DoAn\keys\demo-local.env` (hoặc chạy với `--show-passwords`, không chiếu lên màn hình). Dữ liệu tính thời gian tương đối theo lúc seed nên chạy `--reset` vào buổi sáng ngày bảo vệ.

| # | Phút | Việc | Điểm cần nói | Sơ đồ / ADR |
|---|---|---|---|---|
| 11 | +0-1 | Học viên `minhanh`: đặt lịch với `lan.nguyen`, nhập mã `CHAOBAN10` ở bước Xem lại, thấy số phải trả giảm; thanh toán giả lập | học viên trả `gross - discount`, gia sư nhận đủ, nền tảng chịu phần giảm bằng tài khoản `PromotionExpense`; tối thiểu 10.000 đồng | [seq-ma-giam-gia](../diagrams/seq-ma-giam-gia.md), ADR 0016 |
| 12 | +1-2 | Admin: mở "Mã giảm giá" xem lượt dùng; mở tài chính và kiểm toàn vẹn | sổ cái vẫn cân bằng 0 khi có mã; mã đã dùng không đổi giá trị (409) | ADR 0016 |
| 13 | +2-3 | Gia sư `lan` giao bài tập cho `minhanh`; học viên nộp; bấm **AI chấm sơ bộ**; gia sư chấm điểm cuối | điểm AI chỉ tham khảo, điểm chốt do gia sư; lỗi AI không lưu gì; chưa có eval chất lượng chấm bài | [seq-bai-tap](../diagrams/seq-bai-tap.md) |
| 14 | +3-4 | Học viên mở **Thành tích**: XP, cấp, huy hiệu vừa nhận | mỗi sự kiện cộng đúng một lần (chỉ mục duy nhất); XP cùng giao dịch với sự kiện gốc | [erd](../diagrams/erd.md) mục 5 |
| 15 | +4-6 | **Quiz Battle**: `minhanh` tạo phòng, `khanhlinh` (cửa sổ khác) vào bằng mã, cả hai Sẵn sàng, chơi 5 câu, xem tổng kết; mở bảng xếp hạng | server giữ đáp án và đồng hồ; mất kết nối quá 30 giây bị xử thua và không XP; trạng thái sống ở một instance | [seq-quiz-battle](../diagrams/seq-quiz-battle.md), ADR 0018 |
| 16 | tuỳ chọn | Khách mở **Blog**; admin mở quản trị blog và xem trước | Markdown an toàn, không render HTML thô | ảnh `docs/screenshots/blog/` |
| 17 | tuỳ chọn | Admin khoá một tài khoản đang đăng nhập ở cửa sổ khác; request kế tiếp của tài khoản đó nhận 401 | thu hồi access token tức thì bằng claim `sst`, không đợi 15 phút | ADR 0017 |

Nếu mục 15 trục trặc (mạng hub, hai cửa sổ): dùng ảnh `docs/screenshots/quiz-battle/` và nói rõ đây là ảnh dự phòng. Mobile: các màn mới có ảnh golden, **chưa chạy trên emulator hay thiết bị thật** (nói thẳng nếu được hỏi).

Mốc kết: nêu 3 hạn chế thật (mục D) trước khi hội đồng hỏi.

## C. Phương án dự phòng

| Sự cố | Cách xử lý |
|---|---|
| Ollama chậm hoặc treo | chuyển sang 3B (`AI__ChatModel`) rồi khởi động lại API, hoặc đặt `AI__Provider=Fake` chỉ để minh hoạ luồng giao diện và **nói rõ là giả lập**; mở ảnh/bảng đánh giá trong ADR 0013, 0014 |
| API báo trợ giảng ngoại tuyến | kiểm Ollama ở `localhost:11434`; ngắt mạch tự đóng sau 30 s; health `/health` vẫn 200 (trạng thái Degraded) |
| Phòng học báo chưa tới giờ | cửa sổ vào là `[bắt đầu - 15 phút, kết thúc + 30 phút]`; dùng ảnh chụp trong `docs/screenshots/` hoặc chạy lại `reset-demo` đúng thời điểm |
| Video không nối | dùng link Jitsi dự phòng, hoặc chỉ demo bảng trắng; nêu rõ hạn chế NAT/TURN |
| Emulator không lên | dùng điện thoại thật hoặc ảnh trong `docs/screenshots/phase-6/` |
| Windows chặn DLL khi chạy test | `backend/scripts/test-in-docker.sh` (không cần khi chỉ demo) |
| Mất mạng toàn bộ | demo vẫn chạy được (Mailpit, Postgres, Ollama đều cục bộ); chỉ video STUN công cộng và Jitsi cần mạng |
| Dữ liệu demo "cũ" | chạy lại `infra/scripts/reset-demo.sh` rồi API |

## D. Ba hạn chế nói trước, không để hội đồng tự phát hiện

1. **TTFT chưa đạt dưới 3 s** trên máy dev (RTX 3050 4 GB, 16 GB RAM): 7B nóng p50 9,25 s, 3B nóng p50 3,55 s với 5 đoạn RAG (ADR 0014); chưa có số đo cho GPU 8 GB. 3B nhanh hơn nhưng không đạt ngưỡng chất lượng.
2. **Offline lớp (c) chưa làm**: đã chứng minh bằng test CI và mạng Docker cô lập, chưa thử tắt Wi-Fi thật.
3. **Chưa thử với dịch vụ thật**: VNPay sandbox (mới có test IPN giả lập và cổng giả lập), Google Client ID thật, camera/mic qua NAT/TURN. Bản cloud (Neon, Render, Pages) đã chạy nhưng chưa có chức năng mới (5 migration chưa áp), chưa có Tunnel cho AI. Các màn mobile mới chưa chạy trên emulator hay thiết bị thật. Whisper tiếng Việt chưa đo độ chính xác.
