# ADR 0024 — Gợi ý bài tập lời văn: model lập phương trình, máy tính giải và thế lại kiểm tra

- Trạng thái: Chấp nhận
- Ngày: 2026-12-05
- Liên quan: ADR 0014 (model và phần cứng), Đợt 4 (chụp bài tập), `docs/BAO-CAO-DOT-6.md`

## Bối cảnh
Đợt 5 ghi nhận cả 3B và 7B giải sai bài hình chữ nhật lời văn. Đợt 6 lập bộ eval 10 bài lời văn lớp 6–9 có đáp số
(`ai/eval/homework.jsonl`) và đo mã cũ: 7B 6/10, 3B 3/10. Đọc từng câu trả lời thấy **model đặt ẩn và lập phương trình
gần như luôn đúng**, cái sai nằm ở chỗ: các bước gợi ý chỉ là câu hỏi, còn `answer` được model "nhẩm" một lượt → sai số học;
dòng "kiểm tra" do model tự bịa (vd. 7B viết `2·20 + 4·16 = 100`, thật ra là 104).

## Quyết định
1. **Hai lượt gọi model**:
   - Lượt 1 `homework-plan` (prompt mới): model chỉ **mô hình hoá** — liệt kê ẩn (tên, ý nghĩa, điều kiện: số dương/số nguyên
     dương/chữ số), phương trình (ASCII, mỗi dữ kiện một phương trình) và biểu thức của đại lượng đề hỏi. Cấm tự tính.
     Bài không ra số (chứng minh, vẽ hình) trả `kind = "other"`.
   - Bộ giải C# `HomeworkMath` (Application, không thư viện ngoài): phân tích biểu thức an toàn (không `eval`, giới hạn độ dài,
     độ sâu, số mũ), giải hệ ≤ 4 ẩn bằng Newton đa điểm xuất phát + làm tròn về phân số mẫu ≤ 100, lọc nghiệm theo điều kiện,
     **thế lại từng phương trình** để kiểm tra.
   - Lượt 2 `homework-hints` v4: model soạn gợi ý từng bước như cũ, nhưng nhận khối `<ket_qua_may_tinh>` gồm ẩn, phương trình,
     nghiệm, đáp số và phép thế lại đã kiểm; prompt yêu cầu thứ tự đặt ẩn → lập phương trình → giải → đối chiếu.
2. **Đáp án do máy quyết**: nếu `answer` của model không chứa mọi giá trị máy tính ra, thay bằng đáp án dựng sẵn từ kết quả
   máy (đáp số + phép thế lại). DTO thêm `answerChecked`; app hiện "Máy đã giải lại và thế số kiểm tra" hoặc nhắc học sinh
   tự thế lại khi chưa kiểm (bài không ra số, model lập mô hình hỏng).
3. Lượt 1 hỏng (JSON sai, không giải được) **không làm hỏng yêu cầu**: rơi về luồng một lượt như Đợt 5, `answerChecked=false`.
   Lượt 1 chỉ thử lại 1 lần (`StructuredSpec.MaxRetries`), giới hạn 600 token. Hai lượt tính là **một** lượt quota AI.

## Hệ quả
- Đúng hơn nhiều với bài lời văn (số đo trước/sau ở báo cáo Đợt 6), số học không còn phụ thuộc model.
- Chậm hơn: thêm một lượt model (ngắn). Thời gian đo thật ghi ở báo cáo.
- Bộ giải chỉ lo phương trình đại số (≤ 4 ẩn); hình học cần dựng hình, bất phương trình, bài có nhiều nghiệm hợp lệ không
  phân biệt được vẫn do model tự làm (không gắn nhãn "đã kiểm").
- Nếu model lập **sai phương trình** thì máy giải đúng phương trình sai: thế lại vẫn "✓" với phương trình đó. Đây là giới hạn
  còn lại, ghi rõ trong báo cáo.
