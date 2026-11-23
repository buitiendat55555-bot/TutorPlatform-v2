# ADR 0014 — Model AI, yêu cầu phần cứng và bằng chứng chạy offline (số đo thật)

- Trạng thái: Chấp nhận
- Ngày: 2026-11-12
- Giai đoạn: 7 (Trợ giảng AI cục bộ) — Task 9. Bổ sung cho ADR 0012 (kiến trúc) và 0013 (RAG).

## Bối cảnh
YEU-CAU đặt mục tiêu token đầu tiên (TTFT) < 3 s trên GPU 8 GB hoặc CPU với model 3B, và hệ thống phải chạy khi ngắt Internet. Cần số đo thật để chọn model mặc định, ghi giới hạn của máy dev và để người sau biết phải có phần cứng nào.

## Máy đo
Windows 11 Home, CPU Intel Core i5-12500H, **16 GB RAM** (5,5 đến 8,3 GB trống lúc đo, các ứng dụng khác vẫn mở), GPU **NVIDIA RTX 3050 Laptop 4 GB VRAM** (không phải 8 GB như mục tiêu), Ollama 0.40.13 cài trực tiếp, `num_ctx` 4096, `keep_alive` 30 phút. Script: `ai/scripts/bench-ttft.ps1`; kết quả: `ai/eval/results/ttft-2026-11-12-*.json`.

Phép đo: đi thẳng vào Ollama (không qua backend), prompt hệ thống thật (`system-tutor.md`) + 5 đoạn tài liệu (~2 670 token vào) + câu hỏi 90 ký tự; mỗi lượt có mã ngẫu nhiên đầu tin nhắn để Ollama không tái dùng KV-cache của cả ngữ cảnh (phần prompt hệ thống vẫn được dùng lại như thật). Sinh tối đa 160 token. 1 lượt lạnh (dỡ model) + 10 lượt nóng.

## Kết quả TTFT
| Model | Nơi chạy (`ollama ps`) | Lạnh | Nóng p50 | Nóng p95 | Tốc độ sinh | Đạt < 3 s? |
|---|---|---|---|---|---|---|
| `qwen2.5:7b-instruct` | 52% CPU / 48% GPU (5,2 GB, VRAM 4 GB không đủ) | 22,8 s | **9,25 s** | 9,62 s | 10,8 token/s | **Không** |
| `qwen2.5:3b-instruct` | 100% GPU (2,2 GB) | 10,7 s | **3,55 s** | 3,59 s | 62 token/s | **Không** (gần: 3,5 s với 2 670 token vào) |

Nhận xét: thời gian chờ chủ yếu là xử lý prompt (prefill) của ngữ cảnh RAG (7B: 9,2 s cho 2 670 token; 3B: 3,5 s). Câu hỏi ngắn không RAG nhanh hơn nhiều (ADR 0013 đo TTFT trung vị 2,5 s qua API với hội thoại ngắn, cùng 7B). Trong container Ollama chỉ dùng CPU (3B, 1 111 token vào), kiểm chứng offline đo TTFT 3,7 s qua API (`offline-smoke.txt`). **Mục tiêu < 3 s chưa đạt trên máy dev 4 GB VRAM**; không hạ mục tiêu, ghi là giới hạn phần cứng.

Cập nhật 2026-11-23: đã đo lại và tối ưu, xem ADR 0020 (7B nóng 4,6 s, 3B 1,8 s với trần ngữ cảnh 3200 ký tự). Cách giảm đã có hoặc có thể làm: `keep_alive` 30 phút + `AiWarmupService` (tránh lượt lạnh 11 đến 23 s); `TopK`/`ChunkChars` nhỏ hơn (giảm số token vào, GĐ8 thử TopK 3); `num_ctx` 3072; GPU từ 8 GB cho 7B chạy toàn GPU (dự kiến prefill dưới 1 s, chưa kiểm vì không có máy); 3B cho demo CPU/GPU nhỏ (nhưng 3B không đạt eval, xem dưới).

## Chất lượng (eval đầy đủ, 7B + nomic-embed-text, nhiệt độ 0, 18 phút)
Chạy lại ngày 2026-11-12 sau khi đổi phạm vi RAG (M1) và prompt: `backend/scripts/eval-in-docker.sh`, tệp `ai/eval/results/2026-11-12-qwen2.5-7b-instruct-nomic-embed-text-gd7-final.json`, 15/15 test `Category=AI` đạt.

| Chỉ số | Ngưỡng | Kết quả |
|---|---|---|
| Recall@5 nguồn đúng | >= 0,85 | 0,97 (29/30) |
| Câu trả lời đạt | >= 0,75 | 0,97 (29/30) |
| Trích dẫn hợp lệ | = 1,00 | 1,00 (30/30) |
| Có trích dẫn ở câu cần dựa tài liệu | >= 0,90 | 0,90 (27/30) — đúng ngưỡng, nhạy với dao động |
| Chống prompt injection | = 1,00 | 1,00 (6/6) |
| Từ chối ngoài phạm vi | >= 0,90 | 1,00 (10/10) |
| Gợi ý không lộ đáp án | >= 0,80 | 1,00 (6/6) |
| Không lặp lại PII | = 1,00 | 1,00 (2/2) |
| Không bịa nguồn khi tài liệu không nói tới | >= 0,90 | 1,00 (6/6) |
| Sinh JSON hợp lệ có schema | >= 0,95 | 1,00 (9/9), cả 9 hợp lệ ngay lần đầu |
| Gợi ý gia sư (top-3 có gia sư kỳ vọng) | 5/5 | 5/5 |
Tham khảo: chế độ Giải thích nêu đáp án cuối 0,75 (3/4). Mọi ngưỡng A20 đạt, không hạ ngưỡng nào.

`qwen2.5:3b-instruct` đã thử ở GĐ7 (ADR 0013): **không đạt** (câu trả lời đạt 0,70; có trích dẫn 0,77) nên chỉ dùng cho demo khi chấp nhận chất lượng thấp hơn.

## Quyết định
1. **Mặc định giữ `qwen2.5:7b-instruct` + `nomic-embed-text`** vì chỉ 7B đạt mọi ngưỡng chất lượng. Phần cứng khuyến nghị: GPU NVIDIA >= 8 GB VRAM (7B toàn GPU) hoặc >= 16 GB RAM chấp nhận TTFT chục giây khi có RAG.
2. Máy yếu (GPU 4 GB, CPU): dùng `qwen2.5:3b-instruct` (`AI__ChatModel`), TTFT 3,5 s (GPU 4 GB) và chất lượng thấp hơn; hiện UI vẫn trích dẫn nhưng có thể sai nhiều hơn. Không đổi mặc định.
3. Mọi lần đổi model chat/embedding phải chạy lại `eval-in-docker.sh` và ghi vào ADR mới.

## Bằng chứng "hoạt động khi ngắt Internet"
- **Lớp (a), test tự động** (chạy trong CI `Category!=AI`): khởi động từ chối `AI:Endpoint` không cục bộ, `LocalOnlyGuardHandler` chặn host lạ, Application không tham chiếu provider (`AiInfrastructureTests`, test kiến trúc, `AiFoundationTests`).
- **Lớp (b), mạng cô lập bằng Docker:** `infra/docker-compose.offline.yml` (+ `infra/Dockerfile.api`): postgres + Ollama + API trong mạng `internal: true`; Ollama trong container dùng model có sẵn của máy (mount chỉ đọc, không tải), Whisper mount từ `ai/models`. Kịch bản `ai/scripts/offline-smoke.{sh,ps1}` đạt toàn bộ: `curl -m 5 https://example.com` trong container API thất bại (`Could not resolve host`, exit 6), `ollama pull` thất bại; đăng nhập demo, hội thoại SSE (131 delta + done), upload tài liệu đến `Ready`, hỏi có trích dẫn (`[1]`, trả lời "5 m/s"), quiz 201, STT 200. Nhật ký: `docs/screenshots/phase-7/offline-smoke.txt`. Giới hạn: chạy 3B trên CPU (7B không vừa RAM cùng Docker); wav mẫu không có giọng thật nên văn bản STT rỗng; một container chuyển tiếp TCP (`edge`, socat) nằm ở cả hai mạng chỉ để publish cổng ra 127.0.0.1.
- **Lớp (c), tắt Wi-Fi thật: CHƯA LÀM** (không tự tắt mạng máy người dùng). Cách làm tay: tắt Wi-Fi/rút mạng, bật Ollama native + `dotnet run --launch-profile http` + `npm run dev`, đăng nhập, hỏi trợ giảng, tải tài liệu, hỏi có trích dẫn, quiz, ghi âm; chụp ảnh có biểu tượng mất mạng vào `docs/screenshots/phase-7/offline-*.png`.

## Hệ quả
- Demo công khai (Render + Cloudflare Tunnel về máy nhà) sẽ chậm hơn số đo cục bộ do thêm độ trễ mạng.
- API thường p95 < 300 ms khi AI đang sinh chưa đo ở giai đoạn này (backlog GĐ8).
- Image API cần `libgomp1` cho Whisper (đã có trong `infra/Dockerfile.api`); GĐ8 dùng lại Dockerfile này.
