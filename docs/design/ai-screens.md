# Thiết kế màn hình trợ giảng AI — Giai đoạn 7

Bổ sung cho `docs/design/HE-THONG-THIET-KE.md` (nguồn sự thật về token, chữ, CẤM) và `docs/design/web-screens.md` (khung trang, ký hiệu wireframe, checklist §5). Tài liệu này chỉ quy định **bố cục và hành vi** của các màn AI. Mọi màu/bo góc là **tên token có sẵn** — web: `bg-background`, `bg-surface`, `text-foreground`, `text-muted-foreground`, `border-border`, `bg-primary`, `bg-primary-soft`, `text-primary`, `text-highlight`, `text-success/warning/danger`, `rounded-control` 8px, `rounded-card` 12px, `shadow-soft`; Flutter: `AppColors.{background, surface, foreground, muted, border, primary, primarySoft, accent, success, warning, danger}`. **Không thêm token mới.** Chữ phụ ở chế độ tối dùng `muted` `#A8A29A` (đã sửa GĐ5 để đạt ≥ 4.5:1 trên `background`/`surface` tối).

Ký hiệu thêm so với `web-screens.md`: `▍` con trỏ đang viết, `[1]` chip trích dẫn, `◉` nút micro, `■` nút dừng, `⟲` thử lại.

---

## 1. Nguyên tắc riêng cho AI

| Mục | Quy tắc |
|---|---|
| Ẩn dụ | **Sổ ghi chép**, không phải Messenger (skill mục 8). Câu hỏi của người dùng là một **dòng đề mục** (chữ đậm 16px, vạch trái 2px `primary`), câu trả lời là **khối văn bản trên giấy** (`bg-surface`, viền `border`, `rounded-card`, rộng đầy cột đọc ≤ 70ch), không bong bóng hai phía, không avatar robot, không emoji. |
| Danh tính | Tiêu đề khối trả lời: nhãn nhỏ `text-xs muted` "Trợ giảng · Gợi ý" (tên chế độ) + giờ. Không dùng từ "AI thông minh", "siêu trợ lý". |
| Nhãn cục bộ | `LocalBadge`: chữ 12px `muted` + icon Phosphor `HardDrives` 16px: **"Chạy trên máy · không gửi dữ liệu ra ngoài"** — đặt ở đầu trang trợ giảng (cạnh tiêu đề) và trong footer ô nhập trên mobile. Không tô nền màu, không nhấp nháy. |
| Chế độ | `ModeSwitch` dạng **segmented control** 3 mục: *Gợi ý* · *Giải thích từng bước* · *Trả lời nhanh*. Mục chọn: nền `primary-soft`, chữ `primary`, viền `primary`; còn lại viền `border`. Dưới control một dòng `text-xs muted` mô tả chế độ ("Mình sẽ gợi ý từng bước, không đưa đáp án ngay."). Học viên mặc định *Gợi ý*, gia sư *Giải thích*. |
| Streaming | Chữ đổ vào khối trả lời theo `delta` (gộp theo khung hình, không giật), cuối dòng có `▍` nhấp nháy **chỉ opacity** (tắt khi `prefers-reduced-motion`). Trước token đầu: skeleton 3 dòng trong khối + chữ "Đang đọc tài liệu…" (nếu có RAG) rồi "Đang soạn câu trả lời…". Nút gửi biến thành `(■ Dừng)`. |
| Trích dẫn | Chip `[1]` cao 20px, chữ 12px `tabular-nums`, nền `primary-soft`, chữ `primary`, `rounded-control`; focus ring như nút. Bấm ⇒ **panel nguồn** (web 1440: cột phải; 390/mobile: bottom sheet) hiện: tên tài liệu (serif 16px), "Trang 3" / "Mục 4", đoạn trích (văn bản thuần, đoạn khớp không tô màu giả), `(Mở tài liệu)`. Cuối khối trả lời: dòng "Nguồn: [1] dao-ham-co-ban.pdf · tr. 3, [2] …". Câu không dựa trên tài liệu: nhãn viền `warning` "Không dựa trên tài liệu" ở đầu khối. |
| Markdown | Chỉ đoạn, danh sách, **đậm**, `code` (`bg-muted` nhẹ, font mono hệ thống), khối code cuộn ngang. Công thức hiện nguyên văn. Không ảnh, không link tự động trừ `http/https` đã kiểm. |
| Hành động khối | Hàng nút icon 36px (web) / 48dp (mobile) dưới khối, `muted`, có `aria-label`: Sao chép · Tạo flashcard từ câu này · Hỏi tiếp. Không thumbs up/down (chưa có backend). |
| Lỗi trong khối | Dừng giữa chừng: phần đã có giữ nguyên + dòng `muted` "Đã dừng." · Timeout/lỗi: viền `danger` ở khối, câu "Trợ giảng phản hồi quá lâu. (⟲ Thử lại)" · Kiểm duyệt: khối thay bằng câu mẫu, nhãn `muted` "Nội dung đã được lọc". |
| AI tắt | `AiUnavailableBanner` dải mảnh dưới header trang, nền `bg-surface` viền trái 2px `warning`, icon `PlugsConnected`: "Trợ giảng đang tạm nghỉ — máy chạy mô hình chưa bật. Bạn vẫn xem được lịch sử và tải tài liệu lên." + `(Kiểm tra lại)`. Ô nhập khoá (placeholder đổi), micro khoá có tooltip lý do. |
| Hạn mức | `QuotaMeter` chữ `text-xs muted tabular-nums` cạnh ô nhập: "Còn 72/80 câu hỏi hôm nay". ≤ 10%: chữ `warning`. Hết: ô nhập khoá + "Bạn đã dùng hết lượt hôm nay, lượt mới lúc 00:00." |
| Highlight | `highlight` (cam) tối đa 1 chỗ trên màn AI: chấm "đang ghi âm". Sao đánh giá ở gợi ý gia sư là chỗ thứ 2 (theo thẻ gia sư sẵn có). |

---

## 2. Web

### 2.1 Trợ giảng `/tro-giang/:conversationId` (AppShell)
```
1440
┌───────────┬───────────────────────────┬──────────────────────────────────────────────┬──────────────────────┐
│ sidebar   │ Trợ giảng (serif 28)      │ Đạo hàm cơ bản · Toán 11      ‹Buổi T4 12/11 ▾›  ⋯ │ NGUỒN (panel 320px,  │
│ 248px     │ ⓘ Chạy trên máy · không   │ ─────────────────────────────────────────────  │ chỉ khi mở [n])      │
│ ▸ Trợ     │   gửi dữ liệu ra ngoài    │ ┃ Tại sao đạo hàm của x² là 2x?                │                      │
│   giảng AI│ [+ Cuộc trò chuyện mới]   │   ┌─────────────────────────────────────────┐ │ dao-ham-co-ban.pdf   │
│           │ {⌕ Tìm}                   │   │ Trợ giảng · Gợi ý              19:02    │ │ Trang 3              │
│           │ HÔM NAY                   │   │ Thử bắt đầu từ định nghĩa đạo hàm [1]:  │ │ ──────────────────── │
│           │ ▸ Đạo hàm cơ bản   (chọn: │   │ - Viết f(x+h) − f(x) với f(x)=x²…       │ │ "Đạo hàm của hàm số  │
│           │   nền primary-soft)       │   │ - Bạn rút gọn được biểu thức nào?▍      │ │  f tại x là giới hạn │
│           │   Thì HTHT                │   │                                         │ │  của tỉ số …"        │
│           │ TUẦN TRƯỚC                │   │ Nguồn: [1] dao-ham-co-ban.pdf · tr. 3   │ │                      │
│           │   Nguyên tử               │   └─────────────────────────────────────────┘ │ (Mở tài liệu)        │
│           │                           │   ⧉  ✎ Tạo flashcard  ↳ Hỏi tiếp            │                  ✕   │
│           │ Tài liệu của tôi →        │                                              │                      │
│           │ Ôn tập →  Kế hoạch học →  │ ┌──────────────────────────────────────────┐ │                      │
│           │ 300px                     │ │ [Gợi ý | Giải thích từng bước | Trả lời nhanh] │                      │
│           │                           │ │ Mình sẽ gợi ý từng bước, không đưa đáp án ngay.│                      │
│           │                           │ │ {Hỏi về bài học…                          }│ │                      │
│           │                           │ │ ▤ 2 tài liệu   ◉     Còn 72/80   [Gửi]/(■ Dừng)│                      │
│           │                           │ └──────────────────────────────────────────┘ │                      │
└───────────┴───────────────────────────┴──────────────────────────────────────────────┴──────────────────────┘
```
- Cột danh sách hội thoại 300px (`bg-surface`, viền phải), nhóm theo ngày (`text-xs` chữ hoa `muted`). Mục: tiêu đề 1 dòng cắt, dưới là môn/booking `text-xs muted`. Menu `⋯`: Đổi tên · Xoá (AlertDialog).
- Thanh đầu thread: tiêu đề hội thoại (serif 18), chip ngữ cảnh môn, select gắn buổi học (`‹Buổi T4 12/11 ▾›` — chỉ booking của mình). `▤ 2 tài liệu` mở popover chọn tài liệu dùng làm nguồn (checkbox, trạng thái Ready).
- Ô nhập dính đáy cột giữa, `rounded-card`, Enter gửi / Shift+Enter xuống dòng, tối đa 2000 ký tự (đếm khi > 1800). Một nút chính duy nhất (Gửi ↔ Dừng).
- Panel nguồn đẩy cột giữa hẹp lại (không phủ). Đóng bằng ✕/Esc, focus trở về chip.
- Rỗng (hội thoại mới): minh hoạ nét `primary` (sổ + bút, ≤ 160px) + "Hỏi bất cứ điều gì về bài học. Tải tài liệu lên để mình trả lời có nguồn." + `(Tải tài liệu)` + 3 câu gợi ý dạng nút viền theo môn của booking gần nhất (không bịa môn khi chưa có booking ⇒ câu chung).
- Skeleton: cột danh sách 6 dòng ░, thread 2 cặp đề mục + khối.
- Lỗi tải: `ErrorState` trong cột giữa.
- Danh sách thread `role="log"`, khối đang stream `aria-busy="true"`; chỉ thông báo `aria-live="polite"` **một lần** khi xong ("Đã trả lời") — không đọc từng token.

```
390
┌──────────────────────────────┐
│ ←  Đạo hàm cơ bản        ⋯   │  56px; ← về danh sách
│ Toán 11 · Buổi T4 12/11       │  text-xs muted
├──────────────────────────────┤
│ ┃ Tại sao đạo hàm của x²…     │
│ ┌──────────────────────────┐ │
│ │ Trợ giảng · Gợi ý  19:02 │ │
│ │ Thử bắt đầu từ định nghĩa│ │
│ │ đạo hàm [1]: …▍          │ │
│ └──────────────────────────┘ │
├──────────────────────────────┤
│ [Gợi ý|Giải thích|Nhanh]      │  segmented cuộn ngang nếu chữ 1.3×
│ {Hỏi về bài học…           }  │
│ ▤  ◉   Còn 72/80     [Gửi]    │  dính đáy, safe-area; ẩn thanh dưới AppShell
└──────────────────────────────┘
 Danh sách hội thoại là màn riêng /tro-giang. Panel nguồn = bottom sheet 70% chiều cao.
```

### 2.2 Ghi âm câu hỏi (trong ô nhập)
```
Nghỉ:     ◉ (micro, nút icon 40px, aria-label "Hỏi bằng giọng nói")
Xin quyền: popover nhỏ trước khi trình duyệt hỏi: "Mình cần micro để nghe câu hỏi. Âm thanh chỉ xử lý trên máy chủ của bạn và không được lưu." [Cho phép] (Để sau)
Đang ghi: ┌──────────────────────────────────────────────────────────┐
          │ ● 00:12 / 01:00   ▁▃▅▂▆▃▁ (mức âm lượng, màu primary)  (Huỷ) [Xong] │
          └──────────────────────────────────────────────────────────┘
          (● chấm highlight nhấp nháy opacity; thay chỗ ô nhập; Esc = Huỷ)
Đang chuyển: ô nhập hiện skeleton 1 dòng + "Đang chuyển giọng nói thành chữ…"
Xong:     chữ điền vào ô nhập, con trỏ cuối, dòng muted "Kiểm tra lại chữ trước khi gửi." — KHÔNG tự gửi.
Lỗi:      quyền bị chặn ⇒ "Trình duyệt đang chặn micro. Bật lại trong biểu tượng ổ khoá trên thanh địa chỉ." ·
          STT tắt ⇒ micro khoá, tooltip "Nhận giọng nói chưa bật trên máy chủ".
Tự dừng ở 60 s.
```

### 2.3 Tài liệu `/tro-giang/tai-lieu` (+ dùng lại trong tab booking)
```
1440
 Tài liệu học (serif 28)                                     [Tải tài liệu lên]
 Tài liệu dùng để trợ giảng trả lời có nguồn. PDF, DOCX hoặc ghi chú · tối đa 10 MB · đã dùng 12/100 MB
 ‹Tất cả | Của tôi | Theo buổi học ▾›                         (+ Ghi chú mới)
 ┌──────────────────────────────────────────────────────────────────────────────┐
 │ ▤ dao-ham-co-ban.pdf        Buổi T4 12/11 · Toán 11   8 trang · 14 đoạn   ● Sẵn sàng   ⋯ │
 │ ▤ nguyen-tu-hoa-10.docx     Của tôi                    —                  ◌ Đang xử lý │
 │ ▤ bai-tap-scan.pdf          Của tôi                    —      ● Không đọc được chữ (?)  ⋯ │
 └──────────────────────────────────────────────────────────────────────────────┘
 Vùng kéo-thả khi kéo tệp vào trang: viền đứt nét primary, nền primary-soft, "Thả tệp để tải lên".
```
- Trạng thái dùng `StatusBadge`: Sẵn sàng (`success`), Đang xử lý/Chờ (`warning`, chấm có hoạt ảnh opacity), Lỗi (`danger`) kèm `(?)` tooltip nguyên nhân dễ hiểu ("Tệp là ảnh chụp, chưa có chữ để đọc — hãy dùng PDF có chữ hoặc gõ ghi chú").
- Dialog tải lên: chọn tệp, tiêu đề (mặc định tên tệp), gắn buổi học (tuỳ chọn; nói rõ "Gia sư và học viên của buổi này đều xem được"), thanh tiến trình tải.
- Ghi chú mới: sheet phải (web) với `{Tiêu đề}` + textarea 20 000 ký tự, đếm ký tự.
- `⋯`: Xem · Tải về · Xoá (AlertDialog "Xoá tài liệu cũng xoá nguồn của các câu trả lời cũ").
- 390: danh sách thẻ xếp chồng (tên + badge dòng 1, buổi học + số trang dòng 2), nút tải lên full-width đầu trang.
- Rỗng: minh hoạ chồng sách nét `primary` + "Chưa có tài liệu nào." + `[Tải tài liệu lên]`.

### 2.4 Ôn tập — quiz `/tro-giang/on-tap/:id`
```
1440 (cột đọc max-w-2xl, căn trái trong vùng nội dung)
 ← Ôn tập
 Quiz · Đạo hàm cơ bản (serif 28)                 Câu 3/8   ━━━━━━━░░░░░ (thanh mảnh primary)
 Tạo từ: dao-ham-co-ban.pdf · Gia sư Lan chia sẻ (nếu có)
 ┌──────────────────────────────────────────────────────────────┐
 │ Đạo hàm của f(x) = 3x² + 2x là?                                │  serif 22
 │ ○ A  6x + 2                                                    │  mỗi lựa chọn: hàng 56px, viền border,
 │ ● B  3x + 2        (đang chọn: viền primary, nền primary-soft) │  rounded-control; phím 1–4/A–D chọn
 │ ○ C  6x                                                        │
 │ ○ D  x³ + x²                                                   │
 └──────────────────────────────────────────────────────────────┘
 (← Câu trước)                                          [Câu tiếp]   (câu cuối: [Nộp bài])
```
- Chấm **sau khi nộp** (server), không lộ đúng/sai từng câu trước đó (tránh dò đáp án quiz được chia sẻ). Quiz tự tạo có tuỳ chọn "Xem đáp án ngay" (switch).
- Kết quả: `6/8 câu đúng` (serif 36 `tabular-nums`, không màu mè, không confetti) + danh sách câu: biểu tượng đúng (`success`, chữ "Đúng") / sai (`danger`, chữ "Sai") — luôn kèm chữ, không chỉ màu; đáp án đúng, giải thích, trích dẫn `[1]`. Hành động: `[Làm lại]` `(Tạo flashcard từ câu sai)`.
- Tạo quiz (dialog từ trang Ôn tập/tài liệu/booking): nguồn (tài liệu/buổi), chủ đề tuỳ chọn, số câu 5–10, độ khó (Dễ/Vừa/Khó). Đang tạo: skeleton đúng hình câu hỏi + "Đang soạn 8 câu hỏi… (thường mất 20–60 giây)" + `(Huỷ)`.
- 390: lựa chọn full-width; thanh nút dính đáy.

### 2.5 Flashcard
```
1440
 Flashcard · Thì hiện tại hoàn thành                       Thẻ 4/12      (⟲ Xáo)  (Chế độ danh sách)
          ┌──────────────────────────────────────────────┐
          │                                              │   thẻ 560×340, bg-surface, viền border,
          │        Dấu hiệu nhận biết thì HTHT?           │   rounded-card, chữ serif 22 căn giữa
          │                                              │   (ngoại lệ căn giữa: nội dung thẻ)
          │                      Mặt trước · nhấn để lật │   text-xs muted góc dưới
          └──────────────────────────────────────────────┘
      (← Trước)        (Chưa nhớ)   [Đã nhớ]        (Sau →)
 Đã nhớ 3 · Chưa nhớ 1 · Còn 8      (tabular-nums, muted)
```
- Lật: `rotateY` 200ms `ease-standard` (chỉ transform); `prefers-reduced-motion` ⇒ đổi mặt bằng crossfade opacity 150ms. Mặt sau: nền `primary-soft` nhẹ để phân biệt, chữ sans 16 trái, trích dẫn `[1]` cuối.
- Phím: Space/Enter lật, ←/→ chuyển, 1 = Chưa nhớ, 2 = Đã nhớ. Thẻ là `button` có `aria-pressed`/nhãn "Mặt trước: …, nhấn để xem mặt sau".
- Trạng thái nhớ lưu cục bộ (localStorage, theo id bộ thẻ) — không cần API ở GĐ7.
- Chế độ danh sách: bảng 2 cột mặt trước/mặt sau để in/xem nhanh.
- 390: thẻ full-width tỉ lệ 4:3, vuốt trái/phải chuyển thẻ, chạm lật; nút Đã nhớ/Chưa nhớ dính đáy.

### 2.6 Tóm tắt buổi học — tab "Tài liệu & trợ giảng" trong `/bookings/:id`
```
 [Tổng quan | Buổi học | Tài liệu & trợ giảng]
 TÓM TẮT BUỔI T4 12/11                                 ‹Buổi T4 12/11 ▾›  (Tạo lại)
 ┌─────────────────────────────────────────────────────────────┐
 │ Ý chính                                                      │ serif 18
 │ 1. Đạo hàm là tốc độ thay đổi tức thời… [1]                  │
 │ 2. …                                                         │
 │ Thuật ngữ   đạo hàm — …   ·   tiếp tuyến — …                 │ dạng danh sách định nghĩa
 │ Bài tập về nhà                                               │
 │ ☐ Làm bài 2, 4 trang 12 [2]                                  │
 │ Tạo bởi trợ giảng từ 2 tài liệu + bảng trắng · 12/11 21:05   │ text-xs muted
 │ (Chia sẻ với học viên)   ← chỉ gia sư; đã chia sẻ ⇒ nhãn "Đã chia sẻ" │
 └─────────────────────────────────────────────────────────────┘
 TÀI LIỆU CỦA BUỔI  (danh sách §2.3 rút gọn)            (Tải lên)
 [Hỏi trợ giảng về buổi này]   (Tạo quiz)  (Tạo flashcard)
```
- Chưa có tóm tắt: dòng mô tả + `[Tạo tóm tắt]` (khoá nếu buổi chưa có tài liệu/ghi chú/bảng trắng — giải thích lý do).

### 2.7 Kế hoạch học tập `/tro-giang/ke-hoach`
```
 Kế hoạch học tập (serif 28)
 {Mục tiêu: "Thi giữa kỳ Toán 11 được 8 điểm"}  ‹Môn ▾›  ‹4 tuần ▾›  ‹6 giờ/tuần ▾›   [Lập kế hoạch]
 TUẦN 1 · Ôn định nghĩa và quy tắc đạo hàm                 3 giờ 30
   ☐ Đọc lại tài liệu buổi T4 (45 phút) · Đọc
   ☐ Làm 10 bài quy tắc cơ bản (60 phút) · Luyện tập
   ☐ Buổi học với cô Lan T4 19:00 · Buổi học        ← lấy từ lịch thật, nhãn primary
 TUẦN 2 · …
 Mẹo: …                                                          (Lưu)  (Tạo lại)
```
- Dòng thời gian dọc, mỗi tuần là một khối viền trái 2px `border` (tuần hiện tại `primary`). Checkbox chỉ lưu cục bộ ở GĐ7.

### 2.8 Gợi ý gia sư `/tim-gia-su/goi-y` (từ trang Tìm gia sư: liên kết "Mô tả nhu cầu để được gợi ý")
```
1440
 Tìm gia sư theo mô tả (serif 28)                                  ⓘ Chạy trên máy
 ┌──────────────────────────────────────────────────────────────────────────┐
 │ {Con mình lớp 10, yếu hình học, muốn học online buổi tối, dưới 200.000 ₫/giờ}│ textarea 3 dòng, 500 ký tự
 │                                                         [Gợi ý gia sư]    │
 └──────────────────────────────────────────────────────────────────────────┘
 Mình hiểu là:  (Toán ✕) (Lớp 10 ✕) (Online ✕) (≤ 200.000 ₫ ✕)    ← chip bộ lọc trích được, bỏ được ⇒ chạy lại
 ┌────────────────────────────┐ ┌────────────────────────────┐   thẻ gia sư sẵn có (TutorCard)
 │ TutorCard                   │ │ TutorCard                   │   + dòng "Phù hợp vì: dạy Toán lớp 10 ·
 │ Phù hợp vì: …               │ │ …                           │     dạy online · trong ngân sách"
 └────────────────────────────┘ └────────────────────────────┘   (text-sm, icon Check muted, không highlight)
 Không thấy ưng? (Dùng bộ lọc chi tiết)
```
- AI tắt ⇒ banner + nút chuyển sang `/tim-gia-su` với bộ lọc thường. Không có kết quả ⇒ rỗng + `(Bỏ bớt điều kiện)`.

### 2.9 Ngăn kéo trợ giảng trong phòng học `/phong-hoc/:sessionId`
```
 Thanh trên phòng học thêm nút (✎ Trợ giảng). Mở ⇒ ngăn kéo phải 360px thay cột video
 (video thu thành ô nổi 200×112 góc dưới trái bảng trắng).
 ┌ Trợ giảng · Buổi này ──────────── ✕ ┐
 │ Gợi ý (cố định chế độ, có thể đổi)   │
 │ thread rút gọn như §2.1              │
 │ {Hỏi nhanh…}  ◉  [Gửi]               │
 └──────────────────────────────────────┘
 390: bottom sheet 60%. Gửi câu hỏi không chia sẻ cho đối phương (ghi rõ dòng muted "Chỉ bạn thấy").
```

### 2.10 Admin `/quan-tri/tro-giang`
Lưới thẻ số liệu như admin tài chính: Trạng thái (● Sẵn sàng/Tạm nghỉ + tên model) · Yêu cầu hôm nay · TTFT p50/p95 (ms, `tabular-nums`) · Bị chặn/kiểm duyệt · Tài liệu theo trạng thái. Câu cố định dưới tiêu đề: "Quản trị không xem được nội dung hội thoại của người dùng."

---

## 3. Mobile (Flutter, 390×844)

Bản gọn của web; dùng `AppColors`/`AppTypography` sẵn có, chạm ≥ 48 dp, `Semantics` cho nút icon, chữ 1.3× không vỡ.

```
Danh sách /tro-giang                 Thread /tro-giang/:id                 Sheet nguồn [1]
┌──────────────────────────┐         ┌──────────────────────────┐          ┌──────────────────────────┐
│ Trợ giảng           (+)  │         │ ← Đạo hàm cơ bản      ⋯  │          │ ───                      │
│ Chạy trên máy · không gửi│         │   Toán 11 · Buổi T4      │          │ dao-ham-co-ban.pdf       │
│ dữ liệu ra ngoài (muted) │         ├──────────────────────────┤          │ Trang 3                  │
│ ┌──────────────────────┐ │         │ ┃ Tại sao đạo hàm x²…    │          │ "Đạo hàm của hàm số f…"  │
│ │ Đạo hàm cơ bản       │ │         │ ┌──────────────────────┐ │          │                          │
│ │ Toán 11 · 19:02      │ │         │ │Trợ giảng · Gợi ý     │ │          │ (Mở tài liệu)            │
│ └──────────────────────┘ │         │ │Thử từ định nghĩa [1]▍│ │          └──────────────────────────┘
│ ┌──────────────────────┐ │         │ └──────────────────────┘ │
│ │ Thì HTHT             │ │         ├──────────────────────────┤
│ └──────────────────────┘ │         │ (Gợi ý)(Giải thích)(Nhanh)│  ChoiceChip hàng cuộn ngang
│ Tài liệu · Ôn tập · Gợi ý│         │ {Hỏi về bài học…       } │
│ gia sư  (3 lối vào dạng  │         │ ▤  ◉  72/80      [Gửi]   │  dính đáy + safe area
│ ListTile, không icon ô)  │         └──────────────────────────┘
└──────────────────────────┘
```
- **Lối vào:** thẻ ở Khám phá (thay "sắp ra mắt") "Trợ giảng AI · Hỏi bài, ôn tập từ tài liệu buổi học" + `(Mở trợ giảng)`; chi tiết booking: nút viền "Hỏi trợ giảng về buổi này"; `/tro-giang` yêu cầu đăng nhập. Không thêm tab thứ 6.
- **Ghi âm:** nhấn `◉` ⇒ (lần đầu) dialog giải thích quyền ⇒ hệ thống xin quyền ⇒ bottom sheet ghi âm: đồng hồ `00:12 / 01:00` serif 28 `tabular-nums`, sóng âm 5 thanh màu `primary`, chấm `accent` đang ghi, `(Huỷ)` `[Xong]`; từ chối vĩnh viễn ⇒ "Mở cài đặt" (mẫu M10). Kết quả điền vào ô nhập, không tự gửi. Haptic nhẹ khi bắt đầu/dừng.
- **Quiz:** một câu một màn, lựa chọn là thẻ 56 dp; thanh tiến độ mảnh dưới AppBar; nút dính đáy.
- **Flashcard:** `PageView` vuốt ngang, chạm lật (`AnimatedSwitcher` + `Transform` rotateY 200ms; `MediaQuery.disableAnimations` ⇒ crossfade), nút Chưa nhớ/Đã nhớ dính đáy.
- **Tài liệu:** danh sách thẻ + `FilledButton` "Tải tài liệu lên" (trình chọn tệp hệ thống, lọc pdf/docx/md/txt); trạng thái `StatusBadge`.
- **Gợi ý gia sư:** textarea + chip bộ lọc trích được + danh sách `TutorCard` có dòng "Phù hợp vì…".
- **AI tắt / hết hạn mức:** `MaterialBanner`-like (dùng widget riêng theo token, không màu Material mặc định) dưới AppBar.
- **Vòng đời:** rời màn hoặc app `paused` khi đang stream ⇒ huỷ request, khối hiện "Đã dừng." + `(⟲ Tiếp tục hỏi)`.

---

## 4. Checklist soi riêng cho AI (bổ sung `web-screens.md` §5)
1. Không có bong bóng chat hai phía, không avatar robot/emoji, không gradient "AI".
2. `LocalBadge` hiện ở trang trợ giảng (web) và màn danh sách/ô nhập (mobile).
3. Chip `[n]` đạt tương phản ≥ 4.5:1 cả sáng/tối (`primary` trên `primary-soft`; tối `#3FB59A` trên `#183A33`), focus ring nhìn thấy, bấm được bằng bàn phím.
4. Khi đang stream: chỉ một nút chính (Dừng); trình đọc màn hình không đọc từng token.
5. Flashcard/quiz đúng/sai luôn có chữ, không chỉ màu; `prefers-reduced-motion` tắt xoay.
6. Ô nhập dính đáy không che câu trả lời cuối (padding-bottom), 360px không tràn ngang, chữ 1.3× mobile không vỡ segmented control.
7. Trạng thái: rỗng, skeleton, lỗi, AI tắt, hết hạn mức, kiểm duyệt — chụp ít nhất màn 2.1 và 2.3.
