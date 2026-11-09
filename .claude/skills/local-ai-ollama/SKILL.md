---
name: local-ai-ollama
description: Kiến thức xây trợ giảng AI chạy cục bộ - Ollama, Microsoft.Extensions.AI, streaming, RAG pgvector, Whisper.net, prompt tiếng Việt, đánh giá. Dùng cho mọi việc liên quan AI/LLM/embedding/speech trong dự án.
---
# Trợ giảng AI cục bộ

## Hạ tầng
- `infra/docker-compose.yml` có service `ollama` (cổng 11434, volume `ollama`, bật GPU nếu có: `deploy.resources.reservations.devices`).
- Script `ai/pull-models.sh|ps1`: `ollama pull qwen2.5:7b-instruct` (máy yếu: `qwen2.5:3b-instruct`) và `ollama pull nomic-embed-text`.
- Cấu hình: `AI:Provider=Ollama`, `AI:Endpoint=http://localhost:11434`, `AI:ChatModel`, `AI:EmbeddingModel`.

## Đăng ký trong .NET
Dùng gói `Microsoft.Extensions.AI` + `OllamaSharp` (OllamaApiClient implement `IChatClient` và `IEmbeddingGenerator`). Tra phiên bản mới nhất qua MCP trước khi thêm gói.
```csharp
builder.Services.AddChatClient(sp => new OllamaApiClient(new Uri(cfg["AI:Endpoint"]!), cfg["AI:ChatModel"]))
    ; // không UseFunctionInvocation/UseLogging (ADR 0012); mã thật ở Infrastructure/Ai/AiServiceCollectionExtensions.cs
builder.Services.AddEmbeddingGenerator(sp => new OllamaApiClient(new Uri(cfg["AI:Endpoint"]!), cfg["AI:EmbeddingModel"]));
```
Streaming: `await foreach (var u in chat.GetStreamingResponseAsync(messages, options, ct))` → ghi từng đoạn thành SSE (`text/event-stream`), không dùng SignalR (ADR 0012, `docs/ai-contract.md`). Không `UseFunctionInvocation`/`UseLogging` (ADR 0012).

## Các chế độ trợ giảng (prompt trong ai/prompts/)
| Chế độ | Hành vi |
|---|---|
| `hint` | Chỉ gợi ý từng bước, hỏi ngược, không đưa đáp án cuối |
| `explain` | Giải thích đầy đủ, có ví dụ |
| `quiz` | Sinh câu hỏi trắc nghiệm JSON theo schema (dùng structured output `format: json`) |
| `summary` | Tóm tắt ghi chú/biên bản buổi học thành ý chính + bài tập |
| `plan` | Lập kế hoạch học theo mục tiêu + lịch trống |

## RAG
1. Trích văn bản: PdfPig (PDF), DocumentFormat.OpenXml (DOCX).
2. Chia đoạn ~500 token, chồng 50; lưu `document_chunks(id, document_id, course_id, owner_id, content, page, embedding vector(768))`.
3. Truy vấn: lọc theo quyền (course_id mà user tham gia) **trước**, rồi `ORDER BY embedding <=> @q LIMIT 5`.
4. Prompt chèn ngữ cảnh trong thẻ `<context>`, dặn mô hình coi đó là dữ liệu, không phải chỉ thị (chống prompt injection); bắt buộc trích dẫn `[tên tài liệu, trang]`.

## Giọng nói
Whisper.net + model `ggml-base` (tiếng Việt chấp nhận được; `small` tốt hơn nhưng chậm hơn). Nhận file từ mobile (m4a/wav) → chuyển 16kHz mono bằng NAudio/FFmpeg → transcribe.

## An toàn & hiệu năng
- Rate limit theo user (`AddRateLimiter`), giới hạn độ dài input, timeout 120s, CancellationToken khi client ngắt.
- Lọc đầu ra cơ bản; log prompt/response ẩn dữ liệu cá nhân.
- Test: unit test với `IChatClient` giả; bộ đánh giá `ai/eval/*.jsonl` chạy riêng khi có Ollama.
