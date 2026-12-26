# Thiết kế màn hình web — Giai đoạn 5

Bổ sung cho `docs/design/HE-THONG-THIET-KE.md` (nguồn sự thật về token, chữ, CẤM). Tài liệu này chỉ quy định **bố cục**: khung trang, điều hướng theo vai trò, mẫu bảng dữ liệu, form nhiều bước, chat, phòng học và wireframe từng màn hình chính. Mọi màu/cỡ/bo góc dưới đây là **tên token** trong `web/src/styles/tokens.css` (tiện ích Tailwind: `bg-background`, `bg-surface`, `text-muted-foreground`, `border-border`, `bg-primary`, `bg-primary-soft`, `text-highlight`, `rounded-control` 8px, `rounded-card` 12px, `rounded-avatar` 16px, `shadow-soft`). Không thêm token mới nếu không cập nhật tệp đó.

Ký hiệu wireframe: `[Nút]` nút chính (`bg-primary`), `(Nút)` nút phụ/viền, `{…}` input, `‹…›` select, `▢` ô lịch trống (viền đứt nét), `▣` ô đã chọn (`bg-primary`), `░` skeleton, `★` sao màu `highlight`.

---

## 1. Quy tắc bố cục chung

| Mục | Quy tắc |
|---|---|
| Điểm ngắt | Mobile-first. `sm` 640, `md` 768 (sidebar xuất hiện), `lg` 1024, `xl` 1280. Kiểm ở 360, 390, 768, 1440. |
| Độ rộng nội dung | Trang công khai `max-w-6xl` (1152px) căn giữa, lề `px-4 sm:px-6 lg:px-8`. Trang ứng dụng: vùng nội dung `max-w-5xl` bên phải sidebar; bảng admin được tràn tới `max-w-7xl`. Văn bản dài ≤ 70ch. |
| Nhịp dọc | Giữa các khối lớn trang công khai ≥ 64px (`py-16`, desktop `py-24`); trong trang ứng dụng 32px giữa section, 16–24px trong thẻ. |
| Tiêu đề trang | `PageHeader`: tiêu đề serif `text-2xl` (desktop `text-3xl`) căn trái, mô tả phụ `text-muted-foreground`, hành động chính bên phải (mobile: xuống dòng dưới tiêu đề, chiếm hết chiều rộng). Breadcrumb chỉ ở trang chi tiết sâu ≥ 2 cấp. |
| Thẻ | `bg-surface border border-border rounded-card`, **không** bóng mặc định; `shadow-soft` chỉ cho phần nổi (popover, dropdown, thanh hành động dính). Không phóng to khi hover — chỉ đổi viền sang `primary`/nền `accent`. |
| Mật độ | Trang công khai thoáng, bất đối xứng (7/5). Dashboard/admin lưới chặt 12 cột, khoảng cách 16/24. |
| Nút | Mỗi vùng tối đa **một** nút chính. Hành động phá huỷ dùng biến thể `danger` + `AlertDialog`. Cao tối thiểu 44px trên mobile. |
| Trạng thái | Skeleton đúng hình dạng (thẻ gia sư, dòng bảng, bong bóng chat). Rỗng: minh hoạ nét đơn sắc `primary` (≤ 160px) + 1 câu + 1 hành động, căn giữa (ngoại lệ duy nhất được căn giữa). Lỗi: khung viền `danger`, câu dễ hiểu + `(Thử lại)`. |
| Trạng thái nghiệp vụ | `StatusBadge` chữ + chấm màu, nền nhạt, không chỉ dựa vào màu: Chờ thanh toán (`warning`), Chờ xác nhận (`warning`), Đã xác nhận (`primary`), Hoàn thành (`success`), Đã huỷ/Từ chối/Hết hạn (`muted-foreground`), Khiếu nại (`danger`). Ví: Đang giữ (`warning`), Đã giải ngân (`success`), Hoàn tiền (`primary`). |
| Tiền / giờ | Tiền luôn qua `<Money>` (`tabular-nums`, căn phải trong bảng). Giờ qua `<DateTime>` (giờ VN, `<time dateTime=ISO>`). Ngày viết "T4, 12/11" ngắn, "Thứ Tư, 12 tháng 11, 2026" đầy đủ. |
| Điểm nhấn `highlight` | ≤ 2 chỗ/màn: sao đánh giá, nhãn "Mới", gạch eyebrow trang chủ, chấm thông báo chưa đọc. |
| Icon | Phosphor `regular` 20px cạnh chữ; không đặt icon trong ô vuông màu lặp lại cho mỗi mục. |
| Chuyển động | 150–250ms `ease-standard`, chỉ `opacity`/`transform`: sheet trượt, toast trượt, số dư đếm lên. Không fade-in khi cuộn. |

---

## 2. Bản đồ route và khung (layout)

| Khung | Dùng cho | Đường dẫn |
|---|---|---|
| `PublicLayout` (header ngang + footer) | Khách và người đã đăng nhập xem trang công khai | `/`, `/tim-gia-su`, `/gia-su/:id`, `/dang-nhap`, `/dang-ky`, `/quen-mat-khau`, `/confirm-email`, `/reset-password` |
| `AppShell` (sidebar theo vai trò) | Sau đăng nhập | Học viên: `/hoc-vien/lich-hoc`, `/bookings/:id`, `/dat-lich/:tutorId`, `/bookings/:id/thanh-toan`, `/payments/result`, `/vi`, `/tin-nhan(/:id)`, `/thong-bao`, `/tai-khoan` · Gia sư: `/gia-su-cua-toi`, `/gia-su-cua-toi/lich-day`, `/gia-su-cua-toi/ho-so`, `/gia-su-cua-toi/lich-ranh`, `/vi`, `/vi/rut-tien`, `/tin-nhan`, `/thong-bao` · Admin: `/quan-tri`, `/quan-tri/gia-su(/:id)`, `/quan-tri/nguoi-dung`, `/quan-tri/thanh-toan`, `/quan-tri/khieu-nai`, `/quan-tri/rut-tien`, `/quan-tri/tai-chinh` |
| `FullscreenLayout` (không shell, nền `background`) | Phòng học | `/phong-hoc/:sessionId` |
| Chỉ DEV | Duyệt hệ thống thiết kế | `/_design` |

### 2.1 Header công khai
```
┌──────────────────────────────────────────────────────────────────────────────┐
│ TutorPlatform (serif)     Tìm gia sư   Trở thành gia sư        ◐  (Đăng nhập) [Đăng ký] │
└──────────────────────────────────────────────────────────────────────────────┘
 border-b border-border, cao 64px, nền background (không trong suốt/blur).
 Đã đăng nhập: thay 2 nút bằng  (chuông)  [Avatar ▾]  → menu: Bảng của tôi, Tài khoản, Đổi vai trò, Đăng xuất.
 < 768px: Logo ……… ◐ ☰ → Sheet từ phải, mục xếp dọc 48px/mục, nút Đăng ký full-width cuối.
```

### 2.2 AppShell — sidebar theo vai trò
```
1440px
┌───────────────┬──────────────────────────────────────────────────────────────┐
│ TutorPlatform │  (thanh trên, cao 56px)    ⌕ (chỉ admin)      (chuông) 3   [Avatar ▾] │
│               ├──────────────────────────────────────────────────────────────┤
│ HỌC VIÊN      │                                                              │
│ ▸ Lịch học    │   PageHeader                                                  │
│   Tìm gia sư  │   ─────────────────────────────────────────                   │
│   Tin nhắn  2 │   nội dung (max-w-5xl)                                        │
│   Ví          │                                                              │
│   Thông báo   │                                                              │
│               │                                                              │
│ ───────────── │                                                              │
│ ◐ Giao diện   │                                                              │
│ Nguyễn Minh A │                                                              │
│ Học viên ⇄    │                                                              │
└───────────────┴──────────────────────────────────────────────────────────────┘
 Sidebar 248px, nền surface, viền phải 1px. Mục đang chọn: nền primary-soft, chữ primary,
 vạch trái 2px primary (không bo tròn cả khối). Nhãn nhóm 12px chữ hoa muted-foreground.
 Số chưa đọc: chữ 12px tabular-nums, không dùng huy hiệu đỏ tròn to.

390px
┌──────────────────────────────┐
│ ☰  Lịch học           (chuông) [A] │  thanh trên dính, 56px
├──────────────────────────────┤
│ nội dung                     │
│                              │
├──────────────────────────────┤
│  Lịch  Tìm  Tin nhắn  Ví  …  │  thanh dưới 64px (4 mục chính + "Thêm" mở sheet)
└──────────────────────────────┘
```
Mục menu theo vai trò:

| Học viên | Gia sư | Admin |
|---|---|---|
| Lịch học · Tìm gia sư · Tin nhắn · Ví · Thông báo | Tổng quan · Lịch dạy · Hồ sơ · Lịch rảnh · Tin nhắn · Ví & rút tiền · Thông báo | Tổng quan · Duyệt gia sư · Người dùng · Thanh toán · Khiếu nại · Rút tiền · Tài chính |

Người có cả vai trò Học viên + Gia sư: dòng "Học viên ⇄" ở chân sidebar mở menu đổi vai trò; đổi vai trò ⇒ về trang chủ của vai trò đó. Admin không có thanh dưới trên mobile (dùng ☰), vì nhiều mục.

---

## 3. Mẫu dùng chung

### 3.1 Bảng dữ liệu (`DataTable`)
```
 Thanh công cụ:  {⌕ Tìm theo tên, email}  ‹Trạng thái: Tất cả›  ‹Vai trò›        (Xuất CSV — backlog)
┌──────────────────────────┬──────────────┬────────────┬──────────────┬──────────┐
│ Người dùng               │ Vai trò      │ Ngày tạo   │ Trạng thái   │          │
├──────────────────────────┼──────────────┼────────────┼──────────────┼──────────┤
│ Trần Gia Bảo             │ Học viên     │ 04/11/2026 │ ● Hoạt động  │   ⋯      │
│ giabao.tran@…            │              │            │              │          │
└──────────────────────────┴──────────────┴────────────┴──────────────┴──────────┘
 Hiển thị 1–20 trên 57                                   ‹ Trước  1 2 3 … 6  Sau ›
```
- Đầu bảng `text-xs` chữ hoa `muted-foreground`, dòng cao 56px, viền dưới 1px, hover nền `muted`. Không kẻ sọc ngựa vằn.
- Cột tiền/số căn phải `tabular-nums`; cột hành động cuối là menu `⋯` (DropdownMenu) — hành động chính của dòng có thể là nút `ghost` hiển thị thẳng.
- Bấm cả dòng mở chi tiết (khi có), nhưng phần tử tương tác bên trong không lan sự kiện; dòng có `tabIndex` + Enter.
- **< 768px**: mỗi dòng thành thẻ: dòng 1 tên (đậm) + StatusBadge bên phải; dòng 2 thông tin phụ `text-sm muted-foreground`; tiền căn phải dòng 3; `⋯` góc phải trên.
- Bộ lọc ghi vào URL; trên mobile gom vào nút `(Bộ lọc · 2)` mở Sheet dưới.
- Trạng thái: skeleton 6 dòng; rỗng "Không có kết quả khớp bộ lọc" + `(Xoá bộ lọc)`; lỗi trong vùng bảng (giữ thanh công cụ).

### 3.2 Form nhiều bước (`Stepper`)
```
 ① Môn học ─────── ② Thời gian ─────── ③ Xem lại & thanh toán
 (bước xong: số trong vòng primary-soft + chữ thường; bước hiện tại: chữ đậm + gạch dưới primary;
  bước sau: muted-foreground)
┌───────────────────────────────────────────────┬──────────────────────────────┐
│ nội dung bước (col-span-8)                    │ Tóm tắt dính (col-span-4)     │
│                                               │ ảnh + tên gia sư             │
│                                               │ Toán · Lớp 10 · Online       │
│                                               │ T4 12/11 · 19:00–20:30       │
│                                               │ ───────────────────          │
│                                               │ 1,5 giờ × 250.000 ₫          │
│                                               │ Tổng            375.000 ₫    │
├───────────────────────────────────────────────┴──────────────────────────────┤
│ (Quay lại)                                                       [Tiếp tục] │
└──────────────────────────────────────────────────────────────────────────────┘
```
- Mỗi bước là một `<form>` riêng (react-hook-form), "Tiếp tục" chỉ validate bước hiện tại; trạng thái wizard giữ trong URL (`?buoc=2`) + state, quay lại không mất dữ liệu.
- Mobile: stepper rút gọn "Bước 2/3 · Thời gian"; tóm tắt thành thanh dính đáy (tổng tiền + nút), bấm mở Sheet chi tiết.
- Lỗi field hiện dưới input (`text-sm text-danger`, `aria-describedby`); lỗi chung của bước hiện ở đầu form (`role="alert"`), focus chuyển tới lỗi đầu tiên.

### 3.3 Dialog / Sheet
Dialog rộng 480px (form ngắn: từ chối, đánh giá, huỷ), 640px (xem bằng cấp). Mobile < 640px: Dialog thành Sheet từ dưới, có tay nắm. Tiêu đề serif `text-xl`, hành động phải-dưới: `(Huỷ)` `[Xác nhận]`.

### 3.4 Toast
Sonner góc dưới-phải (mobile: trên, dưới thanh trên). Thành công viền trái `success`; lỗi viền trái `danger`; `aria-live="polite"`. Thông báo realtime mới cũng hiện toast ngắn có nút "Xem".

---

## 4. Wireframe màn hình chính

### 4.1 Trang chủ `/`
```
1440
┌──────────────────────────────────────────────────────────────────────────────┐
│ header                                                                       │
├──────────────────────────────────────┬───────────────────────────────────────┤
│ ── Nền tảng gia sư trực tuyến        │  ┌─────────────────────────────┐      │
│                                      │  │ ảnh thật: bàn học, sách,    │      │
│ Học cùng gia sư thật,                │  │ ánh sáng ấm (rounded-card)  │      │
│ ôn bài cùng trợ giảng AI trên máy.   │  └─────────────────────────────┘      │
│ (serif text-4xl)                     │     ┌────────────────────┐ lệch nhịp  │
│                                      │     │ thẻ gia sư thật #1  │ (overlap   │
│ ┌──────────────────────────────────┐ │     │ từ API, nhỏ        │  -mt-16)   │
│ │ ‹Môn học ▾›  ‹Cấp học ▾›  [Tìm]  │ │     └────────────────────┘            │
│ └──────────────────────────────────┘ │                                       │
│ Phổ biến: Toán · IELTS · Vật lý      │                                       │
├──────────────────────────────────────┴───────────────────────────────────────┤
│ Gia sư được đánh giá cao (serif text-2xl, căn trái)          Xem tất cả →    │
│ [TutorCard] [TutorCard] [TutorCard] [TutorCard]   (4 cột lg, cuộn ngang mobile)│
├──────────────────────────────────────────────────────────────────────────────┤
│ Cách TutorPlatform giữ tiền của bạn     │ 1  Đặt lịch, trả học phí            │
│ (7/12, chữ)                             │ 2  Tiền được giữ, chưa tới gia sư  │
│                                         │ 3  Học xong 24 giờ mới giải ngân   │
│                                         │ (danh sách đánh số serif, không icon)│
├──────────────────────────────────────────────────────────────────────────────┤
│ Trợ giảng AI ngay trên máy — khối nền primary-soft, rounded-card, ảnh minh hoạ │
│ "sổ ghi chép" + nhãn nhỏ "Chạy trên máy · không gửi dữ liệu ra ngoài"         │
├──────────────────────────────────────────────────────────────────────────────┤
│ footer: 3 cột link nhỏ, muted-foreground                                     │
└──────────────────────────────────────────────────────────────────────────────┘
```
- Không số liệu bịa, không lưới 3 thẻ icon. Khối "giữ tiền" là danh sách đánh số, không phải thẻ.
- 390: một cột; ảnh hero đặt sau ô tìm kiếm, cao 220px; thẻ gia sư nổi bật cuộn ngang snap.

### 4.2 Tìm gia sư `/tim-gia-su`
```
1440
 Tìm gia sư (serif)                          {⌕ Tên gia sư, từ khoá…}   ‹Sắp xếp: Đánh giá cao ▾›
┌──────────────────┬───────────────────────────────────────────────────────────┐
│ BỘ LỌC (col 3)   │ 37 gia sư phù hợp        chip: Toán ✕   Online ✕  Xoá lọc │
│ Môn học ‹▾›      │ ┌───────────────────────────────────────────────────────┐ │
│ Cấp học ‹▾›      │ │ ┌──────┐ Nguyễn Thị Lan (serif text-xl)     250.000 ₫ │ │
│ Học phí/giờ      │ │ │ ảnh  │ (Toán) (Lớp 10–12)                   / giờ   │ │
│ {100.000}–{500.000}│ │ │ 96px │ ★ 4,8 · 23 đánh giá · 6 năm kinh nghiệm      │ │
│ Đánh giá ≥ ‹4★›  │ │ │r-avt │ Online & tại nhà · Hà Nội                    │ │
│ Hình thức        │ │ └──────┘ "Dạy chắc gốc, luyện đề thi vào 10…" (2 dòng)│ │
│ ○ Tất cả         │ │          Lịch rảnh: T2, T4, T7 tối      (Xem hồ sơ)   │ │
│ ○ Online         │ │ └─────────────────────────────────────────────────────┘ │
│ ○ Tại nhà        │ │ [TutorCard] …  (danh sách 1 cột — đọc như danh mục)     │
│ Khu vực {…}      │ │                                                         │
│ (sticky top-24)  │ │ ‹ Trước  1 2 3 4  Sau ›                                 │
└──────────────────┴───────────────────────────────────────────────────────────┘
390: thanh trên [⌕ ô tìm] + (Bộ lọc · 2) + ‹Sắp xếp›, bộ lọc trong Sheet dưới có [Xem 37 kết quả].
     TutorCard xếp dọc: ảnh 72px trái + tên/giá, chip môn dưới, nút "Xem hồ sơ" là cả thẻ.
```
- **TutorCard** là component chữ ký: danh sách 1 cột ngang (desktop) thay vì lưới thẻ vuông; giá căn phải `tabular-nums` cỡ `text-xl`, chữ "/ giờ" `muted-foreground`; chip môn viền 1px `rounded-control`; ★ duy nhất dùng `highlight`. Cả thẻ là link (`<a>` bao, tên là nhãn truy cập).
- Skeleton: 4 thẻ cùng hình dạng. Rỗng: minh hoạ kính lúp + "Chưa có gia sư khớp bộ lọc" + `(Xoá bộ lọc)`.

### 4.3 Hồ sơ gia sư `/gia-su/:id`
```
1440
┌──────────────────────────────────────────────────┬───────────────────────────┐
│ ┌────────┐  Nguyễn Thị Lan (serif text-3xl)      │ THẺ ĐẶT LỊCH (sticky)     │
│ │ ảnh    │  Gia sư Toán · Hà Nội                 │ 250.000 ₫ / giờ (text-2xl)│
│ │ 160px  │  ★ 4,8 (23 đánh giá) · 6 năm KN       │ Online & tại nhà          │
│ └────────┘  (Toán · Lớp 10) (Toán · Lớp 12)      │ [Đặt lịch học]            │
│                                                  │ (Nhắn tin hỏi trước)      │
│ Giới thiệu (serif text-xl)                       │ ───────────────           │
│ đoạn bio whitespace-pre-wrap, ≤ 70ch             │ Tiền được giữ tới khi buổi │
│                                                  │ học xong · huỷ trước 24h  │
│ Video giới thiệu  [iframe 16:9 rounded-card]     │ hoàn 100%                 │
│                                                  └───────────────────────────┘
│ Lịch rảnh trong tuần                                                         │
│      T2   T3   T4   T5   T6   T7   CN                                         │
│ Sáng  ·    ·    ·    ·    ·   ███   ·      (khối nền primary-soft = rảnh)     │
│ Chiều ·    ·    ·    ·    ·   ███  ███                                        │
│ Tối  ███   ·   ███   ·   ███   ·    ·      (mobile: danh sách theo ngày)      │
│                                                                              │
│ Đánh giá (23)                    ★★★★★ 4,8                                    │
│ ─ Minh Anh · 02/11/2026 ★★★★★ "Cô giảng dễ hiểu…"                            │
│ ─ …                                    (Xem thêm đánh giá)                    │
└──────────────────────────────────────────────────────────────────────────────┘
390: ảnh + tên + giá đầu trang; thẻ đặt lịch thành thanh dính đáy "250.000 ₫/giờ  [Đặt lịch]".
```

### 4.4 Đặt lịch `/dat-lich/:tutorId` — bước 2 (lưới tuần)
```
 ① Môn học ✓ ─── ② Thời gian ─── ③ Xem lại
 Thời lượng ‹1 giờ | 1,5 giờ | 2 giờ›  (segmented)   Lặp lại: ◻ Hằng tuần trong ‹4› tuần
 ‹  Tuần 10/11 – 16/11  ›                                   Giờ Việt Nam (GMT+7)
┌──────┬────────┬────────┬────────┬────────┬────────┬────────┬────────┐
│      │ T2 10  │ T3 11  │ T4 12  │ T5 13  │ T6 14  │ T7 15  │ CN 16  │
├──────┼────────┼────────┼────────┼────────┼────────┼────────┼────────┤
│ 18:00│  ▢     │        │  ▢     │        │  ▢     │        │        │
│ 18:30│  ▢     │        │  ▢     │        │  ░bận  │        │        │
│ 19:00│  ▢     │        │  ▣▣▣   │        │  ▢     │        │        │
│ 19:30│  ▢     │        │  ▣▣▣   │        │  ▢     │        │        │
│ 20:00│  ▢     │        │  ▣▣▣   │        │  ▢     │        │        │
└──────┴────────┴────────┴────────┴────────┴────────┴────────┴────────┘
 ▢ ô trống: viền 1px đứt nét border, hover viền primary.  ▣ khối đã chọn: bg-primary, chữ
 primary-foreground "19:00–20:30".  Bận: nền muted, chữ "Đã có lịch" text-xs, không bấm được.
 Ngoài lịch rảnh: trống trơn (không vẽ ô). Chỉ hiện dải giờ có ít nhất một khung rảnh.
 Bàn phím: lưới role="grid", mũi tên di chuyển, Enter chọn; mỗi ô aria-label "Thứ Tư 12/11, 19:00, trống".

390:
 ‹ T2 10 │ T3 11 │[T4 12]│ T5 13 │ T6 14 › (dải ngày cuộn ngang, ngày có khung rảnh có chấm)
 Tối
 (18:00) (18:30) [19:00] (19:30) (20:00)   ← nút giờ dạng chip, chọn = bg-primary
 ───────── thanh dính đáy: T4 12/11 · 19:00–20:30 · 375.000 ₫   [Tiếp tục]
```

### 4.5 Thanh toán `/bookings/:id/thanh-toan`
```
 Xác nhận & thanh toán (serif)                        Giữ chỗ còn 14:32 (tabular-nums, warning khi < 3 phút)
┌───────────────────────────────────────────────┬──────────────────────────────┐
│ Chọn cách thanh toán                          │ Tóm tắt (như 3.2)             │
│ ┌───────────────────────────────────────────┐ │                              │
│ │ ◉ VNPay — thẻ ATM, QR, ví điện tử         │ │ Tổng           375.000 ₫     │
│ │   Bạn sẽ được chuyển tới cổng VNPay.      │ │                              │
│ └───────────────────────────────────────────┘ │ Học phí được giữ trong ví     │
│ ┌───────────────────────────────────────────┐ │ escrow, chỉ chuyển cho gia sư │
│ │ ○ Số dư ví — còn 120.000 ₫ (không đủ)     │ │ 24 giờ sau buổi học.         │
│ │   (khoá, chữ muted, lý do rõ)             │ │                              │
│ └───────────────────────────────────────────┘ │                              │
│ Huỷ trước 24 giờ: hoàn 100% về ví.            │                              │
│                              [Thanh toán 375.000 ₫] │                         │
└───────────────────────────────────────────────┴──────────────────────────────┘
 Lựa chọn là radio-card: viền border, chọn = viền primary 2px + nền primary-soft. Không logo màu mè.
```

### 4.6 Kết quả thanh toán `/payments/result`
```
 (căn trái, cột hẹp max-w-xl, không confetti)
 Đang xác nhận:   ░ vòng tiến trình nhỏ  "Đang xác nhận với cổng thanh toán…" (aria-live)
 Thành công:      ✓ (Phosphor CheckCircle, success)  Thanh toán thành công (serif text-2xl)
                  375.000 ₫ đã được giữ an toàn. Gia sư Lan sẽ xác nhận trong 48 giờ.
                  Mã giao dịch  TP2611…  (font mono nhỏ, nút sao chép)
                  [Xem lịch học]  (Về trang chủ)
 Thất bại:        ✕ danger  "Thanh toán chưa thành công" + lý do theo responseCode
                  [Thử thanh toán lại] (nếu còn giữ chỗ)  (Xem lịch học)
```

### 4.7 Lịch học `/hoc-vien/lich-hoc` + chi tiết `/bookings/:id`
```
 Lịch học (serif)                                                [Tìm gia sư]
 Sắp tới (2) │ Chờ xác nhận (1) │ Đã xong │ Đã huỷ      (Tabs gạch dưới primary)
┌──────────────────────────────────────────────────────────────────────────────┐
│ T4  │ Toán · Lớp 10 với Nguyễn Thị Lan            ● Đã xác nhận   [Vào lớp]   │
│ 12  │ 19:00–20:30 · Online · buổi 2/4                              ⋯          │
│ 11  │                                                                         │
├─────┼────────────────────────────────────────────────────────────────────────┤
│ T7 15 │ IELTS Speaking với Trần Quân            ● Chờ xác nhận   (Huỷ)       │
└──────────────────────────────────────────────────────────────────────────────┘
 Cột ngày kiểu "trang lịch" (serif, số to) bên trái — chữ ký thị giác cho lịch học.
 [Vào lớp] chỉ hiện trong cửa sổ −15/+30 phút; ngoài cửa sổ: "Mở lúc 18:45" muted.

Chi tiết /bookings/:id
 ← Lịch học
 Toán · Lớp 10 với Nguyễn Thị Lan        ● Đã xác nhận        (Nhắn tin) (⋯ Huỷ lịch)
┌───────────────────────────────────────────────┬──────────────────────────────┐
│ Các buổi học (timeline dọc)                   │ Thanh toán                   │
│ ● 05/11 19:00  Hoàn thành · Đã giải ngân      │ Tổng 1.000.000 ₫             │
│ ● 12/11 19:00  Sắp tới        [Vào lớp]       │ Đang giữ    750.000 ₫        │
│ ○ 19/11 19:00  Đã lên lịch                    │ Đã giải ngân 250.000 ₫       │
│ ○ 26/11 19:00  Đã lên lịch                    │ Hình thức: Online · Định kỳ  │
│ (buổi đã xong ≤ 24h: link "Báo vấn đề")       │                              │
│                                               │ Đánh giá: [Viết đánh giá]    │
└───────────────────────────────────────────────┴──────────────────────────────┘
 Gia sư xem cùng trang: thanh hành động dính trên "Học viên đã thanh toán — [Xác nhận] (Từ chối)";
 buổi đã qua giờ: (Hoàn thành) (Học viên vắng).
```

### 4.8 Ví `/vi`
```
┌──────────────────────────────────────────────────────────────────────────────┐
│ SỐ DƯ DÙNG ĐƯỢC (text-xs chữ hoa)                                              │
│ 1.250.000 ₫   (serif text-4xl tabular-nums, đếm lên khi đổi)                   │
│ ──────────────────────────────────────────────────────────────────           │
│ Đang giữ (escrow)  750.000 ₫      Chờ rút  300.000 ₫        [Rút tiền] (gia sư) │
└──────────────────────────────────────────────────────────────────────────────┘
 Thẻ kiểu sổ ngân hàng: nền surface, viền border, vạch trên 4px primary, không gradient.
 Lịch sử giao dịch
 12/11  Thanh toán buổi Toán · Lớp 10        ● Đang giữ        −375.000 ₫   Số dư 875.000 ₫
 05/11  Giải ngân buổi 05/11                 ● Đã giải ngân    +225.000 ₫
 03/11  Hoàn tiền lịch bị từ chối            ● Hoàn tiền       +250.000 ₫
 (số dương success, số âm foreground — không đỏ cho mọi khoản chi)
 390: số dư text-3xl, 2 số phụ xếp dọc; giao dịch thành thẻ 2 dòng.
```

### 4.9 Đăng nhập `/dang-nhap`
```
1440: hai cột 5/7 — trái: form (max-w-sm), phải: ảnh thật bàn học + trích dẫn ngắn (serif, italic).
 Đăng nhập (serif text-3xl)
 Email      {                         }
 Mật khẩu   {                     (hiện) }     Quên mật khẩu?
 [Đăng nhập]                      (full-width)
 ─── hoặc ───
 (Tiếp tục với Google)            (chỉ khi cấu hình)
 Chưa có tài khoản? Đăng ký
390: một cột, ảnh ẩn; logo trên cùng.
 Lỗi đăng nhập: khối role="alert" viền danger trên form, không xoá email đã nhập.
 Đăng ký: radio-card "Tôi muốn học" / "Tôi muốn dạy" trước các trường.
```

### 4.10 Tổng quan gia sư `/gia-su-cua-toi`
```
 Chào thầy/cô Lan (serif)                         Hồ sơ: ● Đã duyệt
┌──────────────────────────────────────────────┬───────────────────────────────┐
│ Yêu cầu chờ xác nhận (2)                      │ Số dư dùng được               │
│ ┌──────────────────────────────────────────┐ │ 2.400.000 ₫  (Rút tiền)       │
│ │ Minh Anh · Toán · Lớp 10 · 4 buổi định kỳ │ │ Đang giữ 1.000.000 ₫          │
│ │ Bắt đầu T4 12/11 19:00 · 1.000.000 ₫      │ ├───────────────────────────────┤
│ │ Hết hạn xác nhận sau 41 giờ               │ │ Buổi sắp tới                  │
│ │                 (Từ chối)  [Xác nhận]     │ │ Hôm nay 19:00 Minh Anh [Vào lớp]│
│ └──────────────────────────────────────────┘ │ T5 13/11 18:00 Gia Bảo        │
│ Buổi cần chốt (đã qua giờ)                    │                               │
│ 10/11 19:00 Khánh Linh  (Hoàn thành)(Vắng)    │                               │
└──────────────────────────────────────────────┴───────────────────────────────┘
 Hồ sơ Pending/Rejected: dải thông báo đầu trang (warning/danger) + lý do + [Sửa hồ sơ].
```

### 4.11 Lịch rảnh `/gia-su-cua-toi/lich-ranh`
```
 Lịch rảnh hằng tuần                                    (Hoàn tác)  [Lưu thay đổi]
 Kéo để chọn khung giờ bạn nhận dạy. Giờ Việt Nam.
      T2   T3   T4   T5   T6   T7   CN
 06:00 ·    ·    ·    ·    ·    ·    ·
 …
 18:00 ███  ·   ███   ·   ███   ·    ·      ███ = bg-primary-soft + viền trái 2px primary
 18:30 ███  ·   ███   ·   ███   ·    ·      kéo trên ô trống = thêm; kéo trên khối = xoá
 …                                          khối hiện nhãn "18:00–21:00" ở đầu
 23:30 (giới hạn cuối)
 Mobile: danh sách theo thứ: "Thứ Hai  18:00–21:00 ✕   (+ Thêm khung)" với 2 select giờ.
 Thanh lưu dính đáy khi có thay đổi chưa lưu; rời trang khi chưa lưu ⇒ hỏi xác nhận (useBlocker).
```

### 4.12 Admin — duyệt gia sư (danh sách → chi tiết)
```
 Danh sách: DataTable cột Gia sư · Môn · Nộp lúc · Bằng cấp (số tệp) · Trạng thái; tab Chờ duyệt (n) │ Đã duyệt │ Từ chối.
 Chi tiết /quan-tri/gia-su/:id
┌──────────────────────────────────────────────┬───────────────────────────────┐
│ Thông tin hồ sơ (dạng định nghĩa dt/dd)       │ Bằng cấp (3)                  │
│ Học phí, hình thức, khu vực, kinh nghiệm,     │ ▤ bang-su-pham.pdf  1,2 MB (Xem)│
│ bio, video, môn/cấp                           │ ▤ ielts.jpg         640 KB (Xem)│
│                                               │ (Xem ⇒ Dialog 640px, blob URL) │
├──────────────────────────────────────────────┴───────────────────────────────┤
│ thanh hành động dính đáy:   (Từ chối…)  [Duyệt hồ sơ]                         │
└──────────────────────────────────────────────────────────────────────────────┘
 Từ chối ⇒ Dialog bắt buộc lý do (hiển thị cho gia sư).
```

### 4.13 Admin — tài chính `/quan-tri/tai-chinh`
```
 Tài chính                    Khoảng: {01/11/2026} – {30/11/2026}  (7 ngày)(30 ngày)(Tháng này)
┌──────────────┬──────────────┬──────────────┬──────────────┐
│ Tiền vào cổng│ Phí nền tảng │ Đang giữ     │ Đã giải ngân │   4 ô số liệu: nhãn text-xs,
│ 12.500.000 ₫ │ 1.050.000 ₫  │ 3.200.000 ₫  │ 9.450.000 ₫  │   số serif text-2xl tabular-nums
└──────────────┴──────────────┴──────────────┴──────────────┘   (không icon trong ô màu)
 Dòng tiền (bảng 2 cột nhãn/giá trị): Thanh toán bằng ví · Hoàn tiền · Đã rút · Chờ rút (n yêu cầu)
 Kiểm tra toàn vẹn sổ cái                                    [Chạy kiểm tra]
 ✓ Mọi bút toán cân bằng · ✓ Không số dư âm · ✓ Escrow khớp buổi học  (lúc 08/11 10:21)
 Lệch ⇒ khối viền danger liệt kê từng mục lệch.
 Biểu đồ: không bắt buộc ở GD5 (API chỉ có tổng). Nếu thêm, theo skill dataviz + token.
```

### 4.14 Tin nhắn `/tin-nhan/:conversationId`
```
1440
┌────────────────────────┬─────────────────────────────────────────────────────┐
│ Tin nhắn (serif)       │ Nguyễn Thị Lan · Gia sư Toán      (Xem hồ sơ) (Đặt lịch)│
│ {⌕ Tìm hội thoại}       ├─────────────────────────────────────────────────────┤
│ ┌────────────────────┐ │                  Thứ Ba, 11/11                      │
│ │[ảnh] Nguyễn Thị Lan│ │ ┌────────────────────────────┐                      │
│ │ Cô gửi đề nhé  19:02│ │ │ Em chào cô, em muốn hỏi…   │  19:00               │
│ │                  2 │ │ └────────────────────────────┘                      │
│ └────────────────────┘ │                      ┌───────────────────────────┐  │
│ (đang chọn: nền        │               19:02  │ Cô gửi đề nhé             │  │
│  primary-soft)         │                      │ ▤ de-thi-thu.pdf 220 KB   │  │
│                        │                      └───────────────────────────┘  │
│ 360px                  │                                  Đã xem ✓✓          │
│                        │ Lan đang nhập…                                      │
│                        ├─────────────────────────────────────────────────────┤
│                        │ (Đính kèm) {Nhập tin nhắn…  (Enter gửi, Shift+Enter xuống dòng)} [Gửi] │
└────────────────────────┴─────────────────────────────────────────────────────┘
```
- Tin của mình: nền `primary-soft`, chữ `foreground`, căn phải; của đối phương: nền `surface` viền `border`, căn trái. Bo `rounded-card` nhưng góc phía người gửi 4px. Rộng tối đa 68%. **Không** dùng `bg-primary` chữ trắng kiểu Messenger.
- Nhóm tin liên tiếp cùng người trong 5 phút: chỉ tin cuối hiện giờ. Dải ngày giữa danh sách (`text-xs muted`).
- Tin đang gửi: mờ 60% + "Đang gửi…"; lỗi: chữ `danger` "Chưa gửi được · Thử lại".
- Ảnh: thumbnail ≤ 240px trong khung `rounded-control`, bấm mở Dialog; tệp: dòng icon tệp + tên (cắt giữa) + dung lượng + (Tải về).
- Danh sách tin `role="log"` `aria-live="polite"`; ô nhập có label ẩn "Tin nhắn cho Nguyễn Thị Lan".
- Dải "Đang kết nối lại…" (`warning`, mảnh, trên ô nhập) khi hub rớt; vẫn gửi qua REST được.
- 390: hai màn tách — danh sách hội thoại toàn màn; mở hội thoại ⇒ màn thread với nút ← và ô nhập dính đáy (tôn trọng `env(safe-area-inset-bottom)`), ẩn thanh dưới AppShell.
- Rỗng: "Chưa có tin nhắn nào. Hãy hỏi gia sư về lịch và cách học trước khi đặt." + `(Tìm gia sư)`.

### 4.15 Thông báo (chuông + `/thong-bao`)
```
 Popover 380px từ chuông:
 Thông báo                               Đánh dấu đã đọc hết
 ● Lịch học đã được xác nhận        2 phút   (chấm highlight = chưa đọc, chữ đậm)
   Gia sư Lan đã xác nhận buổi T4 12/11.
   Đã giải ngân 225.000 ₫          Hôm qua  (đã đọc: chữ thường, không chấm)
 ─────────
 Xem tất cả →
 Trang /thong-bao: danh sách cùng mẫu, lọc "Chưa đọc" (switch), "Xem thêm" tải trang kế.
 Bấm mục ⇒ đánh dấu đã đọc + điều hướng theo type (booking ⇒ /bookings/:id, chat ⇒ /tin-nhan/:id…).
```

### 4.16 Phòng học `/phong-hoc/:sessionId`
```
1440 (FullscreenLayout, nền background)
┌──────────────────────────────────────────────────────────────────────────────┐
│ ← Rời lớp   Toán · Lớp 10 · Nguyễn Thị Lan    19:00–20:30 · còn 52 phút   ● Đã kết nối │
├──────────────────────────────────────────────────────────┬───────────────────┤
│ BẢNG TRẮNG (canvas, nền surface, viền border, tỉ lệ 16:10)│ ┌───────────────┐ │
│                                                          │ │ video đối      │ │
│                                                          │ │ phương 16:9    │ │
│                                                          │ └───────────────┘ │
│                                                          │ ┌───────┐         │
│                                                          │ │ mình  │ (nhỏ)   │
│                                                          │ └───────┘         │
│                                                          │ (Mic) (Cam) (Chia sẻ)│
│                                                          │ [Kết thúc cuộc gọi]│
├──────────────────────────────────────────────────────────┤ (danger)          │
│ ✎ Bút  ▭ Bút dạ  ⌫ Tẩy  ╱ Đường  ▢ Hình chữ nhật  ◯ Elip  T Chữ │ ●●●●●● màu │ ↶ Hoàn tác  Xoá bảng  Lưu ảnh │
└──────────────────────────────────────────────────────────┴───────────────────┘
 Thanh công cụ: nút icon 40px có tooltip + aria-label, công cụ đang chọn nền primary-soft viền primary.
 6 màu nét vẽ cố định (đen mực, xanh rêu, cam đất, đỏ, xanh dương, vàng) là dữ liệu bảng — chấm 20px.
 Bảng trắng luôn nền sáng (giấy) kể cả dark mode để nét vẽ đọc được như nhau ở hai phía.

Lobby (trước giờ / kiểm thiết bị):
 Buổi học mở lúc 18:45 (còn 12:30)                 xem trước camera  ‹Mic ▾› ‹Camera ▾›
 [Vào lớp] (khoá tới giờ)    Không dùng được video? (Mở link dự phòng ↗)

390: thanh trên rút gọn; video đối phương nổi góc phải trên 120×160 (kéo được);
     bảng trắng chiếm phần còn lại; thanh công cụ dưới cuộn ngang; nút mic/cam/kết thúc trong
     thanh dưới cùng. Gợi ý xoay ngang để vẽ rộng hơn.
 Banner trạng thái: "Đối phương chưa vào lớp" (muted) · "Đang kết nối video…" · "Mất kết nối video —
 (Mở link dự phòng)" (warning) · "Buổi học đã kết thúc" (overlay + [Về lịch học]).
```

---

## 5. Checklist soi giao diện (mỗi màn chính, 1440 + 390, sáng + tối)
1. Không vi phạm danh sách CẤM (skill mục 2): gradient, bo/bóng đồng loạt, icon trong ô màu lặp, căn giữa tiêu đề, số liệu bịa.
2. `highlight` ≤ 2 chỗ; một nút chính mỗi vùng.
3. 360px không tràn ngang; chạm ≥ 44px; thanh dính đáy không che nội dung cuối (padding-bottom).
4. Tương phản chữ ≥ 4.5:1 cả hai chế độ (đặc biệt `muted-foreground` trên `muted`, chữ trên `primary-soft`).
5. Focus nhìn thấy ở mọi phần tử tương tác; Tab đi đúng thứ tự; dialog giữ focus.
6. Đủ 4 trạng thái (chụp thêm skeleton + rỗng + lỗi cho màn 2, 6, 13).
7. Tiền `tabular-nums` thẳng cột; giờ đúng múi VN.
8. Console sạch (không warning key, không lỗi CSP, không 401 vòng lặp).
