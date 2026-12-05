# Báo cáo Đợt 6 — Gợi ý bài tập lời văn đúng hơn, sửa lỗi nhỏ của app, APK theo IP LAN mới

- Ngày: 2026-12-05 · Nhánh: `feat/lop-hoc-tuong-tac` (không đụng `main`, không deploy, không Neon/Render/Cloudflare,
  không đọc `C:\DoAn\keys` và `deploy-secrets`).
- Máy đo: laptop dev, GPU RTX 3050 4 GB, Ollama native; model qwen2.5 3B/7B instruct.

## 1. Tóm tắt
| Việc | Kết quả |
|---|---|
| 1. Độ chính xác gợi ý bài tập | Bộ eval mới 10 bài lời văn lớp 6–9. **7B: 6/10 → 10/10**, **3B: 3/10 → 8/10**. Đổi giá: chậm hơn (7B trung vị 37 s → 64 s) |
| 2. Ô video của mình trong lớp nhóm | Hiện chữ đầu **tên** (Nguyễn Minh Anh ⇒ "A") thay vì "B" của nhãn "Bạn"; test widget + ảnh golden mới |
| 3. Lỗi nhỏ trong ảnh Đợt 5 | 7 lỗi đã sửa (mục 4). **Không tìm thấy `&#10;`** trong ảnh Đợt 5 lẫn mã nguồn app (ghi rõ ở mục 4) |
| 4. APK theo IP LAN | `C:\DoAn\GiaSuViet-test.apk` trỏ **`http://192.168.1.5:5081`** (Wi-Fi hiện tại; Đợt 5 là .11) |
| 5. Test toàn bộ | Xem mục 6: backend, mobile, web đều xanh |

Commit (đã push): `c71c5cf` (AI hai lượt), `18af909` (chữ đầu tên), `d80ad77` (lỗi nhỏ + trạng thái "đã kiểm"),
`22fb0b9` (schema web), commit báo cáo này.

## 2. Việc 1 — vì sao 3B và 7B giải sai bài lời văn, và cách sửa

### 2.1. Bộ eval `ai/eval/homework.jsonl`
10 bài lời văn lớp 6–9, mỗi bài có đáp số kỳ vọng (`expected`: **mọi** số phải xuất hiện trong đáp án cuối) và lời giải
tham khảo: hình chữ nhật (chu vi → diện tích), gà–chó, tuổi, chuyển động, giảm giá %, nam–nữ, vòi nước, vườn (phương trình
bậc hai), vở–bút (hệ hai ẩn), số có hai chữ số. Chạy `EVAL_ONLY=homework backend/scripts/eval-in-docker.sh` — dùng
**đúng** lớp `HomeworkHintsGenerator` của production. Đo "trước" bằng bản sao mã trước khi sửa (thư mục tạm
`C:\DoAn\tp-snap-dot6`, xem mục 8), cùng máy, cùng Ollama.

### 2.2. Nguyên nhân (đọc từng câu trả lời)
- Model **đặt ẩn và lập phương trình gần như luôn đúng**. Sai nằm ở chỗ: các bước gợi ý chỉ là câu hỏi, còn `answer` được
  model **nhẩm** một lượt ⇒ sai số học (bài hình chữ nhật: tính đúng chiều dài/rộng nhưng nhân diện tích sai).
- Dòng "kiểm tra" do model tự viết **bịa kết quả** (vd. 7B: `2·20 + 4·16 = 100`, thật ra 104). Tức là yêu cầu "tự thế lại"
  bằng prompt không đủ: model nhẩm sai cả phép kiểm.
- 3B thêm lỗi lập sai quan hệ ("gấp", "hơn") ở vài bài.

### 2.3. Cách sửa (ADR 0024)
1. **Lượt 1 — lập mô hình** (prompt mới `ai/prompts/homework-plan.md`): model chỉ trả JSON gồm ẩn (tên, ý nghĩa, điều
   kiện số dương/số nguyên dương/chữ số), phương trình ASCII (mỗi dữ kiện một phương trình) và biểu thức đại lượng đề hỏi.
   **Cấm tự tính.** Đề không ra số (chứng minh…) ⇒ `kind = "other"`.
2. **Máy giải** (`HomeworkMath`, C# thuần, không thư viện ngoài): phân tích biểu thức an toàn (không `eval`; giới hạn độ dài,
   độ sâu, số mũ; chia 0 ⇒ loại), giải hệ ≤ 4 ẩn bằng Newton đa điểm xuất phát, làm tròn về phân số mẫu ≤ 100, lọc nghiệm
   theo điều kiện, **thế lại từng phương trình**. Hệ sai/vô nghiệm ⇒ báo lỗi cho model sửa 1 lần.
3. **Lượt 2 — viết gợi ý** (`homework-hints` v4): như cũ nhưng nhận khối `<ket_qua_may_tinh>` (ẩn, phương trình, nghiệm,
   đáp số, phép thế lại đã kiểm); thứ tự bước: đặt ẩn → lập phương trình → giải → đối chiếu điều kiện + thế lại.
4. **Bước tự kiểm tra đáp số**: nếu đáp án model viết thiếu số máy tính ra ⇒ thay bằng đáp án dựng từ kết quả máy kèm
   phép thế lại. API trả thêm `answerChecked`; app hiện "Máy đã giải lại và thế số kiểm tra đáp số này." hoặc nhắc học sinh
   tự thế lại khi chưa kiểm được. Lượt 1 hỏng ⇒ rơi về luồng một lượt như Đợt 5 (không làm hỏng yêu cầu). Hai lượt tính
   là một lượt quota AI.

### 2.4. Số đo trước/sau (cùng máy, cùng ngày, mỗi model một lần chạy, nhiệt độ 0)
| Bài | 7B trước | 7B sau | 3B trước | 3B sau |
|---|---|---|---|---|
| hw-hcn-chu-vi (hình chữ nhật) | ✗ 37,5 s | ✓ 71,1 s | ✗ 52,5 s | ✓ 79,3 s |
| hw-ga-cho | ✗ 50,3 s | ✓ 69,4 s | ✓ 73,8 s | ✗ 44,7 s |
| hw-tuoi | ✓ 40,6 s | ✓ 87,7 s | ✗ 45,1 s | ✓ 103,2 s |
| hw-chuyen-dong | ✓ 35,5 s | ✓ 38,9 s | ✗ 80,7 s | ✓ 83,7 s |
| hw-giam-gia | ✗ 36,1 s | ✓ 39,7 s | ✗ 64,0 s | ✓ 60,2 s (chưa kiểm) |
| hw-nam-nu | ✓ 34,4 s | ✓ 63,5 s | ✗ 43,7 s | ✓ 110,4 s |
| hw-voi-nuoc | ✓ 35,3 s | ✓ 63,3 s | ✓ 51,6 s | ✓ 98,5 s |
| hw-vuon-bac-hai | ✓ 32,2 s | ✓ 56,9 s | ✗ 34,6 s | ✓ 73,9 s |
| hw-vo-but | ✗ 39,3 s | ✓ 65,4 s | ✗ 43,5 s | ✓ 112,2 s (chưa kiểm) |
| hw-so-hai-chu-so | ✓ 46,2 s | ✓ 73,7 s | ✓ 77,2 s | ✗ 134,9 s |
| **Đúng** | **6/10** | **10/10** | **3/10** | **8/10** |
| Máy đã thế lại kiểm tra | 0/10 | 10/10 | 0/10 | 6/10 |
| Thời gian trung vị (min–max) | 36,8 s (32–50) | 64,4 s (39–88) | 52,0 s (35–81) | 91,1 s (45–135) |

Tệp kết quả: `ai/eval/results/2026-12-05-qwen2.5-{7b,3b}-instruct-nomic-embed-text-dot6-{truoc,sau}-{7b,3b}.json`.
Ngưỡng eval 0,80: 7B đạt (1,00), 3B đạt sát ngưỡng (0,80).

Nhận xét trung thực:
- **7B (mặc định) đạt 10/10 và cả 10 bài được máy thế lại kiểm tra.** Không bài nào phải thay đáp án (`replaced=0`):
  khi có khối kết quả máy, model chép đúng số.
- **3B** trượt 2 bài vì lượt lập mô hình hỏng cả sau lần sửa, rơi về luồng cũ và nhẩm sai (gà–chó: "24 gà, 12 chó",
  thử lại thấy 96 chân ≠ 100 mà vẫn kết luận; số hai chữ số: 38 thay vì 47). 2 bài khác đúng nhưng **không** được kiểm
  (model tự nhẩm đúng). Bài gà–chó 3B *trước* đúng, *sau* sai: một lần chạy, nhiệt độ 0, nên đây là dao động của model chứ
  không phải lỗi bộ giải.
- **Chậm hơn ~1,7 lần** do thêm một lượt model. Thời gian 3B ở bảng **cao bất thường** (chậm hơn cả 7B) vì Ollama giữ
  cả 7B lẫn 3B trong 4 GB VRAM suốt buổi đo, 3B bị đẩy ra CPU một phần; cả "trước" và "sau" đều đo trong cùng điều kiện
  này nên so sánh vẫn công bằng, nhưng **không** dùng làm số của chế độ `--fast-hints` (chưa đo riêng 3B một mình ở Đợt 6;
  Đợt 5 đo một lượt 4–15 s).
- App cập nhật chữ chờ: "Thường mất 40–90 giây: trợ giảng lập phương trình, máy giải và thế lại kiểm tra."
- Giới hạn còn lại: nếu model lập **sai phương trình** thì máy giải đúng phương trình sai và vẫn "✓". Bộ giải chỉ lo
  phương trình đại số ≤ 4 ẩn; hình học dựng hình, bất phương trình vẫn do model tự làm (không gắn nhãn "đã kiểm").
- 10 bài là bộ nhỏ; chưa thử ảnh chụp thật qua model thị giác với bộ này (eval dùng đề dạng chữ).

### 2.5. Test của việc 1
- Unit: `HomeworkMathTests` (phân tích biểu thức, ký hiệu `× · ÷ : ² ³ %`, nhân ngầm, chặn biểu thức nguy hiểm, giải hệ
  1–4 ẩn, phân số, điều kiện, định dạng số, so khớp số có dấu phân cách hàng nghìn), `HomeworkPlanningTests` (dựng/kiểm
  kế hoạch, hai lượt qua model giả, rơi về luồng cũ, thay đáp án sai, đếm token).
- Integration: `AiHomeworkTests` — đáp án được kiểm (`answerChecked=true`, gọi model 2 lần, có khối `<ket_qua_may_tinh>`),
  model viết đáp án sai ⇒ bị thay bằng số máy, đề không ra số ⇒ `answerChecked=false`.
- Eval: `ScoringTests` kiểm cấu trúc `homework.jsonl` và luật so khớp số.
- Mobile: `answerChecked` (thiếu trường ⇒ `false`), hai dòng trạng thái dưới đáp án.

## 3. Việc 2 — chữ đầu tên trên ô video của mình
- Trước: ô của mình lấy chữ đầu của nhãn hiển thị "Bạn" ⇒ luôn là "B".
- Sau: `nameInitial()` lấy chữ đầu của **từ cuối** trong họ tên (thói quen gọi tên tiếng Việt: Nguyễn Minh **A**nh ⇒ "A"),
  giữ dấu (Đức ⇒ "Đ"), rỗng ⇒ "?". Tên lấy từ danh sách lớp (như người khác thấy), thiếu thì từ tài khoản đăng nhập.
  Ô người khác dùng cùng hàm (Trần **L**an ⇒ "L"). Nhãn ô vẫn là "Bạn".
- Test: `name_initial_test.dart`; `group_room_test.dart` tắt camera rồi kiểm có "A", "L", "M" và **không** có "B".
- Golden mới `docs/screenshots/lop-nhom/hoc-vien-tat-camera-{sang,toi}.png` (ô "Bạn" hiện "A · Chưa bật camera").

## 4. Việc 3 — lỗi nhỏ trong ảnh `docs/screenshots/dot-5`
| Ảnh Đợt 5 | Lỗi | Sửa |
|---|---|---|
| 11 Tài khoản | "Theo máy" vỡ hai dòng trong nút chọn giao diện | Bỏ biểu tượng trong 3 ô (chỉ chữ, cùng cỡ); widget `SegmentLabel` một dòng dùng cho mọi `SegmentedButton` (giao diện, vai trò, chế độ hỏi giọng nói) |
| 11 Tài khoản (golden) | Ô vuông "□" cuối các dòng Thành tích/Bài tập/Lớp nhóm/Blog | `Icons.chevron_right` (Material, lệch chuẩn thiết kế Phosphor) ⇒ `AppIcons.caretRight` ở 4 chỗ |
| 13 Lớp nhóm | Tiêu đề dài dính sát "Còn 1/4 chỗ" | Khoảng cách tối thiểu 12 px giữa tiêu đề và số chỗ |
| 15 Sảnh | "Phòng học đã mở" đứng trơ trọi, khoảng trống bên dưới | Thêm dòng "Đã đến giờ học. Bấm Vào lớp khi bạn sẵn sàng." |
| 08 Chụp bài tập (gõ đề) | Nút "Chụp lại" dù không chụp ảnh nào | Gõ đề ⇒ "Chụp ảnh đề thay vì gõ"; có ảnh ⇒ vẫn "Chụp lại" |
| 10 Gợi ý | Hàng "Sửa đề / Bài khác" lệch vào ~12 px so với nội dung | Kéo hàng nút thẳng lề nội dung |
| 03 Trợ giảng | Lối vào "Học tập trung" ghi cứng "25 phút" (sai khi bật `--short-focus`) | "Học là cây lớn dần — rời ứng dụng là cây héo" |

**Ký tự `&#10;`**: đã soi lại 17 ảnh `docs/screenshots/dot-5` và tìm trong `mobile/lib`, `ai/`, `backend/src` (kể cả dữ liệu seed), `web/src` —
**không thấy** chỗ nào. Nếu thầy/bạn thấy ở màn nào cụ thể (có thể
từ dữ liệu nhập tay trên máy thật), cần chỉ rõ màn để tái hiện. Không sửa mò.

26 ảnh golden cũ thay đổi theo các sửa trên (đã soi: tài khoản sáng/tối, lớp nhóm, sảnh, chụp bài tập có dòng "đã kiểm").

## 5. Việc 4 — APK theo IP LAN
- IP Wi-Fi hiện tại của laptop (`ipconfig`, adapter Wireless LAN): **`192.168.1.5`**.
- Stack demo local dựng lại bằng mã mới: `infra/scripts/demo-local.sh --lan` (API `0.0.0.0:5081`, 7B, phiên tập trung 25
  phút); `http://192.168.1.5:5081/health` = 200 từ chính máy.
- `flutter build apk --debug --dart-define=API_BASE_URL=http://192.168.1.5:5081` ⇒ **`C:\DoAn\GiaSuViet-test.apk`**
  (18:35, 260 MB); đã kiểm chuỗi `http://192.168.1.5:5081` nằm trong gói.
- **Chưa** cài thử trên điện thoại thật. IP do router cấp động: nếu đổi mạng/khởi động lại router mà IP khác thì phải build
  lại (hoặc đặt IP tĩnh cho laptop trên router).
- `schema.ts` web sinh lại từ `http://localhost:5081/openapi/v1.json` (stack này): diff đúng 1 dòng `answerChecked: boolean`.

## 6. Việc 5 — kết quả kiểm thử (chạy thật)
| Phần | Lệnh | Kết quả |
|---|---|---|
| Backend định dạng | `dotnet csharpier check backend` | sạch (782 tệp) |
| Backend build | `dotnet build backend/TutorPlatform.slnx -c Release -warnaserror` | 0 cảnh báo, 0 lỗi |
| Backend test | `backend/scripts/test-in-docker.sh` (Windows chặn exe test) | **Unit 1989, Integration 1115, AiEval 37** — 0 lỗi (Đợt 5: 1909 / 1113) |
| Eval gợi ý bài tập | `EVAL_ONLY=homework …eval-in-docker.sh` (7B, 3B) | 7B 10/10, 3B 8/10 (mục 2.4) |
| Mobile | `dart format` · `flutter analyze` · `flutter test` | sạch · 0 vấn đề · **951 xanh** (28 bỏ qua = ảnh chụp, chạy riêng) |
| Mobile ảnh golden | `flutter test --run-skipped --tags screenshots test/screenshots` | **260/260** |
| Web | prettier · `eslint` · `tsc -b` · `vitest` · `vite build` | sạch · sạch · sạch · **648/648** · build xong (cần `VITE_API_BASE_URL`, đặt `http://localhost:5081`) |

## 7. Quyết định đã chọn phương án an toàn
- **Máy tính quyết đáp số, model chỉ lập mô hình và viết lời gợi ý**: không tin model ở bước số học. Giải bằng C# tự viết
  (`HomeworkMath.cs` ≈ 1.150 dòng kể cả chú thích, có test) thay vì thêm thư viện CAS: không phụ thuộc mới, không chạy mã do model sinh.
- Lượt 1 hỏng thì **rơi về luồng cũ** thay vì báo lỗi; app ghi rõ "chưa được máy kiểm tra".
- Không hạ ngưỡng eval, không sửa đáp án kỳ vọng cho khớp model.
- Bộ chọn giao diện bỏ biểu tượng thay vì thu nhỏ chữ (thu nhỏ làm "Theo máy" nhỏ hơn hai ô kia — đã thử, xấu hơn).

## 8. Việc còn lại / cần người làm
- Cài `GiaSuViet-test.apk` lên điện thoại thật cùng Wi-Fi `192.168.1.5`, thử chụp một bài lời văn (chưa làm).
- Đo `--fast-hints` (3B) khi **chỉ** 3B nằm trong VRAM với luồng hai lượt.
- Dọn tay (tôi không được phép xoá): thư mục bản sao mã cũ `C:\DoAn\tp-snap-dot6` (chỉ dùng đo "trước") và 2 tệp phụ
  `ai/eval/results/tutor-match-2026-12-05-*-dot6-sau-*.json` (không commit, sinh kèm khi chạy eval).
- Stack demo local đang mở cổng 5081 cho mạng LAN (`--lan`); chạy `infra/scripts/demo-local.sh --down` hoặc dựng lại không
  kèm `--lan` khi không cần điện thoại.
