# Báo cáo Đợt 15: lời giảng Whisper chính xác hơn, ô video lớp nhóm khi chưa bật camera

Ngày 2026-12-14, nhánh `feat/lop-hoc-tuong-tac`. Làm sau khi xuất xong cuốn báo cáo Word (`C:\DoAn\BaoCao-GiaSuViet.docx`, công cụ ở `docs/bao-cao-do-an/xuat-word/`).

## Tóm tắt

| # | Việc | Kết quả |
|---|---|---|
| 1 | Lời giảng Whisper nhận sai nhiều từ | ☑ Ép `vi`, câu mồi thuật ngữ theo môn/chủ đề, lọc Silero VAD, chọn large-v3-turbo khi không `--fast`, giữ chuẩn hoá thuật ngữ toán. **WER 58,8% → 7,1%** trên 20 câu giọng người thật (FLEURS). Tìm và sửa thêm 1 lỗi thật: ngưỡng im lặng Đợt 10 bỏ nhầm giọng nói nhỏ (mục 1) |
| 2 | Lớp nhóm: ô video người chưa bật camera hiện màu đen | ☑ Thêm tín hiệu `media` báo bật/tắt camera; ô hiện chân dung + "Chưa bật camera". Có test backend và mobile (mục 2) |

- Không có migration mới. API REST không đổi. Hub có thêm loại tín hiệu `media`, client cũ bỏ qua được.
- ADR mới: `docs/adr/0027-whisper-loi-giang-model-lon-vad.md`.

## 1. Lời giảng Whisper

### Đã làm
| Yêu cầu | Cách làm | Tệp |
|---|---|---|
| Ép `language=vi` | Đã có từ trước (`AI:Speech:Language`, mặc định `vi`); thêm test giữ mặc định | `AiOptions.cs`, `WhisperTuningTests.cs` |
| `initial_prompt` thuật ngữ theo môn/chủ đề | `WhisperPrompts.ForLecture(môn, tên lớp nhóm)`. Câu mồi gồm "Bài giảng môn Toán: … Thuật ngữ: phương trình bậc hai, hệ số a, b, c, delta, đen ta, nghiệm kép, … đạo hàm, …". Có bộ từ cho Lý, Hoá, Sinh, Văn, Anh; tối đa 480 ký tự. `UploadLectureChunk` lấy môn/tên lớp từ phiên học gắn vào khúc; câu hỏi giọng nói dùng `ForQuestion()` | `WhisperPrompts.cs`, `Lecture.cs`, `TranscribeAudio.cs`, `WhisperSpeechToText.cs` |
| Bật VAD lọc tiếng ồn | Silero VAD (`WhisperVadFactory` của Whisper.net 1.9.1). Chỉ ghép các đoạn có tiếng người, đệm 250 ms; khúc không có tiếng người trả rỗng. Thiếu model hoặc nạp lỗi thì bỏ bước VAD | `WhisperSpeechToText.cs`, `SpeechSpans.cs` |
| Chọn model lớn khi không `--fast` | `pull-whisper.{sh,ps1}`: `--medium`, `--large-v3-turbo`, `--vad`, có SHA-256. `demo-local.sh` dùng large-v3-turbo (8 luồng) khi đã tải; `--fast-speech` ép dùng base (Đợt 16: không còn nằm trong `--fast`). Cấu hình mới: `AI:Speech:Threads`, `VadModelPath`, `VadEnabled`, `VadThreshold`, `VadPaddingMs`, `PromptEnabled` | `ai/scripts/pull-whisper.*`, `infra/scripts/demo-local.sh`, `infra/docker-compose*.yml` |
| Chuẩn hoá thuật ngữ toán sau nhận dạng | Giữ `MathTerms.Normalize` như cũ. Bộ đo tính thêm WER sau chuẩn hoá ở cả hai phía | `Lecture.cs`, `WordErrorRate.cs` |

### Lỗi tìm ra khi đo: giọng nói nhỏ bị coi là im lặng
Đợt 10 bỏ mọi khúc có RMS < 0,003 (~-50 dBFS) để chống "lời giảng ảo" khi micro im. FLEURS có 5/20 câu giọng thật thu nhỏ (RMS 0,0015–0,0026, đỉnh 0,014–0,025). Cả 5 câu bị bỏ trọn ở **mọi** cấu hình cũ: chép ra rỗng, xử lý 0 giây. Gia sư nói nhỏ hoặc để điện thoại xa sẽ mất lời giảng.

Cách sửa:
- Khi có VAD, ngưỡng RMS chỉ còn 0,0005 (~-66 dBFS); việc phân biệt tiếng người với tiếng ồn giao cho VAD.
- Không có VAD thì giữ 0,003 như Đợt 10.
- Test `IsNearSilent_QuietSpeech_DroppedByDefault_KeptWithVadThreshold`.

### Cách đo
- **Dữ liệu**:
  - Repo không có bản ghi giọng tiếng Việt. Máy dev không có giọng đọc tiếng Việt.
  - Dùng **20 câu đầu tập dev của FLEURS tiếng Việt** (Google, CC BY 4.0, giọng người thật đọc câu Wikipedia; tổng 221 s, mỗi câu 4,9–31,4 s), tải bằng `ai/scripts/tai-fleurs-vi.sh`. Âm thanh nằm ở `ai/models/wer-audio/` (gitignore), không commit.
  - Ban đầu định sinh giọng đọc tổng hợp (Piper TTS) cho đúng lời giảng toán, nhưng công cụ kiểm tra tự động của phiên làm việc chặn bước này. Vì vậy phép đo **không có câu toán**.
- **Đường chạy**: đúng như production. PCM16 đi qua `WhisperSpeechToText` trong container Linux (.NET SDK 10, Docker 16 nhân, 8 GB), câu mồi `WhisperPrompts.ForLecture("Toán")`. Bộ đo: `SpeechWerEvalTests` (`backend/tests/TutorPlatform.AiEvalTests`).
- **WER**: khoảng cách sửa theo từ chia cho số từ câu chuẩn. Giữ dấu (sai dấu là sai từ), chữ thường, bỏ dấu câu. Cách tính có test (`WordErrorRateTests`).
- **Kết quả thô**:
  - `ai/eval/results/speech-wer-2026-12-13-dot15.json`: 5 cấu hình, 4 luồng mặc định, ngưỡng im lặng cũ;
  - `…-dot15-sau-8luong.json`: hai cấu hình "sau" với ngưỡng mới và 8 luồng.

### Kết quả trước/sau

| Cấu hình | WER 20 câu | WER 15 câu đủ to | WER 5 câu nói nhỏ | Giây/khúc (trung vị, câu đủ to) | Hệ số thời gian thực |
|---|---|---|---|---|---|
| **Trước**: base, chỉ ép `vi` | **58,8%** | 43,8% | 100% (bị bỏ) | 1,2 | 0,11 |
| base + câu mồi | 58,9% | 44,0% | 100% | 1,3 | 0,13 |
| base + câu mồi + VAD (ngưỡng cũ) | 59,8% | 45,3% | 100% | 1,3 | 0,13 |
| **Sau, `--fast`**: base + câu mồi + VAD + ngưỡng mới | **43,0%** | 45,3% | 36,9% | 1,2 | 0,12 |
| large-v3-turbo, chỉ ép `vi` (4 luồng) | 33,4% | 9,2% | 100% | 18,1 | 1,78 |
| large-v3-turbo + câu mồi + VAD (ngưỡng cũ, 4 luồng) | 32,9% | 8,5% | 100% | 18,8 | 1,72 |
| **Sau, mặc định**: large-v3-turbo + câu mồi + VAD + ngưỡng mới (8 luồng) | **7,1%** | 8,5% | 3,4% | 15,3 | 1,40 |

Hệ số thời gian thực là thời gian xử lý chia độ dài âm thanh. Whisper luôn xử lý theo cửa sổ 30 s, nên câu ngắn có hệ số cao; với khúc lời giảng 15 s, turbo mất ~15–16 s mỗi khúc.

Ví dụ một câu (fleurs-01): "người bệnh cũng đã từng tới nigeria nơi một số ca mắc bệnh ebola xảy ra"
- trước (base): "Người bệnh cũng đã từng tới Nhi Ge Gea. Nơi một số ca mắt bệnh em volatia gea." — WER 44%;
- sau (turbo): "Người bệnh cũng đã từng tới Nigeria, nơi một số ca mắc bệnh Ebola xây ra." — WER 6%.

### Đánh giá trung thực
- **Model lớn quyết định chất lượng.** Riêng việc đổi model, trên câu đủ to: 43,8% → 9,2%. Sửa ngưỡng im lặng cứu thêm 5 câu nói nhỏ.
- **Câu mồi và VAD chưa chứng minh được tác dụng** trên bộ này:
  - base: 44,0% → 45,3%, hơi xấu đi; turbo: 9,2% → 8,5%;
  - đây là giọng đọc rõ, không ồn, không có thuật ngữ toán — đúng loại dữ liệu mà hai bước này không nhắm tới;
  - với base, câu mồi Toán làm một câu không phải toán tệ hơn (fleurs-01: 44% → 63%). Vẫn để bật vì lời giảng thật là toán, nhưng **chưa có số chứng minh**;
  - cần nhóm ghi 13 câu theo `ai/eval/speech-wer.jsonl` (8 câu yên tĩnh, 4 câu có ồn, 1 đoạn chỉ có ồn) vào `ai/models/wer-audio/toan/` rồi chạy lại `SpeechWerEvalTests` mới đo được.
- **Đánh đổi tốc độ** (CPU, chưa dùng GPU cho Whisper):

  | | base (`--fast`) | large-v3-turbo q5_0 (mặc định khi đã tải) |
  |---|---|---|
  | Dung lượng model | 141 MiB | 547 MiB |
  | Một khúc lời giảng 15 s | ~1–2 s | ~15–16 s (8 luồng), ~18–19 s (4 luồng) |
  | Hỏi bằng giọng nói (câu ~5 s) | ~1 s | ~15 s |
  | Lời giảng theo kịp thời gian thực | dư nhiều | xấp xỉ, sát giới hạn (hàng đợi 20 khúc) |

  - Máy dưới 8 nhân hoặc buổi demo cần phản hồi nhanh thì chạy `demo-local.sh --fast-speech`.
  - Chưa đo medium.
  - Chưa đo trên máy khác máy dev.
- Âm thanh FLEURS là giọng đọc thu sạch, nên WER thật qua micro điện thoại trong lớp có thể cao hơn.

## 2. Lớp nhóm: ô video đen khi người tham gia không bật camera

- **Nguyên nhân**: tắt camera chỉ đặt `track.enabled = false`, nên track video vẫn còn và gửi khung đen. Ô của người khác xét "có track video" nên vẽ video, ra một ô màu đen. Ô của chính mình đã xét `camOn` nên hiện đúng.
- **Cách sửa**: thêm tín hiệu WebRTC loại `media` (`{"video": false|true}`, gửi có đích `toUserId`).
  - Mỗi máy báo trạng thái camera cho từng người: khi mở phiên với người đó, khi nhận offer từ người mới, khi bật/tắt camera, khi gọi lại, và khi nhận được camera cấp muộn.
  - Vào lớp không có camera thì báo `video: false`.
  - Bên nhận lưu trạng thái theo người gửi và quên trạng thái khi người đó rời.
  - Ô có `video: false` hiện chân dung vẽ tay theo tên + "Chưa bật camera", như ô "Chưa vào lớp".
  - Backend thêm `media` vào danh sách loại tín hiệu hợp lệ, vẫn giới hạn payload 16 KB. Buổi 1-1 bỏ qua tín hiệu này.
- **Web**: không có lớp nhóm (chỉ phòng 1-1, ADR 0023), nên không cần sửa. Web 1-1 không camera đã dùng transceiver `recvonly`.
- **Test**:
  - backend: `SignalType("media", true)` (unit); `GroupClassTests` (tín hiệu `media` tới đúng người nhận, giữ payload);
  - mobile: `group_call_controller_test` (báo cho người mới, khi bật/tắt, vào lớp không camera; nhận theo người gửi, bỏ payload sai, quên khi rời); `group_room_test` (ô Lan có hình → tắt camera thì hiện chân dung + "Chưa bật camera", không còn khung video → bật lại thì có hình; mình tắt camera thì báo cả lớp).
  - Test cũ "tín hiệu WebRTC của lớp nhóm gửi kèm toUserId" đổi sang lọc tín hiệu `offer`, vì giờ tín hiệu `media` đi trước offer.

## Kiểm thử

| Phần | Lệnh | Kết quả |
|---|---|---|
| Backend | `backend/scripts/test-in-docker.sh` (trừ Category=AI) | Unit **2118**, Integration **1137**, AiEval (test thường) **49**: xanh. Lượt đầu đỏ 1 test mới viết (`Tokenize` làm Δ thành δ), đã sửa và chạy lại xanh |
| Bộ đo AI | `backend/scripts/eval-in-docker.sh` lọc `SpeechWerEvalTests` + `SpeechEvalTests` | 2/2 qua (đo, không chặn ngưỡng); 3 lượt đo ở mục 1 |
| Mobile | `flutter analyze`; `mobile/scripts/test.sh` | Analyze sạch; **1176** xanh (~33 bỏ qua theo tag); ảnh golden `--tags screenshots` **332/332** khớp, không cập nhật ảnh |
| Web | — | Không sửa web, không chạy lại |

## Chưa làm / giới hạn
- Chưa đo WER trên lời giảng toán thật, nên chưa biết câu mồi và VAD giúp được bao nhiêu (mục 1).
- Chưa thử Whisper turbo trong stack demo trên điện thoại thật; số tốc độ đo trong container eval.
- Chưa thử ô "Chưa bật camera" trên hai điện thoại thật.
- CI GitHub vẫn bị chặn vì thanh toán; chỉ chạy test trên máy.
