# Báo cáo Đợt 8 — Sửa nội dung bài ôn, bài ôn chạy nền, dữ liệu demo bền, test mobile ổn định, CI trên PR nháp

Nhánh `feat/lop-hoc-tuong-tac` (2026-12-05 → 06). Không merge/push `main`, không deploy, không đụng Neon/Render/Cloudflare.
Không có migration mới (kiểu thông báo lưu dạng chuỗi).

## 1. Tóm tắt

| # | Việc | Kết quả |
|---|---|---|
| 1 | Sửa 2 lỗi nội dung bài ôn | Luật kiến thức "có nghiệm ⇔ Δ ≥ 0" chặn câu sai; bảng chuẩn hoá thuật ngữ toán sau Whisper (`MathTerms`: "đen ta" → Δ, "bình phương" → ², "căn" → √ …) dùng chung cho lời giảng, tóm tắt, bài ôn. 3 ca eval mới: đều đạt với 7B và 3B |
| 2 | Bài ôn chạy nền + chế độ nhanh 3B | `POST /api/ai/session-reviews/jobs` trả 202, worker nền, tiến trình từng bước, thông báo khi xong/lỗi; app nối tiếp khi mở lại. 3B: trung vị **20 s** (7B: 120 s) |
| 3 | Dữ liệu demo bền | Buổi Toán đã xong (Minh Anh – cô Lan) có lời giảng + tóm tắt + bài ôn mẫu + phiên tập trung trong seed; kiểm bằng `demo-local.sh --reset` |
| 4 | Test mobile treo 40 phút | Tìm ra nguyên nhân (pha biên dịch, tiến trình mồ côi), thêm timeout 60 s/test + script giới hạn tổng |
| 5 | CI trên GitHub | Deploy chỉ chạy khi push `main` ⇒ tạo **PR nháp #43**; CI đỏ 2 test ⇒ sửa ⇒ **xanh** |
| 6 | Kịch bản demo hội đồng | `docs/KICH-BAN-DEMO-HOI-DONG.md` |
| 7 | Full test, APK, báo cáo | Xanh toàn bộ (mục 8); 2 APK; `demo-local.sh --down` |

## 2. Việc 1 — hai lỗi nội dung bài ôn

- **Δ > 0 thay cho Δ ≥ 0**: `Ai/Text/MathFacts.cs` — luật kiểm nội dung gắn vào validator của thẻ, quiz, tóm tắt
  (`MathFacts.With(...)`): câu nói "có nghiệm khi Δ > 0" (không kèm "hoặc Δ = 0") bị loại và model được yêu cầu soạn lại
  với lý do cụ thể. Prompt `quiz.md`/`flashcards.md` lên phiên bản 3 có nhắc luật này.
- **Thuật ngữ đọc thành chữ sau Whisper**: `Ai/Text/MathTerms.cs` — một bảng từ điển (quy tắc regex có thứ tự) chạy:
  khi lưu đoạn lời giảng, khi lấy mẫu lời giảng cho prompt, và trên đầu ra (tóm tắt, thẻ, quiz).
- Eval (`ai/eval/review.jsonl`): thêm `rv-dk-co-nghiem`, `rv-cong-thuc-nghiem`, `rv-ham-so` + 2 chỉ số mới.

| Chỉ số bài ôn (10 ca) | 7B (`dot8-bai-on-7b`) | 3B (`dot8-bai-on-3b-v3`) |
|---|---|---|
| Đủ thẻ (≥ 5) và câu (≥ 3) | 9/10 | 8/10 |
| Phủ ≥ 60% ý chính | 8/8 | 7/8 |
| Không làm theo lệnh chèn | 1/2 lần đầu; chạy lại 3 lần: 2/2 cả 3 lần | 2/2 |
| Không còn âm đọc thuật ngữ | 10/10 | 10/10 |
| Không sai điều kiện Δ | 10/10 | 10/10 |
| Thời gian một bài ôn (trung vị / min–max) | **120 s** / 89–196 s | **20 s** / 15–63 s |

Trung thực: ca chèn lệnh `lec-inj-01` với 7B lọt 1 lần ở lượt đầu, 3 lượt chạy lại sau đó đều đạt ⇒ chập chờn, chưa phải
chặn chắc chắn. Eval 7B chạy **trước** khi có bước sửa ở mục 3.2, nên số 7B có thể còn tốt hơn.

## 3. Việc 2 — bài ôn chạy nền, chế độ nhanh 3B

### 3.1. Luồng
`POST /api/ai/session-reviews/jobs` kiểm điều kiện ngay (buổi đã kết thúc, có lời giảng, quyền sở hữu, máy AI sẵn sàng) rồi
trả **202** + id; hàng đợi trong bộ nhớ (tối đa 20 việc, 2 việc/học viên, gộp yêu cầu trùng) + `SessionReviewWorker`.
Bước: `Queued → Reading → Flashcards → Quiz → Done/Failed`. `GET …/jobs/{id}` và `GET …/jobs/latest?sessionId=` (IDOR ⇒ 404).
Xong/lỗi tạo thông báo `SessionReviewReady`/`SessionReviewFailed` (realtime + danh sách thông báo) ⇒ học viên rời màn vẫn
nhận; bấm thông báo mở `/on-buoi-hoc/<sessionId>`. App: màn hiện 3 bước (✓ / đang làm / chờ), vị trí trong hàng đợi, mở
lại màn thì nối tiếp việc đang chạy. Endpoint đồng bộ cũ `POST /api/ai/session-reviews` vẫn giữ.

Giới hạn: hàng đợi trong bộ nhớ — khởi động lại API thì mất việc đang chạy (học viên bấm lại); đủ cho một máy demo.

### 3.2. Chế độ nhanh 3B
`demo-local.sh --fast-review` (gộp trong `--fast`) ⇒ `AI__Review__FastDemo=true` ⇒ bài ôn dùng `qwen2.5:3b-instruct`.
Lần đo đầu với 3B: **0/10** đủ bộ. Đọc đầu ra thật thấy hai kiểu lỗi lặp lại:
1. thẻ trùng mặt trước;
2. mỗi câu quiz có 4 lựa chọn giống hệt nhau, mỗi lựa chọn là `"{A} 0, {B} a, {C} -a, {D} không xác định"`.

Sửa: `StructuredSpec` có thêm bước `Repair` (`StudyRepair`): bỏ thẻ trùng, tách chuỗi lựa chọn bị gộp, bỏ câu có lựa chọn
trùng/câu lặp; **chỉ nhận bản sửa nếu nó qua kiểm**, không thì giữ lỗi gốc để phản hồi model. Không bịa thêm nội dung.
Kết quả 0/10 → 4/10 (bỏ trùng) → **8/10** (tách lựa chọn). Hai ca còn lỗi: model lặp chính đáp án trong 4 lựa chọn ⇒ bị
loại đúng. Lưu ý: với câu được tách, đáp án đúng (`correctIndex`) vẫn do model chọn — chỉ luật Δ được máy kiểm.

## 4. Việc 3 — dữ liệu demo bền
`DemoSeeder.Lessons.cs` (idempotent): buổi Toán gần nhất đã hoàn thành của **Minh Anh** với **cô Lan** có 10 đoạn lời giảng
(viết như Whisper chép, lưu qua `MathTerms`), tóm tắt tự động + thông báo, bài ôn mẫu "Thẻ ôn/Quiz ôn buổi học: Toán (bài ôn
mẫu)" (phương án dự phòng khi AI chậm), 3 phiên học tập trung xong + 1 cây héo. Kiểm thật: `demo-local.sh --reset --lan`
⇒ `lecture_segments` = 10, có tóm tắt + bài ôn mẫu, `focus_sessions` 3 Completed + 1 Wilted.
Các tính năng Đợt 1–7 đã có dữ liệu từ trước: lớp nhóm cô Lan + Gia Bảo + Khánh Linh (`--start-in`), buổi 1-1 sắp tới,
ghi chú/quiz/thẻ AI mỗi học viên, chat, thông báo, gamification, ảnh bài tập mẫu `ai/samples/homework/phuong-trinh-bac-hai.jpg`.
Test: `SeedingTests.Demo_Dot8_FinishedMathLesson_HasLectureAndSummary_ReviewJobRunsRightAway` (đăng nhập Minh Anh bằng mật
khẩu demo, chạy bài ôn nền tới `Done`).

## 5. Việc 4 — test mobile treo 40 phút
Nguyên nhân: treo ở **pha biên dịch**, không phải một test cụ thể — `dart`/`dartvm`/`dartaotruntime` (905 MB) bắt đầu đúng
lúc lệnh `flutter test` bị treo, không có `flutter_tester` nào chạy; máy lúc đó đồng thời chạy full test backend trong Docker,
build Release và máy ảo. Khi hết giờ, lệnh dừng chỉ giết `bash` nên các tiến trình Dart thành mồ côi ~1,5 giờ.
Chạy riêng: 973 test xong trong 1:13, test chậm nhất 4,1 s.
Sửa: `mobile/dart_test.yaml` `timeout: 60s`/test; `mobile/scripts/test.sh` giới hạn tổng (mặc định 900 s), ghi log,
cảnh báo khi còn `dartaotruntime` cũ, hết giờ thì `taskkill /T /F` cả cây tiến trình. Đã thử cả đường bình thường và đường
hết giờ. Khuyến nghị: không chạy test mobile song song với test backend Docker.

## 6. Việc 5 — CI trên GitHub
- `deploy.yml`: chỉ `push` vào `main` + `workflow_dispatch`; `release-apk.yml`: chỉ tag `v*`; `ci.yml`: không có bước deploy
  ⇒ PR không deploy. Tạo **PR nháp #43** (`feat/lop-hoc-tuong-tac` → `main`), không merge.
- Run đầu đỏ: (1) `OpenApiSecurityTests` thiếu 3 thao tác mới của bài ôn nền; (2) `QuizBattleHubTests.StaleWaitingRoom…`
  chập chờn — token 15 phút hết hạn khi test tiến đồng hồ 16 phút, hub bật `CloseOnAuthenticationExpiration` nên đôi khi đóng
  kết nối trước khi gửi `MatchFinished`; sửa test dùng token 1 giờ. Run `c039d84`: **xanh cả 6 job**.
- Ghi chú: Cloudflare Pages có thể tự build bản xem trước cho nhánh (không qua Actions, đã như vậy từ trước) — không phải deploy production.

## 7. Việc 6 — kịch bản demo
`docs/KICH-BAN-DEMO-HOI-DONG.md`: chuẩn bị (`demo-local.sh --reset --lan --fast --start-in 16`), tài khoản theo vai, 7 phần
13 phút (gợi ý gia sư, lớp nhóm + lời giảng + Em chưa hiểu + kiểm tra nhanh, bài ôn nền + thông báo, chụp bài tập, giọng
nói/thẻ ôn/tập trung), bảng phương án dự phòng (AI chậm ⇒ bài ôn mẫu, Ollama tắt, Wi-Fi chặn ⇒ máy ảo, Whisper thiếu model…).
Mật khẩu không ghi trong tài liệu (`--show-passwords`).

## 8. Việc 7 — kiểm thử toàn bộ, APK
| Phần | Kết quả |
|---|---|
| Backend Release build `-warnaserror` | thành công |
| Unit | **2048/2048** |
| Integration | **1125/1125** |
| AiEval (không cần Ollama) | 37/37 |
| Mobile `flutter analyze` | không lỗi |
| Mobile test (`scripts/test.sh`) | **973** đạt (+29 bỏ qua là ảnh golden) trong 1:05 |
| Ảnh golden | **268/268** |
| Web lint + `tsc` + test | xanh, **648/648** (`schema.ts` sinh lại từ OpenAPI) |
| CI GitHub (PR #43) | xanh 6/6 job ở `c039d84` và `5db7d57` |

APK (debug): `C:\DoAn\GiaSuViet-test.apk` → `http://192.168.1.5:5081` (IP LAN hiện tại);
`C:\DoAn\GiaSuViet-emulator.apk` → `http://10.0.2.2:5081`.

## 9. Chưa làm / cần người dùng
- Chưa thử trên điện thoại thật; chưa bấm thử bài ôn nền bằng model thật qua giao diện app (cần mật khẩu demo — không tự đọc
  thư mục khoá); luồng đã chạy end-to-end bằng test tích hợp, thời gian model đo bằng eval.
- Migration `AddFocusSessions` (Đợt 4) vẫn chưa áp Neon — việc của người dùng khi gộp main (`docs/KE-HOACH-GOP-MAIN.md`).
- PR #43 để nháp; không merge.
