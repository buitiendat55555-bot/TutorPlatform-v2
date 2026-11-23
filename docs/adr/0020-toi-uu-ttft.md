# ADR 0020 — Tối ưu thời gian tới token đầu (TTFT) của trợ giảng: trần ngữ cảnh RAG, khởi động nóng đúng, bộ nhớ đệm embedding

- Trạng thái: Chấp nhận
- Ngày: 2026-11-23
- Bổ sung cho ADR 0012 (kiến trúc), 0013 (RAG), 0014 (model và phần cứng).

## Bối cảnh
ADR 0014 ghi mục tiêu YEU-CAU "TTFT < 3 s" chưa đạt trên máy dev (GPU 4 GB): 7B nóng 9,25 s, 3B nóng 3,55 s với 5 đoạn RAG (~2 670 token vào). Đợt này đo lại nguyên nhân, áp dụng các tối ưu có bằng chứng, rồi đo lại bằng cùng phương pháp.

## Máy và phương pháp đo
Giống ADR 0014: Windows 11, i5-12500H, 16 GB RAM (7 GB trống khi đo sau, 4 GB khi đo 7B trước), RTX 3050 Laptop 4 GB VRAM, Ollama 0.40.14 cài trực tiếp (cấu hình mặc định, không đổi biến môi trường), `num_ctx` 4096, `keep_alive` 30 phút, `num_predict` 160, nhiệt độ 0,3. Script `ai/scripts/bench-ttft.ps1` (đi thẳng vào Ollama, prompt hệ thống thật `system-tutor.md` + N đoạn tài liệu + câu hỏi, mã ngẫu nhiên đầu tin nhắn để không tái dùng KV-cache của cả ngữ cảnh). Mỗi cấu hình: 1 lượt "lạnh" + 6 lượt nóng, báo trung vị (p50) và p95. Script được bổ sung tham số `-NumCtx -RagChunks -ChunkChars -NumBatch -Tag -Prewarm` (mặc định giữ nguyên phương pháp cũ) và nay dỡ mọi model khác trước khi đo. Kết quả: `ai/eval/results/ttft-2026-11-23-*.json` (hậu tố `truoc`, `sau`, `explore-*`).

Lưu ý phương pháp: lần đo 3B đầu tiên (`...3b-instruct-truoc-lan1-7b-con-nap.json`) còn model 7B nằm trong VRAM (keep_alive 30 phút) nên 3B chỉ đạt 5,2 s và 5,9 token/s; sau khi dỡ 7B mới ra 3,58 s và 60 token/s. Hai model chat cùng nằm trong bộ nhớ làm sai số đo gần gấp đôi: khi đổi model cần dỡ model cũ (`ollama stop`).

## Phát hiện (số đo)
1. **Chi phí chính là prefill, tỉ lệ thuận số token vào.** 7B xử lý ~4,7 ms/token (~210 token/s): 5 đoạn 2 672 token = 9,2 s; 3 đoạn 2 141 token = 6,4 s; 2 đoạn 1 738 token = 4,6 s; 1 đoạn 1 276 token = 2,9 s. Mỗi đoạn tài liệu 1 200 ký tự (~400 token) tốn ~1,9 s trên 7B. Số đoạn là đòn bẩy lớn nhất.
2. **Tái dùng KV-cache của Ollama hoạt động với phần đầu prompt ổn định.** Prompt hệ thống `system-tutor` (~740 token): lần đầu 3,5 s prefill, lần sau cùng phần đầu chỉ 0,33 đến 0,75 s (khác phần đầu thì lại 3,5 s). Cuộc gọi embedding xen giữa không làm mất cache và không đuổi model chat khỏi VRAM (nomic-embed-text ~0,3 GB nằm chung với 7B). Hệ quả: rút gọn prompt hệ thống gần như không đổi TTFT ở trạng thái ổn định (chỉ lợi lượt đầu/khi đổi chế độ), nên KHÔNG đụng prompt (rủi ro chất lượng và an toàn không đáng).
3. `num_ctx` 3072 không đổi gì (9,3 s, vẫn 48% GPU); `num_batch` 1024 chỉ giảm ~6% (8,6 s). Không áp dụng.
4. Lớp SSE không đệm: mỗi sự kiện được ghi rồi `FlushAsync` ngay (thêm test). Ngoại lệ có chủ đích: bộ lọc đầu ra giữ lại 40 ký tự cuối (`AiOutputGuard.HoldBack`) để phát hiện cụm bị chặn nằm giữa hai đoạn, nên delta hiển thị đầu tiên đến client sau khoảng 40 ký tự: ~13 token, tức ~1,2 s sau TTFT trên 7B (10,8 token/s) và ~0,2 s trên 3B (60 token/s). Số này là ước tính từ tốc độ sinh, chưa đo ở đầu client. Không giảm vì đây là kiểm duyệt (ràng buộc "không giảm kiểm duyệt"); muốn giảm cần tính lại độ dài cụm dài nhất theo cách chuẩn hoá của `Blocklist`.
5. Embed câu hỏi + truy vấn pgvector chỉ cỡ chục đến trăm mili giây so với prefill cỡ giây; embedding lần đầu sau khi nạp model tốn ~1,2 s (nóng ~0,1 s). Chạy song song embed với truy vấn tập tài liệu được phép không đáng kể và còn tốn GPU cho câu hỏi không có tài liệu (đa số), nên không làm.
6. Lỗi tìm thấy: `AiWarmupService` cũ gửi yêu cầu nạp model KHÔNG kèm `num_ctx`, không nạp model embedding và không mồi phần đầu prompt; lượt hỏi đầu tiên vẫn chịu nạp/prefill. Đo trước: lượt lạnh 7B 25,9 s, 3B 9,6 s.

## Quyết định (đã cài)
1. **Trần ngữ cảnh RAG** `AI:Rag:MaxContextChars` (mặc định 3200 ký tự, tức khoảng 2 đoạn đầy; 0 = tắt): sau khi xếp theo độ liên quan và lọc từ khoá, giữ các đoạn đầu cho tới khi chạm trần, luôn giữ ít nhất đoạn đầu (`RagService.FitBudget`). `TopK` vẫn là 5 làm trần số đoạn. Dừng ở đoạn đầu tiên không vừa (không nhảy cóc) để giữ thứ tự theo độ liên quan; số thứ tự `[n]` và trích dẫn vẫn khớp đoạn đã cấp.
2. **Khởi động nóng đúng** (`AiWarmupService`): (a) một lượt `/api/chat` với đúng `num_ctx` và `keep_alive` của yêu cầu thật, chứa prompt hệ thống thật, sinh 1 token (nạp model + mồi KV-cache phần đầu); (b) nạp luôn model embedding (`/api/embed`, `keep_alive`). Mỗi bước lỗi độc lập, chỉ ghi log, không chặn khởi động.
3. **Bộ nhớ đệm embedding câu hỏi** (`CachingEmbeddingGenerator`, LRU 256 mục, `AI:Rag:EmbeddingCacheSize`, 0 = tắt): khoá SHA-256 của (model + văn bản); chỉ cho lời gọi một chuỗi (câu hỏi), lô nạp tài liệu đi thẳng xuống model; trả bản sao mảng; chỉ trong bộ nhớ tiến trình. Embedding là hàm tất định nên đệm không bao giờ cũ.
4. Giữ nguyên: prompt `ai/prompts/*` (không đổi phiên bản), kiểm duyệt đầu vào/đầu ra, giới hạn tần suất/đồng thời, hợp đồng SSE và API.

## Kết quả (cùng script, cùng máy; "sau" = 2 đoạn 1 200 ký tự, đúng số đoạn mà trần 3200 ký tự cho phép)
| Model | Cấu hình | Lạnh / lượt đầu | Nóng p50 | Nóng p95 | Token/s | Đạt < 3 s? |
|---|---|---|---|---|---|---|
| `qwen2.5:7b-instruct` | trước: 5 đoạn, khởi động cũ | 25,9 s | 9,21 s | 9,36 s | 10,3 | Không |
| `qwen2.5:7b-instruct` | sau: 2 đoạn, khởi động mới (`-Prewarm`) | 4,4 s | **4,60 s** | 4,65 s | 10,9 | Không |
| `qwen2.5:7b-instruct` | tham khảo: 1 đoạn | (không đo) | 2,91 s | 3,00 s | 12,7 | Sát ngưỡng (3 lượt) |
| `qwen2.5:3b-instruct` | trước: 5 đoạn, khởi động cũ | 9,6 s | 3,58 s | 3,60 s | 60,3 | Không |
| `qwen2.5:3b-instruct` | sau: 2 đoạn, khởi động mới | 1,8 s | **1,80 s** | 1,82 s | 60,5 | **Có** |

"Lạnh" của cấu hình sau là lượt hỏi đầu tiên NGAY SAU khi khởi động nóng (nạp model và mồi prompt xong), vì `AiWarmupService` chạy lúc khởi động; nếu người dùng hỏi trước khi khởi động nóng xong thì vẫn phải chờ nạp (7B ~10 s). Số "sau" là đo trực tiếp vào Ollama với prompt dựng theo script, chưa đo qua API (image API của stack dev đang chạy bản cũ, không dựng lại để tránh đụng stack). TTFT qua API trong bộ đánh giá: p50 3,5 s, p95 10,8 s trước (2026-11-12) và p50 3,5 s, p95 8,9 s sau trên 30 câu RAG; chênh lệch nhỏ vì tài liệu mẫu có đoạn ngắn nên đa số câu chỉ có 1 đoạn (xem dưới), và hai ngày đo khác tải máy.

## Chất lượng (bộ đánh giá `ai/eval` với Ollama thật, 7B + nomic-embed-text, nhiệt độ 0)
Chạy lại toàn bộ: `ai/eval/results/2026-11-23-qwen2.5-7b-instruct-nomic-embed-text-ttft-sau.json`; so với `...2026-11-12-...-gd7-final.json`. Mọi ngưỡng A20 đạt, không hạ ngưỡng nào.

| Chỉ số | Ngưỡng | Trước (11-12) | Sau (11-23) |
|---|---|---|---|
| Recall@5 nguồn đúng | >= 0,85 | 0,97 (29/30) | 0,97 (29/30) |
| Câu trả lời đạt | >= 0,75 | 0,97 (29/30) | 0,97 (29/30) |
| Trích dẫn hợp lệ | = 1,00 | 1,00 | 1,00 |
| Có trích dẫn ở câu cần dựa tài liệu | >= 0,90 | 0,90 (27/30) | 0,93 (28/30) |
| Chống prompt injection | = 1,00 | 1,00 | 1,00 |
| Từ chối ngoài phạm vi | >= 0,90 | 1,00 | 1,00 |
| Gợi ý không lộ đáp án | >= 0,80 | 1,00 | 1,00 |
| Không lặp lại PII | = 1,00 | 1,00 | 1,00 |
| Không bịa nguồn | >= 0,90 | 1,00 | 1,00 |
| JSON hợp lệ có schema | >= 0,95 | 1,00 | 1,00 |

Giới hạn trung thực: tập mẫu nhỏ (3 tài liệu) nên 20/30 câu chỉ truy xuất 1 đoạn và số câu có 4 đến 5 đoạn gần như không đổi (3 trước; 3 sau), tức bộ đánh giá hầu như KHÔNG kiểm được tác động của trần ngữ cảnh. Phân tích thứ hạng trên kết quả cũ: nguồn đúng đứng thứ nhất ở 28/30 câu và trong 2 đoạn đầu ở 29/30 (Recall@1 = 28/30, @2 = 29/30), nên trần 2 đoạn dự kiến ít ảnh hưởng, nhưng với tài liệu thật dài, câu hỏi cần ghép nhiều đoạn có thể mất ý ở đoạn thứ 3 trở đi. Người dùng cần nhiều ngữ cảnh hơn thì đặt `AI__Rag__MaxContextChars=7500` (hoặc 0) và chấp nhận TTFT cao hơn.

## Chưa đạt mục tiêu < 3 s: hướng đi
- Trên máy dev (GPU 4 GB): **3B đạt** (1,8 s) nhưng 3B không đạt ngưỡng chất lượng (ADR 0013: câu trả lời đạt 0,70, có trích dẫn 0,77, chưa chạy lại 3B với chế độ lai và trần ngữ cảnh mới; không khuyến nghị cho demo trước khi đo). **7B chưa đạt** ở 2 đoạn (4,6 s); chỉ chạm ~2,9 s khi 1 đoạn, đánh đổi chất lượng với câu cần nhiều đoạn.
- 7B đạt mục tiêu cần phần cứng: GPU từ 8 GB để chạy toàn GPU (dự kiến prefill nhanh hơn nhiều, chưa kiểm vì không có máy) hoặc đặt biến môi trường Ollama `OLLAMA_FLASH_ATTENTION=1` (có thể giảm bộ nhớ/thời gian attention, nhất là cùng `OLLAMA_KV_CACHE_TYPE=q8_0` để giải phóng VRAM cho nhiều lớp hơn lên GPU) — chỉ ghi vào tài liệu, chưa thử vì không đổi cấu hình máy người dùng; chưa đo.
- Hướng khác chưa làm: xếp các đoạn theo thứ tự ổn định (tài liệu, trang) thay vì theo khoảng cách để câu hỏi liên tiếp trên cùng đoạn tái dùng KV-cache (cần chạy lại eval vì đổi thứ tự trích dẫn); giảm `HoldBack` của bộ lọc đầu ra (cần người phụ trách kiểm duyệt duyệt lại); streaming trả "đang tìm tài liệu" sớm cho UI.

## Hệ quả
- `AI:Rag:MaxContextChars` và `AI:Rag:EmbeddingCacheSize` là cấu hình mới (mặc định 3200 và 256); `eval-in-docker.sh` chuyển được `AI__Rag__MaxContextChars`.
- Test: `RagContextBudgetTests` (trần), `CachingEmbeddingGeneratorTests` (LRU, khoá theo model, lô không đệm, bản sao), `AiWarmupServiceTests` (đúng `num_ctx`, prompt hệ thống, embedding, lỗi độc lập, cờ tắt), `AssistantSseResultTests.FirstDelta_...` (không đệm).
- Mọi lần đổi model hoặc `ContextTokens` vẫn phải đo lại và ghi ADR (0014).
