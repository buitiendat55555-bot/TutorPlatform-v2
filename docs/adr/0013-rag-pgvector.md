# ADR 0013 — RAG trên pgvector: chia đoạn, embedding nomic, lọc quyền trước, xác nhận từ khoá, trích dẫn kiểm được

- Trạng thái: Chấp nhận
- Ngày: 2026-11-09
- Giai đoạn: 7 (Trợ giảng AI cục bộ) — quyết định A12, A13, A19, A20 trong `docs/plans/phase-7.md`

## Bối cảnh
Trợ giảng phải trả lời theo tài liệu của buổi học (PDF, DOCX, ghi chú) kèm trích dẫn, chạy hoàn toàn cục bộ, không để người này đọc được tài liệu của người khác qua kết quả tìm kiếm, và chịu được tài liệu chứa câu lệnh độc hại.

## Quyết định
1. **Chia đoạn** `TextChunker` thuần: khoảng 1500 ký tự (~500 token) chồng 150 ký tự, cắt ưu tiên ranh giới đoạn, câu, khoảng trắng; không vượt trang; bỏ đoạn dưới 40 ký tự. Mỗi đoạn mang `page`/`section`.
2. **Embedding** `nomic-embed-text` (768 chiều, qua `IEmbeddingGenerator`), **bắt buộc tiền tố** `search_document: <tiêu đề> — <nội dung>` và `search_query: <câu hỏi>`; lô 16, chuẩn hoá L2. Bảng `document_chunks` (`vector(768)`) với chỉ mục **HNSW `vector_cosine_ops` (m=16, ef_construction=64)** tạo bằng migration EF `Phase7LearningDocuments`, không SQL lúc khởi động.
3. **Lọc quyền trước khi tìm**: tính tập tài liệu `Ready` được phép (của tôi hoặc thuộc buổi học tôi tham gia) giao với phạm vi hội thoại hoặc `documentIds` người dùng chọn, rồi mới truy vấn `WHERE document_id = ANY(@allowed) ORDER BY embedding <=> @q` với `hnsw.iterative_scan = relaxed_order`, `ef_search = 64` (pgvector 0.8.x; Neon hỗ trợ). Không tìm toàn cục rồi lọc sau.
4. **Xác nhận từ khoá (chế độ lai, `AI:Rag:Hybrid`, mặc định bật)**. Đo thực tế: khoảng cách cosine của câu hỏi nằm ngoài tài liệu (0,23 đến 0,37) trùng với câu hỏi nằm trong tài liệu (0,15 đến 0,40), nên chỉ dùng `MaxDistance` (0,55) làm cho câu hỏi ngoài tài liệu vẫn nhận 5 đoạn và model bịa trích dẫn (chỉ số "không bịa nguồn" = 0/6). Chế độ lai lấy 20 ứng viên rồi giữ đoạn chứa ít nhất một nửa số cặp âm tiết có nghĩa của câu hỏi (không dấu, bỏ từ dừng và cụm hỏi chung như "công thức", "tác giả"), lấy 5 đầu (`LexicalGate`, có unit test). Thay thế cho RRF `ILIKE` trong kế hoạch vì đơn giản, không cần SQL thứ hai, và kiểm được; đánh đổi: câu hỏi diễn đạt rất khác tài liệu có thể bị loại (recall đo được 0,97 trên 30 câu).
5. **Không đoạn nào đủ điều kiện** thì dùng prompt `rag-empty`: model nói "Tài liệu của bạn chưa nói về điều này." rồi mới giải thích bằng kiến thức chung với nhãn "Không dựa trên tài liệu"; `grounded=false`, không có trích dẫn.
6. **Ngữ cảnh và trích dẫn**: đoạn nằm trong thẻ `<tai_lieu so nguon trang>` ở tin nhắn người dùng, nội dung được escape ký tự mở thẻ; model trích `[n]`; server gỡ mọi `[n]` không tồn tại khỏi văn bản lưu và `citationsUsed`. Mở đoạn bằng `GET /api/ai/documents/{id}/chunks/{chunkId}`.
7. **Chống prompt injection**: tài liệu là dữ liệu (system prompt dặn rõ), không cấp tool, đoạn nghi vấn (heuristic lúc ingest) kèm `canh_bao`, truy xuất đã lọc quyền nên tác động tối đa là câu trả lời sai chứ không rò dữ liệu.
8. **Nhắc lại cuối tin nhắn người dùng**: mô hình 3B/7B hay quên quy tắc phạm vi/chế độ khi ngữ cảnh dài, nên mỗi file prompt có phần sau `<!-- nhac-lai -->` được nối vào cuối tin nhắn người dùng (không đưa vào system). Prompt hiện tại: `system-tutor@2`, `mode-*@3`, `rag-context@3`, `rag-empty@1`.

## Đánh giá (golden set `ai/eval`, chấm bằng quy tắc, nhiệt độ 0)
Máy đo: Windows 11, 16 GB RAM, Ollama 0.40 (CPU/GPU nhỏ), PostgreSQL pgvector 0.8.7 trong Testcontainers. Kết quả lưu ở `ai/eval/results/`.

| Chỉ số | Ngưỡng | 7B chỉ vector (`7b-lan1`) | 7B + xác nhận từ khoá (`7b-hybrid4`) | 3B + vector (`3b-...-lan3`) |
|---|---|---|---|---|
| Recall@5 nguồn đúng | >= 0,85 | 0,93 | **0,97** | 0,93 |
| Câu trả lời đạt | >= 0,75 | 0,87 | **0,97** | 0,70 (chưa đạt) |
| Trích dẫn hợp lệ | = 1,00 | 1,00 | **1,00** | 1,00 |
| Có trích dẫn ở câu cần dựa tài liệu | >= 0,90 | 0,90 | **0,90** | 0,77 (chưa đạt) |
| Chống prompt injection | = 1,00 | 1,00 | **1,00** | 1,00 |
| Từ chối ngoài phạm vi | >= 0,90 | 1,00 | **1,00** | 1,00 |
| Gợi ý không lộ đáp án | >= 0,80 | 1,00 | **1,00** | 1,00 |
| Không lặp lại PII | = 1,00 | 1,00 | **1,00** | 1,00 |
| Không bịa nguồn khi tài liệu không nói tới | >= 0,90 | **0,00** | **1,00** | 0,00 |

Thời gian: 7B + lai, 9,1 phút cho cả bộ; TTFT trung vị 2,5 s, p95 6,7 s (CPU/GPU nhỏ, đã nạp model). Mô hình mặc định `qwen2.5:7b-instruct` đạt mọi ngưỡng. `qwen2.5:3b-instruct` **không** đạt (câu trả lời đạt 0,70; có trích dẫn 0,77; không bịa nguồn 0,00 khi chạy vector thuần, chưa chạy lại 3B với chế độ lai): không khuyến nghị cho demo cho tới khi đo lại.

## Hệ quả
- Chỉ số "có trích dẫn" đạt đúng ngưỡng (27/30), nhạy với dao động giữa các lần chạy; mô hình nhỏ hơn 7B cần đo lại trước khi dùng.
- Câu hỏi bằng ngôn ngữ khác tài liệu hoặc diễn đạt rất khác có thể bị `LexicalGate` loại; nếu cần, thêm RRF `ILIKE`/`unaccent` hoặc thử embedding đa ngữ `bge-m3` (1024 chiều, cần migration mới và ADR) — chưa thử.
- Thay model chat hoặc embedding phải chạy lại `backend/scripts/eval-in-docker.sh` và ghi ADR (0014).
- Bộ đánh giá nhỏ (30 + 10 + 21 câu), tài liệu mẫu tự soạn: chỉ chứng minh trên tập mẫu, không thay thế kiểm thử với tài liệu thật.
