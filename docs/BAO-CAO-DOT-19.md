# Báo cáo Đợt 19: video giới thiệu ứng dụng

Ngày 2026-12-19 → 2026-12-20, nhánh `feat/lop-hoc-tuong-tac`. Không đụng `main`, Neon, Render, Cloudflare. Không đọc `C:\DoAn\keys`: mật khẩu demo chỉ đi qua script đọc `demo-local.env`, không in ra, và màn đăng nhập không được quay. Video và tệp tạm không vào git (`tools/video/out/` trong `.gitignore`).

## Tóm tắt

| Việc | Kết quả |
|---|---|
| Video giới thiệu có lời | ☑ `C:\DoAn\video-gioi-thieu\GiaSuViet-gioi-thieu.mp4`, 1920×1080, 30 fps, **10,01 phút**, 22,8 MB (giới hạn 300 MB) |
| Bản không lời | ☑ `GiaSuViet-khong-tieng.mp4`, 13,7 MB (cùng hình, chỉ còn tiếng lời giảng mẫu / câu hỏi giọng nói) |
| Phụ đề | ☑ Cháy trong hình + `GiaSuViet-gioi-thieu.srt` |
| Lời thoại | ☑ `docs/video/loi-thoai.md`, 12 cảnh, 109 câu, đọc bằng edge-tts giọng NamMinh |
| Tự soát | ☑ Ảnh mỗi 5 giây (`tools/video/review.mjs`), cảnh khách QR soát từng 0,5 giây quanh khoá trình chiếu |
| Lỗi thật của app tìm ra khi quay | 4 lỗi, đã sửa, có test (mục 3) |
| Thay đổi backend | 1: chế độ demo nhanh cho kiểm tra nhanh trong lớp (`AI:LiveQuiz:FastDemo`, `--fast-quiz`) |
| Migration mới | Không |

Mục tiêu ban đầu là khoảng 8 phút; người dùng sau đó chốt **9–10 phút**. Bản cuối dài 10,01 phút.

## 1. Video có gì

12 cảnh, phong cách "Vở ô li": giấy kẻ ô có lề đỏ, logo ở góc, tiêu đề cảnh kèm số thứ tự, chuyển cảnh mờ dần. Cảnh lớp học đặt hai máy cạnh nhau (gia sư | học viên); cảnh khách QR đặt ba khung (máy gia sư | điện thoại khách trên web | màn trình chiếu).

| # | Cảnh | Nội dung |
|---|---|---|
| 00 | Mở đầu | Logo, đề tài, nhóm 23DTHA7 HUTECH, GVHD; ba thành viên (chỉ tên, không gán vai trò); điểm khác biệt |
| 1 | Giao diện Vở ô li | Trang chủ học viên, đổi sáng → tối |
| 2 | Tìm gia sư bằng câu tự nhiên, đặt lịch, thanh toán | Gợi ý gia sư bằng embedding, đặt 1 buổi, thanh toán qua cổng giả lập |
| 3 | Phòng học 1-1 | Chân dung khi tắt camera, mức hiểu bài realtime, bảng trắng, đồng hồ giải lao |
| 4 | Lời giảng Whisper, "Em chưa hiểu", kiểm tra nhanh | Lời giảng mẫu đưa vào luồng ghi âm (chỉ chế độ demo), chép chữ trực tiếp, trợ giảng giảng lại, AI soạn câu hỏi từ lời giảng |
| 5 | Bài ôn từ chính buổi học | Chạy nền có tiến trình, thẻ ghi nhớ + trắc nghiệm |
| 6 | Lớp nhóm | 1 gia sư + học viên, lưới video |
| 7 | Khách QR | Mã QR, khách vào bằng web, kiểm tra nhanh kiểu Kahoot, hỏi đáp ẩn danh, bình chọn, màn trình chiếu |
| 8 | Trợ giảng AI | Chụp bài tập (mô hình thị giác cục bộ, gợi ý từng bước), hỏi bằng giọng nói |
| 9 | Thói quen học | Học tập trung trồng cây, thẻ ôn Leitner, huy hiệu, widget "Buổi học tới" |
| 10 | Kiểm thử | Unit 2190, Integration 1151, AiEval 49, mobile 1235, web 694 |
| 11 | Kết | Cảm ơn, tên nhóm |

Mỗi tính năng theo thứ tự **vấn đề → bấm gì → kết quả → khác gì**. Thao tác chạm chỉ xảy ra **sau khi câu nói xong**, kèm khung vàng chỉ đúng chỗ đang nói tới.

Trung thực trong video:
- Đoạn chờ AI dài được cắt, chỉ còn vài giây với chữ "AI đang xử lý… · thời gian thật N giây · <việc AI đang làm>", ghi đúng số giây thật.
- Kiểm tra nhanh trong lớp quay bằng model 3B (`--fast-quiz`), có chú thích trên hình "mặc định 7B chậm hơn".
- Thanh toán dùng cổng giả lập, lời đọc nói rõ không có tiền thật.
- Lời giảng mẫu đưa vào luồng ghi âm chỉ ở chế độ demo; phần chép chữ vẫn chạy thật qua Whisper.
- Máy ảo không có camera, nên lời đọc nói rõ cả hai tắt camera.

## 2. Cách làm

Toàn bộ quay tự động, dựng bằng script, lặp lại được (`tools/video/`):

| Tệp | Vai trò |
|---|---|
| `scenes.mjs` | Kịch bản: mỗi cảnh là các nhịp `say` (câu đọc) + `run`/`show`/`tap` (thao tác) + `wait` (chờ AI, có nhãn) |
| `director.mjs` | Đạo diễn: điều khiển hai app trên máy ảo qua tác tử `integration_test` (long-poll cổng 7777), mở web khách/máy chiếu bằng Playwright, ghi dòng thời gian |
| `emu-grpc.mjs` | Lấy khung hình hai màn máy ảo qua gRPC `streamScreenshot` |
| `clean-rec.mjs` | Bỏ khung hình hỏng của máy ảo (mục 4) |
| `tts.mjs`, `loi-thoai.mjs` | Đọc lời (edge-tts), xuất `docs/video/loi-thoai.md` |
| `edit.mjs` | Dựng từng cảnh và ghép: nền, khung máy, nhãn, phụ đề, khung vàng, che khoá trình chiếu, cắt khoảng lặng, ghép tiếng |
| `review.mjs` | Ảnh tờ soát mỗi 5 giây |

Máy ảo: một AVD, hai màn hình (học viên màn 0, gia sư màn ảo), `-memory 2048`. Dữ liệu `--reset` trước khi quay.

## 3. Lỗi thật của app tìm ra khi quay (đã sửa, có test)

| Lỗi | Sửa | Commit |
|---|---|---|
| `--reset` buổi tối (vắt qua nửa đêm) không có buổi 1-1 sau 5 phút | Seed tính theo giờ thật, có test | `be57f62` |
| Vé màn trình chiếu chỉ cần mã QR công khai | Cần khoá riêng của gia sư, có test | `631c503` |
| Buổi 1-1: đối phương tắt camera hiện khung đen | Hiện chân dung như lớp nhóm, có test | `ad15b5b` |
| Thông báo "Bài ôn đã sẵn sàng" không tự ẩn, che nút "Gợi ý tiếp"; widget "Buổi học tới" cắt dòng giờ | Thông báo tự ẩn sau 5 s; widget cao 2 ô (test đỏ 1/3 trên mã cũ, xanh 3/3) | `7c3cd46` |

Thêm một thay đổi backend: **kiểm tra nhanh trong lớp với 7B quá chậm** (98–150 s, app gia sư bỏ ở 150 s, HTTP 499). Thêm `AI:LiveQuiz:FastDemo` (`demo-local.sh --fast-quiz`): khi bật, chỉ kiểm tra nhanh dùng `qwen2.5:3b-instruct`; mặc định vẫn 7B; Production để `false`. Có unit test (mặc định, bật, cờ khác không ảnh hưởng, model rỗng thì API không khởi động, nhà cung cấp khác bỏ qua) và integration test (model 3B được truyền tới AI). Commit `25dfe28`. Khi quay: đổi model 12,8 s + soạn 20 s, lần đầu đạt. Đánh đổi: câu 3B đôi khi cụt (vd. "…có nghiệm khi Δ ≥" với đáp án 0) — để lại cho Đợt 20 xử lý.

## 4. Khó khăn về quay và cách xử lý (công cụ, không phải app)

1. **`screenrecord` trong máy ảo không quay được màn ảo của gia sư** ("Invalid physical display ID"), và màn 0 ngừng nhận khung sau màn giải lao. Bộ quay console của máy ảo chỉ quay một màn mỗi lúc và ở 1080×2400 làm cả máy chậm hẳn. → Chuyển sang **gRPC của máy ảo**: lấy khung 720×1600 của cả hai màn, ffmpeg trên máy tính ghi 30 fps.
2. **Khung hình hỏng**: khi máy thiếu RAM, màn ảo của gia sư thỉnh thoảng trả khung vẽ dở (sọc đen chéo, hoặc gần như đen hẳn với vài vệt chữ). Bộ lọc `clean-rec.mjs` xét ảnh xám 180×800 chia 6 cột: cột có ≥ 40 lần chuyển đen tuyền/không đen, hoặc ≥ 60% hàng đen tuyền mà vẫn có vệt nội dung, là khung hỏng; khung hỏng được thay bằng khung tốt liền trước. Chỉ áp cho máy gia sư (máy học viên chưa từng gặp lỗi này, nền launcher tối dễ bị nhận nhầm). Bản 3 cột đầu tiên sót 9 khung hỏng một phần — tìm ra nhờ quét lại cả video thành phẩm, đã sửa. Mỗi cảnh lớp học bỏ 120–330 khung (3–5%). Quét lại video cuối: chỉ còn 3 chỗ máy đánh dấu, xem tận mắt đều là khung bình thường (chuyển cảnh mờ, hộp thoại làm tối nền, màn hình chính có widget).
3. **Đạo diễn treo giữa cảnh**: phản hồi long-poll tới tác tử bị rớt khi thiếu RAM → gửi lại lệnh nếu quá 3 s chưa có kết quả.
4. **Đạo diễn sập ở bước thanh toán**: lệnh adb đồng bộ chặn vòng ghi khung vài giây rồi dồn hàng trăm khung vào ffmpeg → vỡ ống ghi. → adb bất đồng bộ, giới hạn ống ghi 64 MB.
5. **`--lan` làm app chặn cổng thanh toán giả lập** ("Đường dẫn thanh toán không an toàn"): đúng thiết kế (app chỉ mở cổng theo địa chỉ API đã cấu hình). → Quay cảnh thanh toán khi stack không `--lan`.
6. **Android Studio chiếm máy ảo**: Studio tự bật AVD ở chế độ nhúng, máy ảo riêng không khởi động được. Không tắt tiến trình của người dùng; chờ người dùng đóng Studio.
7. **Widget mất sau mỗi lần bật máy ảo** (`-read-only`): ghim bằng tay qua launcher trước khi quay cảnh 9, kiểm bằng `dumpsys appwidget`.
8. **Máy ảo crash một lần khi vừa khởi động** (mã 139): bật lại thì chạy.
9. **Độ dài**: bản đầu 11,9 phút. Rút còn ≈ 10 phút bằng: lời đọc nhanh hơn (TTS `+6%`, khi dựng phát nhanh thêm 1,07 lần, giữ cao độ); khoảng lặng > 1,2 s chỉ giữ 0,25 s hai đầu và 1 giây quanh lúc chạm; chờ AI dài chỉ còn ~1 giây có chữ. Cùng lúc sửa phụ đề hiện lâu hơn lời đọc.

## 5. Tự soát

- Ảnh mỗi 5 giây toàn bộ video: không còn khung sọc; tiêu đề không đè logo; nhãn máy đúng người; câu nào nói về gì thì hình có cái đó (có widget ở câu widget).
- Không lộ bí mật: không quay màn đăng nhập; khoá màn trình chiếu (`#k=…`) trong hộp thoại "Mời khách" được che mờ suốt lúc hộp thoại mở — soát từng 0,5 giây, kể cả khi hộp thoại xê dịch lúc có khách vào; mã 6 số và mã QR vào lớp là công khai theo thiết kế. Cổng thanh toán chỉ có mã giao dịch giả lập. Một lần chạm nhầm mở màn đăng nhập Chrome trên máy ảo khi chưa quay — đã đóng, không có trong video.
- Tiếng khớp hình: lời đọc đặt đúng thời điểm của nhịp lúc quay; phụ đề theo độ dài thật của tiếng sau khi tăng tốc.

## 6. Kiểm thử

- Backend (chạy trong Docker vì Smart App Control chặn `dotnet test` trên máy): **Unit 2190, Integration 1151, AiEval 49**, 0 lỗi.
- Mobile: `bash mobile/scripts/test.sh` **1235 qua, 35 bỏ qua**; `flutter analyze` không lỗi.
- Web: không sửa trong đợt; số 694 lấy từ lần chạy trước.

## 7. Chưa làm / hạn chế

- Video quay trên máy ảo, không phải điện thoại thật; không có camera thật.
- Kiểm tra nhanh trong video dùng 3B; với 7B mặc định trên GPU 4 GB mất 98–150 s.
- Chụp bài tập (7B) trong video mất 43 s đọc đề + hơn một phút gợi ý, kết quả "chưa chắc" — Đợt 20 sẽ chọn sẵn bài cho kết quả "đã kiểm" nhanh nhất.
