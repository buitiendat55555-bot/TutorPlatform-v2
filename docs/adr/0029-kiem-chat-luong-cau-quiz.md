# ADR 0029 — Kiểm chất lượng câu trắc nghiệm do model soạn (Đợt 20)

Ngày: 2026-12-20. Trạng thái: chấp nhận.

## Bối cảnh
Khi quay video Đợt 19, kiểm tra nhanh trong lớp (model 3B, `--fast-quiz`) phát câu hỏi cụt "…có nghiệm khi Δ ≥". Validator cũ chỉ kiểm schema (4 lựa chọn khác nhau, `correctIndex` 0–3, độ dài) và luật "có nghiệm ⇔ Δ ≥ 0" (Đợt 8). Đo 20 lần soạn bằng 3B (nhiệt độ 0,3 như production) trên 3 lời giảng: 14/54 câu (26%) lỗi. Lỗi gồm: chọn sai số nghiệm hoặc giá trị Δ, hoặc không có lựa chọn nào đúng; hai lựa chọn trùng nhau bị nhãn "{0}"/"{3}" che mất; lựa chọn gộp 4 đáp án hoặc chỉ là chữ "A". Ngoài ra 42/54 câu ghi thừa nhãn "{A}" trong lựa chọn, và 2/20 lần hỏng hẳn.

## Quyết định
1. `QuizQuality.Check` chạy sau schema, cùng chỗ với luật kiến thức, và mọi lỗi được gửi lại model như lỗi schema (sinh lại tối đa 2 lần). Các luật:
   - câu hỏi/lựa chọn cụt (kết thúc bằng phép toán, dấu so sánh, từ nối không có dấu hỏi, "…", ngoặc chưa đóng);
   - câu trùng;
   - lựa chọn trùng sau khi bỏ nhãn; lựa chọn gộp nhiều đáp án hoặc chỉ là nhãn;
   - đáp án đúng là "tất cả/không có đáp án nào"; lời giải thích nhắc nguyên văn một lựa chọn khác;
   - câu về **một phương trình bậc hai có hệ số số**: máy tự tính Δ rồi đối chiếu (hỏi giá trị Δ hoặc hỏi số nghiệm). Câu giả định ("Nếu Δ = 9…") và Δ' thì bỏ qua.
2. Sửa nhẹ, không gọi lại model:
   - bỏ nhãn A–D/0–3 khi cả 4 lựa chọn đều có nhãn đúng thứ tự;
   - đặt lại `correctIndex` chỉ khi đúng một lựa chọn khớp kết quả máy tính **và** lời giải thích của model có chính giá trị Δ đó.

   Thiếu hẳn đáp án đúng thì vẫn sinh lại.
3. `StructuredSpec.Salvage`: sau lần thử cuối vẫn lỗi, gom các câu đạt mọi luật từ cả 3 lần thử (mới nhất trước) và bỏ câu trùng. Đủ số câu tối thiểu thì nhận; không đủ thì báo lỗi như cũ.
4. Prompt `quiz` v4 nói rõ: câu hỏi trọn vẹn kết thúc bằng "?", không ghi nhãn, không gộp đáp án, tính Δ trong lời giải thích.

## Kết quả (3B, 20 lần soạn, `ai/eval/results/quiz-quality-dot20-*.json`)
| | Câu lỗi | Nhãn thừa | Lần hỏng hẳn | Trung vị |
|---|---|---|---|---|
| Trước (prompt v3, không kiểm) | 14/54 (26%) | 42/54 | 2/20 | 7,4 s |
| Chỉ prompt v4 | 22/60 (37%), có 3 câu cụt "…khi Δ ≥?" | 27/60 | 0/20 | 6,7 s |
| Sau (v4 + kiểm + sửa nhẹ + gom câu) | **0/57** | **0/57** | 1/20 | 6,5 s |

Prompt một mình không giảm lỗi (còn tái hiện đúng câu cụt của video); phần làm nên khác biệt là kiểm bằng máy.

## Hệ quả
- Luật Δ chỉ áp cho phương trình bậc hai có hệ số số; câu ở môn khác chỉ được kiểm cụt, trùng và nhãn.
- Còn 1/20 lần không đủ 3 câu đạt sau 3 lần thử (≈ 23 s): gia sư thấy lỗi như trước và bấm lại.
- Áp cho mọi chỗ dùng `StudyJobs.QuizSpec`: kiểm tra nhanh, quiz học liệu, bài ôn sau buổi học.
