# ADR 0025 — Đối chiếu đề trước khi báo "đã kiểm" ở gợi ý bài tập lời văn

- Trạng thái: Chấp nhận
- Ngày: 2026-12-05
- Liên quan: ADR 0024 (hai lượt: model lập phương trình, máy giải), `docs/BAO-CAO-DOT-7.md`

## Bối cảnh
ADR 0024 cho máy tính giải và thế lại **hệ phương trình do model lập**. Nhãn `answerChecked` nghĩa là "nghiệm thoả hệ" — nhưng
nếu model **lập sai hệ** (đọc ngược "nhanh hơn", quên một câu dữ kiện, trả lời nhầm đại lượng) thì máy vẫn giải đúng cái hệ sai
và app vẫn báo "Máy đã giải lại và thế số kiểm tra". Đo thật trên bộ 15 bài (10 bài cũ + 5 bài lớp 9 khó hơn thêm ở Đợt 7)
bằng mã Đợt 6: 3B có bài `hw-lam-chung` **sai mà vẫn `checked=True`** (xem `BAO-CAO-DOT-7.md`). Nhãn "đã kiểm" sai một lần là
mất giá trị.

## Quyết định
1. **Lượt thứ ba `homework-verify`** (giữa "lập mô hình" và "viết gợi ý"), cùng model:
   - Model nhận đề + nghiệm máy tính **theo ý nghĩa** ("chiều rộng (cm) = 6", "Đề hỏi: diện tích = 54 cm²") — **không** nhận
     phương trình của lượt 1, để không chép lại cái hiểu sai.
   - Model chép **từng câu dữ kiện** và viết **phép thế chỉ gồm số** theo đúng ý câu đó (`38 + 4 = 3*(10 + 4)`), và trả
     `asked_matches` (đại lượng máy ra có đúng thứ đề hỏi không, ví dụ "năm ngoái" ≠ "năm nay").
2. **Máy tính chấm**, không phải model (`HomeworkVerification.Judge`): "đã kiểm" chỉ khi
   - mọi phép thế đọc được (không chữ cái) và **đúng** (sai số tương đối 1e-6);
   - **mọi số liệu của đề** có mặt trong ít nhất một phép thế (gộp "250 000", bỏ "Bài 3." ở đầu; phần trăm p chấp nhận p,
     p/100, 1 ± p/100; phân số a/b theo giá trị hoặc cả a lẫn b) — chống bỏ sót câu dữ kiện;
   - `asked_matches = true`.
3. **Thiếu số liệu ⇒ gửi lại model** (tối đa 2 lần) với lỗi "chưa có phép thế nào dùng số liệu X của đề". Lỗi gửi lại **không
   bao giờ** nói phép thế nào đúng/sai — nếu nói, model sẽ chỉnh số cho "khớp" và bước kiểm mất nghĩa.
4. Không chắc (phép thế sai, thiếu số, model báo sai đại lượng, JSON hỏng sau thử lại) ⇒ `answerChecked=false`; gợi ý **vẫn**
   dùng số máy tính (thường đúng), chỉ đổi nhãn: app hiện "Em hãy tự kiểm tra lại: thế đáp số vào từng câu của đề xem có khớp
   không. Máy chưa chắc cách lập này đúng đề." AI mất kết nối ở lượt này ⇒ trả lỗi như hai lượt kia.

## Số đo (15 bài, mỗi model chạy một mình trên RTX 3050 4 GB)

| Bản | Model | Đáp số đúng | Gắn "đã kiểm" | Đã kiểm mà SAI | Trung vị / bài |
|---|---|---|---|---|---|
| Đợt 6 (hai lượt) | 7B | 14/15 | 14 | 0 | 71,1 s |
| Đợt 6 (hai lượt) | 3B | 10/15 | 9 | **1** (`hw-lam-chung`) | 11,7 s |
| Đối chiếu v1 (prompt v1, không gửi lại khi thiếu số) | 7B | 14/15 | 11 | 0 | 81,3 s |
| Đối chiếu v1 | 3B | 10/15 | 4 | 0 | 13,3 s |
| **Đối chiếu v2** (prompt v2 + gửi lại khi thiếu số) | 7B | 14/15 | 13 | 0 | 81,1 s |
| **Đối chiếu v2** | 3B | 10/15 | 5 | 0 | 14,4 s |

Tệp: `ai/eval/results/2026-12-05-*-dot7-{truoc-7b,truoc-3b-mot-minh,sau-7b,sau-3b,sau-v2-7b,sau-v2-3b}.json`. 3B v2:
`hw-lam-chung` lập sai hệ, máy chấm phép thế theo câu đề ra sai (`12 ~ 1/7 + 1/17`) ⇒ không gắn nhãn.

## Hệ quả
- Mục tiêu đo bằng chỉ số chặn mới của eval: **"bài báo 'đã kiểm' thì đáp số đúng" = 1.00**. Số đo trước/sau ở báo cáo Đợt 7.
- Đổi lại: thêm một lượt model (trung vị +10 s với 7B, +2,7 s với 3B trên GPU 4 GB) và một số bài **đúng nhưng không được gắn nhãn**
  (model chấm lại bỏ sót số liệu / báo nhầm đại lượng). Chấp nhận: nhãn ít hơn nhưng đáng tin hơn.
- Giới hạn trung thực: model chấm lại có thể lặp lại đúng cái hiểu sai của chính nó (cùng model, cùng cách đọc đề) và viết
  phép thế "đúng" cho hệ sai. Bước này **giảm** chứ không **xoá** được rủi ro; đề bộ eval nhỏ (15 bài) nên tỉ lệ 1.00 chưa
  chứng minh được nhãn luôn đúng.
- Prompt `homework-verify` là prompt bắt buộc (`PromptIds.Required`): thiếu tệp ⇒ API không khởi động.
