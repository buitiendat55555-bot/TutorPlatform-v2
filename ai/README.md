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
| GPU NVIDIA từ 8 GB VRAM | `qwen2.5:7b-instruct` (~4,7 GB) | Mặc định |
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
