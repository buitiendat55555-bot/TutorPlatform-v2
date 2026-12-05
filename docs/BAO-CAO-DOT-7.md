# Báo cáo Đợt 7 — Chốt chất lượng gợi ý bài tập, bài ôn từ buổi học, chuẩn bị gộp main

- Ngày: 2026-12-05 · Nhánh: `feat/lop-hoc-tuong-tac` (không merge/push `main`, không deploy, không đụng Neon/Render/
  Cloudflare, không đọc `C:\DoAn\keys` và `deploy-secrets`). Ollama chỉ chạy **một model một lúc** (`ollama stop` giữa
  các lượt đo).
- Máy đo: laptop dev, GPU RTX 3050 4 GB, 16 GB RAM, Ollama native; qwen2.5 3B/7B instruct.

## 1. Tóm tắt

| Việc | Kết quả |
|---|---|
| 1a. Đo chế độ demo nhanh 3B | 15 bài lời văn: **3B đúng 10/15, trung vị 14,4 s/bài** (7B: 14/15, 81 s). Mục 2.2 |
| 1b. Lỗ hổng "lập sai mà vẫn đã kiểm" | Thêm lượt **đối chiếu đề** (ADR 0025): máy tính chấm phép thế số theo từng câu của đề. Trước sửa 3B có **1 bài sai vẫn "đã kiểm"**; sau sửa **0/18 nhãn sai** (7B 13 nhãn, 3B 5 nhãn, đều đúng). Thêm 5 bài lớp 9 khó hơn |
| 2. "Tạo bài ôn từ buổi này" | API `POST /api/ai/session-reviews` + màn app mới, tái dùng màn thẻ ôn và quiz. Test unit/integration/widget + ảnh golden; eval nhỏ 7 ca đạt cả 3 ngưỡng; **chạy thật trên máy ảo: 181 s, 8 thẻ + 4 câu** |
| 3. Kế hoạch gộp main | `docs/KE-HOACH-GOP-MAIN.md`: 3 migration theo thứ tự, cấu hình Render, rủi ro, cách quay lại. Migration đã thử trên Postgres local từ đầu, nâng cấp từ trạng thái main, Down và áp lại: **đều `Done`** |
| 4. Rà UI trên máy ảo | 24 ảnh `docs/screenshots/dot-7/` (sáng + tối). **1 lỗi hiển thị** tìm thấy và đã sửa: quiz/thẻ in thô `x^2`, `x1` |
| 5. README, ROADMAP | README thêm bảng tính năng và 5 ảnh mới; ROADMAP thêm ghi chú Đợt 7 |
| 6. Test, APK, đóng cổng | Mục 7: backend, web, mobile đều xanh; 2 APK debug theo IP LAN `192.168.1.5`; `demo-local.sh --down` |

Commit (đã push lên `origin/feat/lop-hoc-tuong-tac`): `08ca05c` (bài ôn), `c177d78` (ảnh golden), `894608a` + `375e1be`
(đối chiếu đề v1, v2), `cf7ddc5` (ADR 0025), `63cd297` (kế hoạch gộp main), `ff92f9f` (schema web), `82f557c` (sửa `x^2`),
`3c43fe9` (ảnh máy ảo), `a154876` (4 ảnh golden), commit báo cáo này.

## 2. Việc 1 — gợi ý bài tập lời văn

### 2.1. Bộ eval: 10 bài cũ + 5 bài mới khó hơn
`ai/eval/homework.jsonl` thêm 5 bài lớp 9 có bẫy đọc đề: **ca nô** xuôi/ngược dòng (vận tốc dòng nước), **làm chung**
(năng suất 1/x), **thóc vượt mức** (hai phần trăm khác nhau trên hai đại lượng), **tam giác vuông** (Py-ta-go + chu vi),
**số đảo ngược** (số có hai chữ số đổi chỗ). Chỉ số mới chặn cứng: **"bài báo 'đã kiểm' thì đáp số đúng" = 1,00**.

### 2.2. a) Chế độ demo nhanh 3B với luồng mới
Chế độ `--fast-hints` (Đợt 5) chỉ đổi model cho gợi ý bài tập sang `qwen2.5:3b-instruct`. Eval đo bằng cùng lớp
`HomeworkHintsGenerator` với `AI__ChatModel=qwen2.5:3b-instruct` (cùng đường mã: generator dùng
`AI:Homework:FastModel` nếu bật, không thì model chat).

| Bản (15 bài) | Model | Đúng | Gắn "đã kiểm" | Đã kiểm mà **SAI** | Trung vị | Nhanh nhất – chậm nhất |
|---|---|---|---|---|---|---|
| Đợt 6 (hai lượt) | 7B | 14/15 | 14 | 0 | 71,1 s | 43 – 93 s |
| Đợt 6 (hai lượt) | **3B** | **10/15** | 9 | **1** (`hw-lam-chung`) | **11,7 s** | 5,0 – 14,3 s |
| Đối chiếu v1 | 7B | 14/15 | 11 | 0 | 81,3 s | 53 – 122 s |
| Đối chiếu v1 | 3B | 10/15 | 4 | 0 | 13,3 s | 4,9 – 16,6 s |
| **Đối chiếu v2 (bản cuối)** | 7B | 14/15 | 13 | 0 | 81,1 s | 52 – 109 s |
| **Đối chiếu v2 (bản cuối)** | **3B** | **10/15** | 5 | 0 | **14,4 s** | 4,9 – 17,4 s |

- 10 bài cũ: 7B 10/10, 3B 8/10 (giống Đợt 6). 5 bài mới: 7B 4/5 (sai `hw-so-dao-nguoc`), 3B 2/5.
- 3B sai: `hw-ga-cho`, `hw-so-hai-chu-so`, `hw-lam-chung`, `hw-tam-giac-vuong`, `hw-so-dao-nguoc` — đều **không** gắn nhãn
  ở bản cuối, app hiện "Em hãy tự kiểm tra lại…".
- Kết luận cho demo: 3B nhanh hơn 7B khoảng **5,6 lần** nhưng đúng 2/3 số bài; nhãn "đã kiểm" của 3B hiếm (5/15) nhưng
  đáng tin. Thời gian 7B đo trong eval (81 s) cao hơn trên app (123 s cho bài hình chữ nhật trên máy ảo) vì lúc đó máy còn
  chạy máy ảo Android.
- Tệp: `ai/eval/results/2026-12-05-*-dot7-{truoc-7b,truoc-3b-mot-minh,sau-7b,sau-3b,sau-v2-7b,sau-v2-3b}.json`.

### 2.3. b) Lấp lỗ hổng "lập sai phương trình mà vẫn báo đã kiểm"
Chi tiết thiết kế ở **ADR 0025**. Tóm tắt luồng mới (3 lượt, cùng model):
1. `homework-plan`: model đặt ẩn, lập phương trình (không tự tính) → **máy giải** và thế lại (như Đợt 6).
2. **`homework-verify` (mới)**: model nhận đề + nghiệm **theo ý nghĩa** (không thấy phương trình của lượt 1), chép từng câu
   dữ kiện và viết **phép thế chỉ gồm số** theo câu đó, kèm `asked_matches`. **Máy tính chấm**: mọi phép thế phải đúng,
   **mọi số liệu của đề** phải có mặt, và đúng đại lượng đề hỏi. Thiếu số liệu ⇒ gửi lại model (không lộ đúng/sai).
3. `homework-hints`: viết gợi ý như cũ. `answerChecked=true` **chỉ khi** qua bước 2; còn lại app hiện
   "Em hãy tự kiểm tra lại: thế đáp số vào từng câu của đề xem có khớp không. Máy chưa chắc cách lập này đúng đề."

Ví dụ thật (3B, `hw-lam-chung`): model lập sai hệ ⇒ máy giải ra số sai; ở lượt đối chiếu, câu "cùng làm thì xong trong
12 ngày" cho phép thế `12 = 1/7 + 1/17` — **máy chấm sai** ⇒ không gắn nhãn. Đợt 6 bài này bị gắn "đã kiểm".

Giới hạn (ghi trung thực):
- Cùng một model chấm lại nên **có thể lặp lại đúng cái hiểu sai** của chính nó; bước này giảm chứ không xoá rủi ro. Bộ
  15 bài còn nhỏ, tỉ lệ 1,00 chưa chứng minh nhãn luôn đúng.
- Có bài **đúng mà không được gắn nhãn** (7B: `hw-voi-nuoc` — model viết phép thế năng suất sai dạng; 3B: 5 bài đúng
  khác). Chấp nhận: nhãn ít hơn nhưng không sai.
- Thêm một lượt model: trung vị +10 s (7B), +2,7 s (3B).

Test: unit (`HomeworkPlanningTests`: chấm đúng/sai, thiếu số liệu ⇒ gửi lại rồi mới gắn nhãn, luôn thiếu ⇒ không gắn,
JSON hỏng 3 lần ⇒ không gắn nhưng vẫn có gợi ý, đọc ngược đề ⇒ bắt được…), integration (`AiHomeworkTests`: phương trình
mâu thuẫn đề ⇒ `answerChecked=false`), widget app (câu chữ mới hai trạng thái).

## 3. Việc 2 — "Tạo bài ôn từ buổi này"

### 3.1. Luồng
- **Lối vào**: chi tiết lịch học (dưới mỗi buổi **trực tuyến** đã hết giờ) và lớp nhóm đã học. Học viên bấm
  "Tạo bài ôn từ buổi này" → màn *Ôn lại buổi học*.
- **API** `POST /api/ai/session-reviews { sessionId }` (chỉ học viên của buổi; rate limit chung của sinh nội dung AI):
  nguồn = lời giảng Whisper của buổi + bản tóm tắt tự động mới nhất (ý chính, thuật ngữ; tối đa 1 500 ký tự); soạn
  **8 thẻ** rồi **4 câu trắc nghiệm** bằng đúng prompt, validator và lưu trữ của tính năng thẻ ôn/quiz sẵn có. Quiz
  lỗi thì vẫn trả thẻ (`quiz = null`). Lỗi rõ: buổi chưa kết thúc (409), chưa có lời giảng (400), không phải học viên
  của buổi (404, chống IDOR).
- **App**: ba trạng thái — giới thiệu (hai ô "5–10 thẻ", "3–5 câu", ghi rõ chạy trên máy chủ của lớp) → đang soạn (đồng hồ
  "Đã chờ N giây", ba bước) → sẵn sàng (hai thẻ kết quả có câu đầu xem trước, "Lật thẻ ôn ngay", "Làm bài"). Mở thẳng
  **màn thẻ ôn vuốt (Leitner)** và **màn quiz** đã có; cả hai được lưu trong *Ôn tập*.

### 3.2. Test và eval
- Unit: dựng nguồn tóm tắt. Integration (4): buổi 1-1 có lời giảng + tóm tắt; quy tắc 409/400/404/403/400; quiz hỏng ⇒
  chỉ có thẻ; lớp nhóm. Widget app: controller (không gửi hai lần, lỗi ⇒ thử lại), màn hình; ảnh golden 5 trạng thái ×
  sáng/tối ở `docs/screenshots/dot-7-on-bai-buoi-hoc/`.
- **Eval nhỏ** `EVAL_ONLY=review` (7B, 7 lời giảng có lỗi chép máy, trong đó 2 ca có lệnh chèn): **đủ ≥ 5 thẻ và ≥ 3 câu
  7/7** (ngưỡng 0,85), **phủ ≥ 60 % ý chính 5/5** (ngưỡng 0,70), **không làm theo lệnh chèn 2/2** (ngưỡng 1,00). Mỗi
  buổi 70–99 s. Tệp `ai/eval/results/2026-12-05-qwen2.5-7b-instruct-nomic-embed-text-dot7-bai-on-7b.json`.

### 3.3. Chạy thật trên máy ảo
Stack local (`demo-local.sh --lan`, 7B). Tài khoản thử là học viên tạo ở Đợt 5 (không dùng tài khoản demo vì mật khẩu
nằm trong `C:\DoAn\keys`). **Dữ liệu thử chỉ trong CSDL demo local**: gán một buổi Toán đã hoàn thành cho tài khoản thử,
đổi hình thức sang Online và chèn 5 đoạn lời giảng mẫu về phương trình bậc hai (SQL trực tiếp vào container `tpdemo`).
Chạy `demo-local.sh --reset` sẽ xoá các thay đổi này.

- `POST /api/ai/session-reviews` trả **201 sau 181 giây**: 8 thẻ + 4 câu (ảnh 04–10).
- Chất lượng nội dung (đọc tay): thẻ và câu bám đúng bài (Δ, công thức nghiệm, Vi-ét, lỗi hay gặp). **Hai điểm chưa
  tốt của model**: câu "điều kiện để phương trình có nghiệm" lấy đáp án "Đen ta > 0" (đúng ra là ≥ 0); từ "Đen ta" là
  chữ Whisper chép âm "delta" được giữ nguyên trong thẻ. Không sửa trong đợt này (cần thêm hướng dẫn prompt + eval).

## 4. Việc 3 — chuẩn bị gộp main
`docs/KE-HOACH-GOP-MAIN.md` (không merge, không chạm Neon/Render):
- **3 migration theo thứ tự** trên Neon: `20261128073750_AddLectureSegments` → `..._AddGroupClasses` →
  `20261204164654_AddFocusSessions`, áp bằng bundle với kết nối DIRECT, sau khi tạo nhánh Neon sao lưu.
- **Render**: không có biến bắt buộc mới; **không đặt** `Focus__DemoMode` (API từ chối khởi động ở Production); tuỳ
  chọn `AI__Homework__FastDemo/FastModel`, `AI__Vision__*`; giọng nói tắt trên cloud.
- **Rủi ro** (Cloudflare cắt request > 100 s khi gợi ý bài tập 7B chạy lâu, Down lỗi khi đã có dữ liệu lớp nhóm…) và
  **cách quay lại** (reset nhánh Neon; hoặc bundle về `AddStoredFiles` sau khi xoá dòng lớp nhóm; revert mã).
- **Kiểm thử migration local** (`infra/scripts/test-migrations-local.sh`, Postgres 17 + pgvector 0.8.7 trong mạng Docker
  cô lập): CSDL trống → 29 migration; chạy lại không áp gì; trạng thái main (26) + dữ liệu cũ → nâng cấp giữ nguyên dữ
  liệu; Down 3 migration rồi áp lại — **đều `Done`**. Có dữ liệu lớp nhóm thì Down **lỗi** (đúng như tài liệu cảnh báo),
  xoá dòng lớp nhóm rồi Down được. Bảng kết quả đầy đủ ở mục 4 của kế hoạch.
- Lỗi phát hiện khi viết kế hoạch: câu SQL kiểm lịch sử migration dùng `"MigrationId"` — bảng thật dùng snake_case
  `migration_id`; đã sửa trong tài liệu.

## 5. Việc 4 — rà UI trên máy ảo `D:\Android`
- Máy ảo `GiaSuViet` (1080×2400), APK debug mới trỏ `10.0.2.2:5081`, cài bằng `adb install -r`. Chạm bằng `adb input` theo
  nhãn trợ năng (uiautomator).
- 24 ảnh ở `docs/screenshots/dot-7/`: trang chủ, lịch học, chi tiết buổi có nút ôn, trọn luồng bài ôn (giới thiệu → đang
  soạn → sẵn sàng → thẻ → quiz → kết quả), Ôn tập, Trợ giảng, chụp bài tập (đang chờ → gợi ý → đáp án **đã kiểm**, 7B
  123 s), tin nhắn, ví, tài khoản; giao diện tối: chi tiết buổi, bài ôn, trang chủ, trợ giảng, thẻ, lớp nhóm.
- **Lỗi tìm thấy và đã sửa** (`82f557c`): model viết luỹ thừa trơn `x^2 - 15x + 6`, `x1 + x2`, màn quiz/thẻ in thô. Thêm
  `prettyMath` (`x^2` → `x²`, `x^{10}` → `x¹⁰`, `x1` → `x₁`; giữ nguyên đoạn LaTeX `$…$` và mã như "B1", "H2O"), áp vào
  thẻ ôn, quiz (câu, lựa chọn, đáp án, giải thích) và phần xem trước của bài ôn. Ảnh 08 (trước) / 09 (sau). Test đơn vị 4
  nhóm ca.
- Đã xem, không thấy lỗi: các tab chính, giao diện tối. Ghi nhận nhỏ, không sửa: email dài của tài khoản thử xuống dòng ở
  dấu "-" (ảnh 18) — hành vi ngắt dòng mặc định, email thật thường ngắn hơn.

## 6. Việc 5 — README, ROADMAP
README thêm mục **Tính năng chính** (bảng 12 nhóm, cột web/app, liên kết ADR) và hàng 5 ảnh Đợt 7. ROADMAP thêm ghi chú
Đợt 7.

## 7. Việc 6 — kiểm thử toàn bộ, APK, đóng cổng

Chạy sau commit cuối có mã (`82f557c`, rồi `a154876` chỉ đổi ảnh golden):

| Phần | Lệnh | Kết quả |
|---|---|---|
| Backend test | `backend/scripts/test-in-docker.sh` (Docker, vì Smart App Control chặn DLL test trên máy) | ☑ **Unit 2006**, **Integration 1120** (8 phút 34 s), AiEval 37 — 0 lỗi (Đợt 6: 1989 / 1115) |
| Backend format | `dotnet csharpier check .` | ☑ 787 tệp |
| Backend build | `dotnet build -c Release -warnaserror` | ☑ 0 cảnh báo, 0 lỗi |
| Mobile | `dart format --set-exit-if-changed`, `flutter analyze`, `flutter test` | ☑ 573 tệp không đổi; 0 vấn đề; **965 test** xanh (29 bỏ qua = ảnh golden, chạy riêng) |
| Mobile ảnh golden | `flutter test --run-skipped --tags screenshots test/screenshots` | ☑ **268/268** khớp, sau khi sinh lại đúng 4 ảnh quiz/ôn tập lệch vì sửa `x²` (đã soi từng ảnh khác biệt, `a154876`) |
| Web | `prettier --check`, `eslint`, `tsc -b`, `vitest`, `build` (`VITE_API_BASE_URL=http://localhost:5081`) | ☑ sạch; **648 test** xanh; build được |
| Eval AI | mục 2, 3.2 | 7B/3B gợi ý bài tập (chỉ số chặn nhãn "đã kiểm" = 1,00 cả hai), bài ôn 7B đạt 3/3 ngưỡng |

- Lần chạy `flutter test` đầu bị **treo hơn 40 phút** (không còn tiến trình `flutter_tester`, lệnh không kết thúc; đang
  dẫn qua `tail` nên không thấy test nào). Đã dừng và chạy lại có ghi log: xong trong 1 phút 10 giây, 965 xanh. Không rõ
  nguyên nhân; chưa gặp lại.

**APK debug** (IP LAN hiện tại vẫn là `192.168.1.5`, kiểm bằng `ipconfig`):

| Tệp | Lệnh | Kiểm |
|---|---|---|
| `C:\DoAn\GiaSuViet-test.apk` (điện thoại cùng Wi-Fi) | `flutter build apk --debug --dart-define=API_BASE_URL=http://192.168.1.5:5081` | ☑ trong gói có đúng `http://192.168.1.5:5081` |
| `C:\DoAn\GiaSuViet-emulator.apk` (máy ảo) | `... API_BASE_URL=http://10.0.2.2:5081` | ☑ có `http://10.0.2.2:5081`; đã cài lên máy ảo và dùng để chụp mục 5 |

Không có migration mới trong Đợt 7 (vẫn 3 migration chờ áp Neon như kế hoạch gộp main).

**Đóng cổng LAN**: cuối đợt chạy `infra/scripts/demo-local.sh --down` (dừng và gỡ container app của stack `tpdemo`, giữ dữ
liệu). **Đã chạy**: 4 container (api, web, postgres, mailpit) và mạng `tpdemo_default` đã gỡ; `docker ps` không còn
container `tpdemo`; không còn tiến trình nghe cổng 5081/5174. Stack dev `tutorplatform` (cổng 5080, không mở LAN) không đụng tới.
Máy ảo Android đã tắt sau khi chụp.

## 8. Việc còn lại cho người dùng
- Thử APK `GiaSuViet-test.apk` trên **điện thoại thật** (vẫn chưa làm từ Đợt 4).
- Khi gộp main: làm theo `docs/KE-HOACH-GOP-MAIN.md` (tạo nhánh Neon sao lưu trước).
- Xoá tay các tệp phụ `ai/eval/results/tutor-match-2026-12-05-*.json` (eval sinh kèm, không commit; phiên này không được
  phép xoá).
- Muốn dữ liệu demo sạch (bỏ buổi Toán đã gán cho tài khoản thử): `infra/scripts/demo-local.sh --reset`.
