# ai/ — Trợ giảng AI chạy cục bộ

Thư mục chứa mọi thứ phục vụ trợ giảng AI ngoài mã nguồn backend:

| Đường dẫn | Nội dung |
|---|---|
| `scripts/` | Script tải model Ollama (`pull-models.sh`, `pull-models.ps1`) |
| `prompts/` | Prompt hệ thống tiếng Việt, có phiên bản (giai đoạn 7) |
| `rag-samples/` | Tài liệu mẫu cho RAG và seed demo (giai đoạn 7) |
| `Modelfile`, `eval/` | Tuỳ biến model và bộ câu hỏi đánh giá `*.jsonl` (giai đoạn 7) |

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
- Mọi xử lý AI chạy trên máy, **không gửi dữ liệu ra Internet**. Chỉ dùng AI cloud khi cấu hình rõ `AI:Provider` khác `Ollama`.
- Khi đổi model: ghi yêu cầu phần cứng và model đã thử vào `docs/adr/`.
