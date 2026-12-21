# ai/ — Trợ giảng AI chạy cục bộ

Thư mục chứa mọi thứ phục vụ trợ giảng AI ngoài mã nguồn backend:

| Đường dẫn | Nội dung |
|---|---|
| `scripts/` | Script tải model Ollama (`pull-models.*`) và tạo model tuỳ biến (`create-model.*`) |
| `prompts/` | Prompt hệ thống tiếng Việt, có phiên bản (front-matter `id`/`version`/`updated`); backend nạp lúc khởi động, thiếu file thì không chạy |
| `rag-samples/` | Tài liệu mẫu cho RAG và seed demo (giai đoạn 7) |
| `Modelfile` | Tuỳ chọn: model `tutorplatform-qwen` (chỉ `num_ctx`, `temperature`; system prompt nằm ở `prompts/`) |
| `eval/` | Bộ câu hỏi đánh giá `*.jsonl` (giai đoạn 7, Task 3) |

Model mặc định: `qwen2.5:7b-instruct` (chat) và `nomic-embed-text` (embedding, 768 chiều).

## Yêu cầu phần cứng gợi ý
| Máy | Model chat | Ghi chú |
|---|---|---|
| GPU NVIDIA từ 8 GB VRAM | `qwen2.5:7b-instruct` (~4,7 GB) | Mặc định; đạt mọi ngưỡng đánh giá. Chưa đo TTFT trên 8 GB (không có máy) |
| GPU 4 GB (RTX 3050 Laptop) + 16 GB RAM | `qwen2.5:7b-instruct` | Chạy 52% CPU/48% GPU: TTFT nóng p50 **9,3 s** với 5 đoạn RAG, 10,8 token/s, lạnh 23 s (đã đo) |
| GPU 4 GB + 16 GB RAM | `qwen2.5:3b-instruct` | Toàn GPU: TTFT nóng p50 **3,5 s**, 62 token/s, lạnh 11 s; chất lượng không đạt ngưỡng đánh giá |
| Chỉ CPU, RAM 8–16 GB | `qwen2.5:3b-instruct` (~1,9 GB) | Dùng `--small` / `-Small` |

`nomic-embed-text` (~270 MB) chạy tốt cả trên CPU.

## Chạy Ollama (chọn một cách, cả hai đều nghe ở `localhost:11434`)
1. **Cài trực tiếp** (khuyến nghị trên Windows/macOS, dùng GPU dễ): tải tại https://ollama.com/download.
2. **Docker** (service `ollama` nằm sau profile `ollama`), chạy từ gốc repo:
   ```bash
   docker compose -f infra/docker-compose.yml --profile ollama up -d
   # có GPU NVIDIA:
   docker compose -f infra/docker-compose.yml -f infra/docker-compose.gpu.yml --profile ollama up -d
   ```

## Tải model
Script tự dùng `ollama` CLI nếu có trong PATH, nếu không thì dùng container Docker (phải `up -d` profile `ollama` trước).
```bash
ai/scripts/pull-models.sh                 # 7B + embedding
ai/scripts/pull-models.sh --small         # 3B + embedding (máy yếu)
ai/scripts/pull-models.sh --embed-only    # chỉ embedding
ai/scripts/pull-models.sh --docker        # ép dùng container
CHAT_MODEL=llama3.2:3b ai/scripts/pull-models.sh   # ghi đè tên model
```
PowerShell: `./ai/scripts/pull-models.ps1 [-Small] [-EmbedOnly] [-Docker]` (biến `$env:CHAT_MODEL`, `$env:EMBED_MODEL`).

## Model giọng nói (Whisper)
Chuyển giọng nói thành chữ chạy cục bộ bằng Whisper.net (A16). Model nằm ở `ai/models/` (**gitignore**), tải có kiểm SHA-256:
```bash
ai/scripts/pull-whisper.sh            # ggml-base.bin ~142 MiB (mặc định, nhanh)
ai/scripts/pull-whisper.sh --small    # ggml-small.bin ~465 MiB (chính xác hơn, chậm hơn)
ai/scripts/pull-whisper.sh --large-v3-turbo --vad  # Đợt 15: model lớn ~547 MiB + Silero VAD ~0,8 MiB
```
PowerShell: `./ai/scripts/pull-whisper.ps1 [-Small | -Medium | -LargeV3Turbo] [-Vad]`.

Đợt 15 (lời giảng nhận sai nhiều từ): luôn ép `AI__Speech__Language=vi`; đưa **câu mồi** thuật ngữ theo môn và chủ đề buổi học
(`WhisperPrompts`, tắt bằng `AI__Speech__PromptEnabled=false`); nếu có `ggml-silero-v6.2.0.bin` thì **lọc VAD** chỉ giữ đoạn có
tiếng người (`AI__Speech__VadModelPath`, `VadEnabled`, `VadThreshold`); sau khi chép vẫn chạy `MathTerms.Normalize`.
`infra/scripts/demo-local.sh` dùng large-v3-turbo khi đã tải và không chạy `--fast-speech` (Đợt 16: `--fast` không đổi model giọng nói; kiểm nhanh bằng `demo-local.sh --fast --print-speech`). Số đo WER và tốc độ:
`docs/BAO-CAO-DOT-15.md`. Đường dẫn model: `AI__Speech__ModelPath` (mặc định `ai/models/ggml-base.bin`). Thiếu model, hoặc thư viện native không nạp được, thì `GET /api/ai/status` báo `speech=false` và `POST /api/ai/transcriptions` trả 503 `ai.speech_unavailable`; phần còn lại của trợ giảng vẫn chạy.

Yêu cầu chạy native: bản CPU của `Whisper.net.Runtime` cần OpenMP. Trên Linux/Docker phải có `libgomp1` (`apt-get install -y libgomp1`; image `mcr.microsoft.com/dotnet/sdk` và `aspnet` không có sẵn) — Dockerfile triển khai ở giai đoạn 8 phải cài. Trên Windows, chính sách Application Control/Smart App Control có thể chặn `whisper.dll`: khi đó tính năng giọng nói tự tắt (hoặc chạy backend trong container Linux). Gói `Whisper.net.Runtime` phải được tham chiếu TRỰC TIẾP bởi project chạy cuối (Api, AiEvalTests) vì thư viện native chỉ được chép ra thư mục chạy bởi `build/*.targets`.

## Kiểm tra
```bash
curl http://localhost:11434/api/tags      # danh sách model đã có
```

## Nguyên tắc
- Mọi xử lý AI chạy trên máy, **không gửi dữ liệu ra Internet**. Không có provider đám mây: `AI:Provider` chỉ nhận `Ollama`, `Fake` (test) hoặc `Disabled`, và endpoint chỉ được là máy cục bộ (ADR 0012).
- Khi đổi model: ghi yêu cầu phần cứng và model đã thử vào `docs/adr/`.

## Cấu hình backend (`AI:*`)
Mặc định trong `backend/src/TutorPlatform.Api/appsettings.json`; đổi bằng biến môi trường (`AI__ChatModel=qwen2.5:3b-instruct`). `AI__Provider` = `Ollama` | `Fake` | `Disabled`; endpoint chỉ được là máy cục bộ (xem `docs/adr/0012-tro-giang-ai-cuc-bo.md`). Hợp đồng API/SSE: `docs/ai-contract.md`.

## Prompt
Sửa nội dung một file trong `prompts/` thì **tăng `version`** (nhãn phiên bản được lưu theo từng tin trả lời) và chạy lại bộ đánh giá.

## Test cần Ollama thật
`backend/tests/TutorPlatform.AiEvalTests` (gắn `[Trait("Category","AI")]`) **mặc định bị bỏ qua** để `dotnet test backend/TutorPlatform.slnx` không chạy nhầm; CI lọc `Category!=AI`. Chạy có chủ đích:
```bash
RUN_AI_TESTS=1 dotnet test backend/tests/TutorPlatform.AiEvalTests --filter "Category=AI"
# PowerShell: $env:RUN_AI_TESTS = "1"; dotnet test backend/tests/TutorPlatform.AiEvalTests --filter "Category=AI"
```
Endpoint/model lấy từ `AI__Endpoint`, `AI__ChatModel`… như ứng dụng.

## Đo hiệu năng và kiểm chứng offline
- `scripts/bench-ttft.ps1 -Models qwen2.5:7b-instruct,qwen2.5:3b-instruct`: TTFT lạnh/nóng p50/p95, token/giây, RAM trống; ghi `eval/results/ttft-*.json`. Số đo và giải thích: `docs/adr/0014-model-va-phan-cung.md`.
- `scripts/offline-smoke.{sh,ps1}` + `infra/docker-compose.offline.yml`: chạy toàn bộ luồng trợ giảng trong mạng không có Internet (xem đầu tệp compose để biết biến cần đặt trong shell). Nhật ký mẫu: `docs/screenshots/phase-7/offline-smoke.txt`.
