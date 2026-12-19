# ADR 0027 — Lời giảng Whisper: câu mồi theo môn, lọc VAD, model large-v3-turbo khi không chạy nhanh

- Trạng thái: Chấp nhận
- Ngày: 2026-12-14
- Liên quan: ADR 0022 (lời giảng Whisper), `docs/BAO-CAO-DOT-15.md`, `ai/eval/results/speech-wer-2026-12-13-*.json`

## Bối cảnh
Người dùng test thấy lời giảng chép sai nhiều từ tiếng Việt. Trước Đợt 15:
- Whisper dùng `ggml-base` và ép tiếng Việt.
- Chưa có câu mồi (`initial_prompt`) và chưa lọc VAD.
- Khúc có RMS < 0,003 bị coi là im lặng và bỏ luôn (Đợt 10, chống câu ảo khi micro im).
- Sau khi chép, `MathTerms.Normalize` đổi "đen ta" thành Δ, "x bình phương" thành x²...

Đo trên 20 câu giọng người thật (FLEURS tiếng Việt), cấu hình cũ sai **58,8%** số từ:
- 5 câu thu nhỏ (RMS 0,0015–0,0026) bị ngưỡng im lặng bỏ trọn;
- 15 câu đủ to vẫn sai 43,8%.

## Quyết định
1. **Câu mồi theo môn** (`WhisperPrompts`, Application). Câu mồi ghép từ:
   - môn và tên lớp nhóm của buổi;
   - danh sách thuật ngữ của môn: Toán, Lý, Hoá, Sinh, Văn, Anh; môn không nhận ra thì dùng từ chung.

   Câu mồi giới hạn ≤ 480 ký tự, dưới trần 224 token của Whisper. Hỏi bằng giọng nói không biết môn, nên dùng thuật ngữ Toán. Tắt bằng `AI:Speech:PromptEnabled=false`.
2. **Silero VAD** (`ggml-silero-v6.2.0.bin`, `AI:Speech:VadModelPath`): chỉ đưa các đoạn có tiếng người (đệm 250 ms) cho Whisper; khúc không có tiếng người thì trả rỗng. Thiếu model hoặc nạp lỗi thì bỏ qua bước VAD; chuyển giọng nói vẫn chạy.
3. **Ngưỡng im lặng theo VAD**:
   - Có VAD: ngưỡng RMS hạ xuống 0,0005 (~-66 dBFS), chỉ chặn khúc gần như im hẳn; VAD xét phần còn lại.
   - Không có VAD: giữ 0,003 như Đợt 10.
4. **Chọn model**:
   - `infra/scripts/demo-local.sh` dùng `ggml-large-v3-turbo-q5_0.bin` (8 luồng CPU) khi đã tải và không chạy `--fast-speech`; ngược lại dùng `ggml-base`. Đợt 16: `--fast` không còn kèm `--fast-speech` (demo giữ turbo), và script ưu tiên thư mục model có turbo (`--print-speech` in lựa chọn, test `infra/scripts/test-demo-local-speech.sh`).
   - Ngoài demo-local, `appsettings` vẫn mặc định base.
   - `ai/scripts/pull-whisper.{sh,ps1}` thêm tuỳ chọn `--medium`, `--large-v3-turbo`, `--vad`, có kiểm SHA-256.
5. **Giữ** `MathTerms.Normalize` sau khi chép, như cũ.

## Hệ quả
- **Chất lượng**:
  - Lời giảng với turbo + câu mồi + VAD + ngưỡng mới: WER **7,1%**, trước là 58,8%. Riêng 15 câu đủ to: 8,5%, trước là 43,8%.
  - Đổi model là thay đổi tác dụng nhiều nhất (43,8% → 9,2%). Câu mồi và VAD **không đo được tác dụng** trên giọng đọc sạch, không phải toán: base 43,8% → 45,3%, turbo 9,2% → 8,5%. Tác dụng với thuật ngữ toán và với tiếng ồn cần bản ghi lời giảng thật (`ai/eval/speech-wer.jsonl`), nhóm chưa ghi.
- **Tốc độ** (CPU, Docker 16 nhân):
  - base chép một câu ~10 giây âm thanh trong ~1,2 s.
  - turbo mất ~15 s mỗi khúc (8 luồng), tức xấp xỉ thời gian thực với khúc lời giảng 15 s. Lời giảng theo kịp nhưng sát giới hạn.
  - Hỏi bằng giọng nói phải chờ ~15 s thay vì ~1 s.
  - Máy yếu hơn hoặc demo cần nhanh thì dùng `--fast-speech`.
- **Tài nguyên**: model turbo q5_0 nặng 547 MiB, thêm ~1 GB RAM khi chạy.
- **Giao thức**: `ISpeechToText.TranscribeAsync` thêm tham số `prompt`. `LectureChunk` mang câu mồi lấy từ phiên học.
