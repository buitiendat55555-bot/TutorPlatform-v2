# Báo cáo Đợt 20: sửa câu quiz cụt, chọn bài chụp, ảnh cho slide, báo cáo v2, chạy lại toàn bộ

Ngày 2026-12-20, nhánh `feat/lop-hoc-tuong-tac`. Không thêm tính năng mới. Không đụng `main`, Deploy, Neon, Render, Cloudflare. Không đọc `C:\DoAn\keys`: mật khẩu demo chỉ đi qua các script đọc `demo-local.env` và không in ra. Không chạy hai bản build song song. Máy ảo `-memory 2048`.

## Tóm tắt

| # | Việc | Kết quả | Commit |
|---|---|---|---|
| 1 | Câu quiz 3B bị cụt ("…có nghiệm khi Δ ≥") | ☑ Kiểm từng câu: cụt, trùng, nhãn thừa, thiếu đáp án đúng, và máy tự tính Δ. Câu lỗi thì sinh lại tối đa 2 lần, sửa nhẹ chỗ chắc chắn, gom câu đạt sau 3 lần thử. Prompt `quiz` v4, bộ eval 20 lần. **Câu lỗi 14/54 (26%) → 0/57** (ADR 0029) | `72c4c65`, `ea4bc7c` |
| 2 | Chụp bài mất 135 s, ra "chưa chắc" | ☑ Đo 5 bài của kịch bản (+1 ảnh mới) với 3B và 7B. Chọn **bài hình chữ nhật**: gõ đề với 3B ra "đã kiểm" 4/4 trong 10–12 s. Đã ghi vào `KICH-BAN-DEMO-HOI-DONG.md` mục 5 | `a992969` |
| 3 | 12 ảnh cho slide | ☑ `C:\DoAn\anh-cho-slide\` (không vào git), kèm `GHI-CHU.txt` | — |
| 4 | Báo cáo v2 | ☑ Xuất lại `C:\DoAn\BaoCao-GiaSuViet-v2.docx` (7,9 MB, 21 hình, 19 bảng) từ Markdown đã cập nhật số test và tính năng Đợt 18–20. `BaoCao-GiaSuViet.docx` không đổi (md5 trước/sau khớp) | (commit này) |
| 5 | Chạy lại toàn bộ test + diễn tập 2 lần | Test xanh (mục 5.1). Diễn tập: **2/2 lần qua** | — |

Không có migration mới.

## 1. Câu quiz cụt

### 1.1. Vì sao có lỗi
Đây là kiểm tra nhanh trong lớp ở chế độ demo `--fast-quiz` (model 3B, thêm ở Đợt 19). Validator cũ chỉ kiểm:
- schema: 4 lựa chọn khác nhau, `correctIndex` 0–3, độ dài;
- luật "có nghiệm ⇔ Δ ≥ 0" (Đợt 8).

Câu bị cụt, hay không có đáp án đúng, vẫn lọt qua.

### 1.2. Cách sửa (ADR 0029)
- **`QuizQuality.Check`** chạy cùng chỗ với luật kiến thức. Mọi lỗi tìm được gửi lại cho model, và model sinh lại tối đa 2 lần. Kiểm:
  - câu hỏi hoặc lựa chọn bị cụt: kết thúc bằng phép toán hay dấu so sánh, bằng từ nối mà không có dấu hỏi, bằng "…", hoặc ngoặc chưa đóng;
  - câu hỏi trùng nhau;
  - lựa chọn trùng nhau sau khi bỏ nhãn; lựa chọn chỉ là nhãn ("A", "{0}"); một lựa chọn gộp nhiều đáp án;
  - đáp án đúng là "tất cả / không có đáp án nào";
  - lời giải thích trích nguyên văn một lựa chọn khác với đáp án;
  - câu về một phương trình bậc hai có hệ số số: máy tự tính Δ, rồi đối chiếu giá trị Δ hoặc số nghiệm mà đáp án đưa ra.
- **Sửa nhẹ, không gọi lại model:**
  - bỏ nhãn A–D hoặc 0–3 khi cả 4 lựa chọn đều có nhãn theo đúng thứ tự;
  - đặt lại `correctIndex` chỉ khi có đúng một lựa chọn khớp kết quả máy tính **và** lời giải thích có đúng giá trị Δ đó.
- **Gom câu đạt** (`StructuredSpec.Salvage`): nếu cả 3 lần thử vẫn lỗi, lấy các câu đạt mọi luật từ cả 3 lần, bỏ câu trùng. Đủ số câu tối thiểu thì nhận.
- **Prompt `quiz` v4:**
  - câu hỏi phải trọn vẹn và kết thúc bằng "?";
  - không ghi nhãn, không gộp đáp án;
  - với một phương trình cụ thể thì tính Δ trong lời giải thích.
- Áp cho mọi chỗ dùng `StudyJobs.QuizSpec`: kiểm tra nhanh, quiz học liệu, bài ôn sau buổi học.

### 1.3. Đo trước/sau
Đo trên 3B, 20 lần soạn × 3 câu, nhiệt độ 0,3 như production, trên 3 lời giảng. Lệnh: `QuizQualityEvalTests`, dữ liệu `ai/eval/live-quiz.jsonl`. Kết quả ghi ở `ai/eval/results/quiz-quality-dot20-*.json`.

| | Câu lỗi | Nhãn thừa | Lần hỏng hẳn | Trung vị |
|---|---|---|---|---|
| Trước (prompt v3, không kiểm) | 14/54 (26%) | 42/54 | 2/20 | 7,4 s |
| Chỉ đổi prompt v4 | 22/60 (37%), có 3 câu cụt "…khi Δ ≥?" | 27/60 | 0/20 | 6,7 s |
| **Sau** (v4 + kiểm + sửa nhẹ + gom câu) | **0/57** | **0/57** | 1/20 | 6,5 s |

- Lỗi "trước" gồm 10 câu sai hoặc thiếu đáp án, 3 câu có hai lựa chọn trùng, 3 câu có lựa chọn gộp hoặc chỉ có nhãn.
- Chỉ sửa prompt thì không đủ: lỗi còn tăng, và câu cụt của video xuất hiện lại. Phần tạo ra khác biệt là bước kiểm bằng máy.
- Vẫn còn 1/20 lần không đủ 3 câu đạt sau 3 lần thử (khoảng 23 s). Khi đó gia sư thấy thông báo lỗi như trước và bấm lại.
- Luật Δ chỉ áp cho phương trình bậc hai có hệ số số. Câu ở môn khác chỉ được kiểm cụt, trùng và nhãn.

### 1.4. Test
- **Unit `QuizQualityTests`:** mỗi luật có ca dựng từ đầu ra thật của 3B, kể cả câu "…có nghiệm khi Δ ≥".
- **`StudyTests`:** 2 ca gom câu đạt, một ca đủ câu và một ca không đủ câu.
- **Integration `AiStudyTests`:** cập nhật phiên bản prompt thành `quiz@4`.
- **`ea4bc7c`:** khi chạy lại toàn bộ, 6 test lớp học hỏng. Nguyên nhân là dữ liệu quiz giả trong test dùng lựa chọn trơn `"A".."D"`, đúng kiểu lỗi mà bước kiểm mới chặn. Đã đổi dữ liệu giả thành lựa chọn có nội dung, không đổi khẳng định nào của test.

## 2. Chọn bài chụp cho buổi bảo vệ
Script `infra/scripts/demo-homework-pick.mjs` đăng nhập học viên demo, gọi đúng API của app (`/api/ai/homework/read` và `/hints`) và ghi kết quả vào `docs/demo/chon-bai-chup-*.json`. Ngoài 5 bài của kịch bản, tôi thêm ảnh đề `ai/samples/homework/hinh-chu-nhat.jpg`, viết tay trên giấy kẻ.

| Bài | 3B `--fast` (gợi ý, nhãn) | 7B mặc định |
|---|---|---|
| **Gõ đề hình chữ nhật chu vi 30 cm** | **10–12 s, đã kiểm 4/4** (54 cm²) | 74–83 s, đã kiểm 2/2 |
| Ảnh `hinh-chu-nhat.jpg` (mới) | đọc 25–27 s + gợi ý 29–36 s, đã kiểm 3/4 | — |
| Gõ đề chuyển động 50/40 km/h, 9 giờ | 15–18 s, đã kiểm 1/6 | 56–58 s, đã kiểm 2/2 |
| Gõ đề x² − 5x + 6 = 0 | 12–15 s, chưa chắc 0/6 | 71–80 s, đã kiểm 2/2 |
| Gõ đề gà chó 36 con, 100 chân | 4 s, **sai** (24/12) | 76 s, đã kiểm 2/2 |
| Ảnh `phuong-trinh-bac-hai.jpg` (cảnh 08 của video) | đọc ~30 s + 31–33 s, chưa chắc; 3B sai | đọc 25–27 s + 118–122 s, chưa chắc |

- **Vì sao cảnh 08 ra "chưa chắc":** câu b của ảnh hỏi "tổng hai nghiệm". Bộ giải không thế lại được một tổng, nên với 7B bài này luôn "chưa chắc", dù đáp án 7/2 đúng.
- **Chọn:** gõ đề hình chữ nhật với stack `--fast`. Nếu muốn khoe phần đọc ảnh thì dùng ảnh hình chữ nhật: tổng khoảng 1 phút, "đã kiểm" 3/4 lần.
- **Lần sai nhãn duy nhất là của 3B, và là "chưa chắc" với đáp án đúng.** Không có đáp án sai nào mang nhãn "đã kiểm".
- Mỗi học viên có giới hạn 10 lần gọi AI mỗi phút và hạn mức trong ngày. Khi đo đã chạm cả hai, nên kịch bản ghi: tập dượt nhiều thì `--reset` lại trước giờ bảo vệ.

## 3. Ảnh cho slide
Có 12 ảnh PNG trong `C:\DoAn\anh-cho-slide\`, không vào git. `GHI-CHU.txt` ghi nguồn và nội dung từng ảnh:
1. logo trên màn khởi động;
2. trang chủ học viên, nền sáng;
3. trang chủ học viên, nền tối;
4. phòng học 1-1 phía gia sư, mức hiểu bài 67%;
5. bảng trắng có bàn phím ký hiệu toán, nền tối;
6. lời giảng Whisper trực tiếp;
7. giải thích "Em chưa hiểu";
8. lời mời khách bằng QR;
9. khách trả lời kiểu Kahoot, nền tối;
10. top 3 có pháo giấy;
11. màn trình chiếu bình chọn nhanh, nền tối;
12. chụp bài tập, gợi ý từng bước.

Nguồn: ảnh chụp màn Đợt 16–17 (`docs/screenshots/dot-16`, `dot-17`) và khung cắt từ bản quay video Đợt 19. Ở ảnh lời mời QR, dòng URL có khoá trình chiếu `#k=` đã được làm mờ. Tôi cố ý không dùng khung quiz trong app của video, vì khung đó có câu hỏi cụt (mục 1).

## 4. Báo cáo v2
Bản v2 sinh từ `docs/bao-cao-do-an/*.md` bằng công cụ `xuat-word` (`npm run build -- C:/DoAn/BaoCao-GiaSuViet-v2.docx`), nên tôi sửa Markdown rồi xuất lại.

- **Trước khi ghi đè:** kiểm tra v2 cũ. Tệp vẫn là bản do script sinh: revision 1, còn 24 chỗ `[CẦN ĐIỀN]`, chưa ai sửa tay trong Word. Bản cũ đã được sao lưu vào thư mục tạm.
- **Chương 4:**
  - bảng số test thêm Đợt 18, 19 và lần chạy cuối Đợt 20;
  - bảng chất lượng AI thêm 2 dòng: câu kiểm tra nhanh 14/54 → 0/57, và chọn bài chụp;
  - thêm đoạn về cách kiểm câu quiz;
  - mục mới **4.3.4 "Diễn tập demo và video giới thiệu (Đợt 18–20)"**, các mục sau lùi số;
  - mục rà soát thêm Đợt 18: 3 lỗi API khách, ghi chú lộ tên học viên, vé màn trình chiếu.
- **Chương 5:**
  - kết quả thêm video giới thiệu và kiểm câu quiz;
  - 29 ADR;
  - **5365 test** ở lần chạy cuối Đợt 20 (Unit 2236, Integration 1151, AiEval 49, mobile 1235, web 694);
  - "Nhánh Đợt 1–20 chưa triển khai".
- **Kiểm tra:** dò chữ trong `document.xml` thấy đủ các nội dung mới. Máy dev không có Word, nên mục lục và số trang sẽ cập nhật khi mở tệp và chọn **Yes**.
- **Bản v1** `BaoCao-GiaSuViet.docx` không bị đụng tới: md5 trước và sau khớp.

## 5. Chạy lại toàn bộ và diễn tập

### 5.1. Test (2026-12-20)

| Phần | Lệnh | Kết quả |
|---|---|---|
| Backend Unit | `backend/scripts/test-in-docker.sh` | **2236** qua |
| Backend Integration | như trên | **1151**: lần đầu 1145 qua và 6 hỏng (mục 1.4). Sau khi sửa dữ liệu giả, chạy lại 3 lớp đó: 19/19 qua |
| AiEval (không cần Ollama) | như trên | **49** qua |
| AiEval chất lượng quiz (Ollama thật) | `eval-in-docker.sh`, `QuizQualityEvalTests` | 3 lần đo ở mục 1.3 |
| Mobile | `mobile/scripts/test.sh` | **1235** qua. 350 ảnh golden không chạy lại vì Đợt 20 không sửa giao diện mobile |
| Web | `npm run test` + `npm run lint` | **694** qua, lint sạch |

### 5.2. Diễn tập
- Dựng lại image `tpdemo-api` và `tpdemo-web` bằng `docker compose -p tpdemo -f infra/docker-compose.yml build api web`, nên mã chạy diễn tập là mã Đợt 20.
- Mỗi lần diễn tập: `demo-local.sh --reset --fast --whisper-volume --no-build` rồi `mobile/scripts/demo-e2e.sh`.

| Lần | Reset | Kịch bản 12 bước | Tổng (gồm build + cài app) | Kiểm tra nhanh 3B | Gợi ý bài chụp 3B |
|---|---|---|---|---|---|
| 1 | ☑ | **Qua**, 6 phút 27 giây | 696 s | lần soạn đầu đạt, 8,7 s | 10,7 s |
| 2 | ☑ | **Qua**, 5 phút 15 giây | 368 s | lần soạn đầu đạt, 8,1 s | 11,3 s |

- Log không có mật khẩu.
- Có một ghi nhận nhỏ, có từ trước Đợt 20 và không sửa ở đợt này: ngay sau `auth/logout`, app còn gọi `notifications/unread-count` và `gamification/me` một lần mà không có token. Hai lời gọi trả 401, chỉ hiện trong log debug của dio. App vẫn về màn đăng nhập bình thường, và kịch bản không hỏng vì lỗi này.

## 6. Chưa làm / còn hạn chế
- Vẫn còn 1/20 lần kiểm tra nhanh bằng 3B không soạn đủ 3 câu đạt. Gia sư phải bấm lại, mất thêm khoảng 23 s.
- Chụp bài với 3B chỉ chắc chắn ra "đã kiểm" ở bài hình chữ nhật. Các bài khác hoặc "chưa chắc" (đáp án vẫn có thể đúng), hoặc sai như bài gà chó. Muốn đúng nhiều bài hơn thì dùng 7B, mất 56–83 s.
- Chưa thử trên điện thoại thật.
- Chưa push lên `main`, chưa áp migration lên Neon. Lý do và trình tự ở `KE-HOACH-GOP-MAIN.md`, mục 8.
