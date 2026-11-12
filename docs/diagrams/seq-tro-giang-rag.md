# Sequence: hỏi trợ giảng AI có RAG

Mã nguồn: `Application/Ai/Chat/SendAssistantMessage.cs`, `Application/Ai/Rag/RagService.cs`, `Application/Ai/Chat/AssistantGenerator.cs`, `Application/Ai/Documents/ProcessDocuments.cs`, `Infrastructure/Ai/Documents/DocumentIngestionWorker.cs`. Quyết định: [ADR 0012](../adr/0012-tro-giang-ai-cuc-bo.md), [ADR 0013](../adr/0013-rag-pgvector.md), [ADR 0014](../adr/0014-model-va-phan-cung.md). Tham số `TopK`, `MaxDistance`, `Hybrid` lấy từ `AI:Rag`.

## 1. Nạp tài liệu (một lần)

```mermaid
sequenceDiagram
    autonumber
    actor U as Học viên hoặc gia sư
    participant API as POST /api/ai/documents
    participant DB as PostgreSQL
    participant W as DocumentIngestionWorker
    participant E as IEmbeddingGenerator (nomic-embed-text)

    U->>API: tải PDF, DOCX hoặc ghi chú
    API->>DB: kiểm quyền (booking đã thanh toán), hạn mức, SHA-256
    Note over API,DB: trùng (owner, booking, sha256) thì trả bản cũ, có unique index
    API->>DB: INSERT learning_documents trạng thái Pending
    API-->>U: 201
    W->>DB: nhận tài liệu Pending (thử lại theo next_attempt_at)
    W->>W: trích văn bản, TextChunker chia đoạn khoảng 1500 ký tự
    W->>E: embedding theo lô, tiền tố search_document
    E-->>W: vector 768 chiều
    W->>DB: INSERT document_chunks (embedding, HNSW cosine), trạng thái Ready
```

## 2. Hỏi và nhận câu trả lời streaming

```mermaid
sequenceDiagram
    autonumber
    actor U as Người dùng
    participant EP as POST /api/ai/conversations/{id}/messages
    participant H as SendAssistantMessageCommandHandler
    participant R as RagService
    participant DB as PostgreSQL (pgvector)
    participant LLM as IChatClient (Ollama)
    participant G as AssistantGenerator

    U->>EP: nội dung, mode (Hint, Explain, Answer), documentIds tuỳ chọn
    EP->>H: Send SendAssistantMessageCommand
    H->>DB: hội thoại phải của chính mình, chưa đầy
    H->>H: AiInputGuard: chặn nội dung xấu, che PII
    alt có ý định tự hại
        H-->>U: câu trả lời an toàn cố định, không gọi model
    else jailbreak
        H-->>U: câu mẫu từ chối, không gọi model
    else bình thường
        H->>H: kiểm Ollama sẵn sàng, rồi hạn mức ngày (hoàn hạn mức nếu lỗi do máy)
        H->>H: xin chỗ ở IAiConcurrencyGate (hàng đợi sinh)
        H->>R: RetrieveAsync(userId, hội thoại, câu hỏi đã che PII)
        R->>DB: tập tài liệu đọc được và Ready, lọc quyền TRƯỚC khi tìm
        R->>LLM: embedding câu hỏi (tiền tố search_query)
        R->>DB: top-k theo khoảng cách cosine trong tập đã lọc
        R->>R: xác nhận từ khoá LexicalGate (khi bật Hybrid)
        R-->>H: các đoạn trích kèm tiêu đề, trang
        H->>DB: lưu tin nhắn người dùng
        H->>H: PromptBuilder dựng prompt theo mode, đánh số nguồn [n]
        H-->>EP: AssistantReply (luồng sinh)
        EP-->>U: SSE: meta, citations
        EP->>G: StreamAsync
        G->>LLM: GetStreamingResponseAsync
        loop từng token
            LLM-->>G: delta
            G->>G: AiOutputGuard kiểm duyệt ra
            G-->>U: SSE: delta
        end
        G->>G: kiểm trích dẫn [n] đều có thật, đo TTFT
        G->>DB: lưu tin trợ giảng (status, citations, ttft_ms, token), cập nhật hạn mức
        G-->>U: SSE: done (trích dẫn dùng, usage)
    end
    Note over U,G: người dùng đóng kết nối thì tin lưu Cancelled và nhả chỗ sinh ngay
```

TTFT thật trên máy dev (RTX 3050 4 GB, 5 đoạn RAG): 7B nóng p50 9,25 s, 3B nóng p50 3,55 s, **chưa đạt mục tiêu dưới 3 s** (ADR 0014).
