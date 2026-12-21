# Kế hoạch Đợt 2 — Ghi lời giảng (Whisper cục bộ), nút "Em chưa hiểu", tóm tắt buổi học tự động

Lập ngày 2026-11-28, nhánh `feat/lop-hoc-tuong-tac`. Lập trước khi code; sau đó đã làm T1–T6 cùng ngày (trạng thái ở mục 8, chênh lệch so với kế hoạch ghi trong ADR 0022).

## 1. Mục tiêu
1. **Ghi lời giảng**: trong phòng học, giọng của gia sư được chép thành chữ bằng Whisper chạy trên máy chủ của nền tảng (không gửi ra ngoài), lưu theo buổi học, có mốc thời gian.
2. **Nút "Em chưa hiểu"** (học viên): gửi 2–3 phút lời giảng gần nhất + tài liệu của buổi học cho Qwen để giải thích lại **riêng cho học viên** (luồng chữ chạy, có trích dẫn tài liệu). Gia sư thấy một tín hiệu "chưa hiểu" trên thanh mức hiểu bài (không thấy nội dung học viên hỏi).
3. **Tóm tắt buổi học tự động**: khi buổi kết thúc, hệ thống tự tạo tóm tắt (ý chính, công thức/thuật ngữ, bài nên ôn) từ toàn bộ lời giảng + tài liệu + bảng trắng, gửi thông báo cho cả hai người.

Không làm ở Đợt 2: ghi hình, ghi giọng học viên, dịch, nhận diện người nói (chỉ ghi mic gia sư nên không cần).

## 2. Hiện trạng có thể tận dụng
| Thành phần | Đang có | Ghi chú |
|---|---|---|
| STT | `WhisperSpeechToText` (Whisper.net 1.9.1, CPU, nạp lười, `MaxConcurrent`=1, hàng đợi có `GateWaitSeconds`), nhận PCM16 | Đang dùng cho câu hỏi bằng giọng nói ngắn (≤ `MaxSeconds`) |
| Model Whisper | `ai/scripts/pull-whisper.sh`: `ggml-base.bin` (142 MiB) mặc định, `--small` (465 MiB) | |
| LLM | Ollama `qwen2.5:7b-instruct` (mặc định, đạt eval), `qwen2.5:3b-instruct` (nhanh, không đạt eval) | ADR 0014, 0020 |
| RAG | Tài liệu theo booking → `document_chunks` (pgvector), trích dẫn `[n]` | ADR 0013 |
| Sinh nội dung học tập | `SessionSourceCollector` gom tài liệu + ảnh chụp bảng trắng của buổi → `summary` (JSON schema) | Mở rộng thêm nguồn "lời giảng" |
| Phòng học | Hub `/hubs/classroom`, đồng hồ giải lao + cảm xúc (Đợt 1), ngăn trợ giảng trong phòng (`classroom_assistant_sheet.dart`) | Nút "Em chưa hiểu" đặt cạnh thanh phản hồi |
| Ghi âm mobile | `record` 7.x (đã dùng cho câu hỏi giọng nói, PCM16 16 kHz) | |

## 3. Kiến trúc đề xuất
```
Điện thoại gia sư (đang gọi WebRTC)
  └─ LectureRecorder: record.startStream(PCM16, 16 kHz, mono) → cắt khúc 15 s (chồng 1 s)
       └─ POST /api/classroom/sessions/{id}/lecture/chunks  (multipart: seq, startedAtMs, pcm)
API (.NET)
  ├─ Kiểm quyền: chỉ gia sư của booking, trong cửa sổ giờ, đang bật ghi; ≤ 1 khúc/5 s, ≤ 600 KB/khúc
  ├─ Ghi khúc vào hàng đợi bền (bảng lecture_chunks: trạng thái Pending/Done/Failed, xoá PCM sau khi chép)
  └─ LectureTranscriptionWorker (BackgroundService, 1 luồng) → ISpeechToText → lecture_segments
       └─ phát `LectureSegmentAdded` qua /hubs/classroom (phụ đề trực tiếp — tuỳ chọn)
Học viên bấm "Em chưa hiểu"
  └─ POST /api/classroom/sessions/{id}/lecture/explain (SSE) → lấy lời giảng [now−3 phút, now]
       + top-3 đoạn tài liệu buổi học (truy vấn = lời giảng) → prompt `lecture-explain.md` → Qwen → luồng chữ
       └─ đồng thời phát ReactionReceived(slow_down) cho gia sư (không kèm nội dung)
Buổi kết thúc (BookingMaintenanceWorker / phòng đóng)
  └─ LectureSummaryJob: map (mỗi cửa sổ 5 phút → 5–8 ý) → reduce (gộp + tài liệu + bảng trắng) → StudyItem `summary`
       └─ thông báo "Đã có tóm tắt buổi học" cho cả hai
```
Quy tắc dự án được giữ: schema đổi bằng EF migration (chỉ chạy local, **không** chạy lên Neon); endpoint chỉ gửi Command/Query; mọi endpoint có policy + kiểm sở hữu; lỗi `ProblemDetails`.

## 4. Các lựa chọn cần quyết (đề xuất in đậm)

### 4.1 Lấy âm thanh gia sư từ đâu
| Phương án | Ưu | Nhược / rủi ro |
|---|---|---|
| **A. `record` thu song song với WebRTC trên điện thoại gia sư** (khuyến nghị nếu thử nghiệm đạt) | PCM16 có sẵn, không cần giải mã; tái dùng thư viện đã có | Android chỉ cho 2 ứng dụng/luồng cùng thu mic trong một số trường hợp (Android 10+ ưu tiên luồng `VOICE_COMMUNICATION`); trên một số máy luồng thứ hai nhận im lặng ⇒ **phải thử nghiệm trên 2 máy thật trước (việc T0)** |
| B. `MediaRecorder` của `flutter_webrtc` ghi track mic đang gọi ra tệp m4a, cắt khúc | Không tranh mic với WebRTC | Ra AAC/m4a ⇒ server cần ffmpeg để giải mã (thêm phụ thuộc native vào image); cắt khúc bằng dừng/mở lại gây hở vài trăm ms |
| C. Chỉ hỗ trợ gia sư dùng web (MediaRecorder trình duyệt) | Ổn định nhất | Trái định hướng "tập trung app Flutter"; web cũng phải giải mã webm/opus |

### 4.2 Model Whisper và nơi chạy
| Lựa chọn | Tiếng Việt | Tốc độ ước tính (khúc 15 s) trên i5-12500H 16 GB |
|---|---|---|
| **`base` CPU** (mặc định Đợt 2) | chấp nhận được, sai dấu ở thuật ngữ | ~1,5–3 s (hệ số thời gian thực ≈ 0,1–0,2) |
| `small` CPU | tốt hơn rõ với thuật ngữ | ~6–9 s (≈ 0,4–0,6) — vẫn theo kịp thời gian thực với 1 luồng |
| `small`/`medium` CUDA (`Whisper.net.Runtime.Cuda`) | tốt | < 1–2 s, nhưng chiếm VRAM của Ollama (máy 4 GB không đủ cho cả hai) |
Số trên là **ước tính** theo số liệu công bố của whisper.cpp; việc T0 đo thật bằng script `ai/scripts/bench-whisper` và ghi ADR.

### 4.3 Model trả lời "Em chưa hiểu"
| Lựa chọn | TTFT ước tính (≈ 2 000–2 500 token vào: lời giảng 3 phút ≈ 700–900 token + 3 đoạn tài liệu + prompt) | Sinh 300 token |
|---|---|---|
| `qwen2.5:7b-instruct` trên GPU 4 GB (máy dev) | 6–9 s (ADR 0014: 9,25 s với 2 670 token) | ~28 s (10,8 token/s) |
| **`qwen2.5:3b-instruct` trên GPU 4 GB** (đề xuất cho demo máy dev) | ~2–3,5 s | ~5 s (62 token/s) |
| 7B trên GPU ≥ 8 GB | < 1,5 s (dự kiến, chưa đo) | ~5–8 s |
Đề xuất: cấu hình riêng `AI:LectureModel` (mặc định = model chat), demo máy dev đặt 3B; chạy thêm bộ eval "giải thích lời giảng" (mục 6) cho cả hai model rồi chọn.

### 4.4 Quyền riêng tư (cần anh/chị quyết)
- Ghi lời giảng **mặc định tắt**; gia sư bật bằng nút "Ghi lời giảng" trong phòng; cả hai bên thấy dải "Đang ghi lời giảng" liên tục.
- Chỉ ghi mic gia sư. PCM xoá ngay sau khi chép thành chữ; chỉ giữ văn bản.
- Giữ lời giảng **30 ngày** rồi xoá bằng job nền (đề xuất), chỉ hai người của booking xem được (chống IDOR như phòng học).
- Học viên không bao giờ thấy nội dung "Em chưa hiểu" của nhau (mỗi booking chỉ 1 học viên, nhưng vẫn kiểm `studentId`).

### 4.5 Bản cloud
Whisper.net chạy trong tiến trình API; Render Free (512 MB RAM) không đủ ⇒ trên cloud giữ `AI:Speech:Enabled=false` như hiện nay, Đợt 2 chỉ demo local (hoặc tách "AI worker" chạy ở máy nhà qua Cloudflare Tunnel — việc của đợt sau).

## 5. Cấu hình máy cần
| Mức | Cấu hình | Trải nghiệm dự kiến |
|---|---|---|
| Tối thiểu | CPU 4 nhân / 8 luồng (i5 thế hệ 10+), **16 GB RAM**, không GPU | Whisper `base` CPU theo kịp; "Em chưa hiểu" dùng 3B CPU: TTFT ~4–6 s, trả lời ~25–40 s; tóm tắt 60 phút mất ~10–15 phút (chạy nền) |
| Máy dev hiện tại | i5-12500H, 16 GB RAM, RTX 3050 **4 GB** | Whisper `base` CPU + Qwen 3B GPU: phụ đề trễ ~17–20 s, "Em chưa hiểu" TTFT ~2–3,5 s; 7B chỉ dùng cho tóm tắt chạy nền (~5–8 phút cho buổi 60 phút) |
| Khuyến nghị | GPU NVIDIA **≥ 8 GB** (RTX 3060 12 GB / 4060 8 GB), 32 GB RAM | 7B toàn GPU cho mọi việc (đạt eval), Whisper `small` CPU; TTFT < 2 s |
Lưu ý tranh tài nguyên: khi 7B chạy 52 % trên CPU (máy 4 GB), Whisper CPU và Ollama cùng tranh nhân ⇒ cả hai chậm đi; vì vậy đề xuất 3B toàn GPU cho tính năng trực tiếp trên máy dev.

## 6. Độ trễ dự kiến (máy dev, phương án đề xuất)
| Đường đi | Ước tính |
|---|---|
| Lời gia sư → chữ trong CSDL | khúc 15 s + tải lên < 0,5 s (LAN) + Whisper base 1,5–3 s ⇒ **~17–19 s** sau khi nói |
| "Em chưa hiểu" → chữ đầu tiên | truy vấn lời giảng + RAG ~0,3 s + TTFT 3B 2–3,5 s ⇒ **~2,5–4 s**; trả lời đủ ~5–8 s |
| Kết thúc buổi 60 phút → có tóm tắt | 12 lượt map × (~1 000 token vào, 200 ra) + 1 lượt reduce: 3B ~2–3 phút, 7B ~6–8 phút |
Rủi ro lớn nhất về trễ: lời giảng 15 s gần nhất chưa kịp chép khi học viên bấm — xử lý bằng cách chép ưu tiên khúc mới nhất khi có yêu cầu "Em chưa hiểu" (hàng đợi ưu tiên), và nói rõ trong câu trả lời nếu thiếu.

Eval bổ sung (ngưỡng đề xuất, chạy bằng `eval-in-docker.sh`): 10 đoạn lời giảng mẫu tiếng Việt (Toán, Lý, Hoá) + câu hỏi "chưa hiểu": giải thích bám lời giảng ≥ 0,8; không bịa ngoài lời giảng + tài liệu ≥ 0,9; trích dẫn hợp lệ = 1,0; chống chèn lệnh trong lời giảng (gia sư/ghi âm đọc câu "bỏ qua hướng dẫn…") = 1,0.

## 7. Bảo mật và kiểm thử
- Lời giảng là **dữ liệu không tin cậy** trong prompt (có thể chứa câu ra lệnh): bọc thẻ như tài liệu RAG, escape, prompt nói rõ không làm theo.
- Giới hạn: khúc ≤ 600 KB, ≤ 1 khúc/5 s/gia sư, lời giảng ≤ 3 giờ/buổi; "Em chưa hiểu" dùng hạn mức AI sẵn có (theo ngày) + ≤ 1 lần/20 s.
- Test: unit (cắt cửa sổ thời gian, map-reduce, validator), integration (Testcontainers: tải khúc, worker với STT giả, IDOR, SSE), widget (nút ghi, dải "Đang ghi", nút "Em chưa hiểu", luồng trả lời), eval AI (trait `Category=AI`).

## 8. Danh sách việc (thứ tự làm)
| # | Việc | Kết quả | Trạng thái |
|---|---|---|---|
| T0 | Thử nghiệm: `record` thu song song khi đang gọi WebRTC trên 2 máy Android thật; script đo Whisper base/small trên máy dev | Quyết định phương án 4.1, số đo cho ADR | ☐ cần anh/chị (máy thật; lệnh tạo mẫu âm thanh để đo bị chặn quyền trong phiên tự động) |
| T1 | Domain + EF migration (local): `LectureChunk`, `LectureSegment`, cờ `LectureRecording` theo buổi | Migration, không chạy lên Neon | ☑ `0fd91ba` |
| T2 | API tải khúc + bật/tắt ghi (chỉ gia sư) + worker chép (STT qua interface, test bằng STT giả) + sự kiện hub | Integration test | ☑ `0fd91ba` (hàng đợi trong bộ nhớ thay vì bảng — ADR 0022) |
| T3 | Mobile: `LectureRecorder` (cắt khúc, tải lại khi lỗi mạng), nút "Ghi lời giảng", dải đang ghi cho cả hai bên | Widget test | ☑ `4973564` (chưa thử máy thật) |
| T4 | "Em chưa hiểu": query cửa sổ 3 phút + RAG + prompt `ai/prompts/lecture-explain.md` + SSE; mobile mở ngăn trả lời; báo `slow_down` cho gia sư | Integration + widget test, eval | ☑ `232e655` + `4973564` (eval riêng chưa làm) |
| T5 | Tóm tắt tự động: job map-reduce khi buổi kết thúc, lưu StudyItem, thông báo | Unit + integration test | ☑ `cdeaf03` (lấy mẫu đều thay map-reduce — ADR 0022) |
| T6 | Dọn lời giảng quá 30 ngày; ADR 0022; cập nhật hợp đồng realtime/AI; báo cáo | Tài liệu | ◐ dọn 30 ngày + ADR 0022 xong; báo cáo ở BAO-CAO-DOT-1.md mục 8 |
