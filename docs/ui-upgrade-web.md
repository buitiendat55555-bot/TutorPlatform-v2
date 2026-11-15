# Nâng cấp giao diện web — nhật ký

Ngày 13–14/11/2026, nhánh `chat-luong-ra-soat-toan-he-thong`. Chuẩn bắt buộc: skill `ui-design-system` (token, Lora + Be Vietnam Pro, Phosphor, danh sách CẤM mục 2, chữ ký component mục 8). Không lấy màu, font hay style nào từ `ui-ux-pro-max`.

## Cách đo
- API chạy trong Docker từ mã đã commit (`git archive | docker build -f infra/Dockerfile.api`; ảnh "sau" và E2E dùng commit backend 17f535f), `AI__Provider=Fake`, cổng thanh toán giả lập, Postgres tạm (project compose `tpui`, cổng 5180/55434), mật khẩu demo/admin và khoá JWT sinh bằng `openssl rand`. Không nạp `web/.env.e2e`, không đọc `.env` thật.
- Web: Vite dev cổng 5174, `VITE_API_BASE_URL=http://localhost:5180`.
- Ảnh: script Playwright (scratchpad) chụp 1440×900 và 390×844, sáng và tối; lưu `docs/screenshots/nang-cap-ui/<màn>-<1440|390>-<sang|toi>-<truoc|sau>.png`. 18 màn: trang chủ, tìm gia sư, hồ sơ gia sư, đặt lịch (bước 1/2/3), thanh toán, kết quả thanh toán, lịch học, ví, tin nhắn, phòng học (sảnh + ngăn trợ giảng; thông tin phòng giả lập vì seed không có buổi đang mở), trợ giảng (chat, tài liệu, ôn tập), dashboard gia sư, admin. 72 ảnh trước + 72 ảnh sau.

## Tiến độ
- [x] Lượt 1: trang chủ, thẻ gia sư + tìm gia sư, hồ sơ gia sư, tóm tắt đặt lịch, ví, kết quả thanh toán (kèm mục 6).
- [x] Lượt 2: lịch học, trợ giảng, bỏ vạch lề trang chủ, "Đặt lại" về đúng gia sư, chạy `search.py`, axe cho thanh toán + kết quả.
- [x] Đã soát, không sửa (lý do ở mục "Lượt 2"): tin nhắn, phòng học, dashboard gia sư, admin.
- [x] Lượt 3 (15/11): làm tiếp tin nhắn, phòng học, dashboard gia sư, admin (mọi trang); soát lại toàn bộ ảnh "sau" web, sửa lỗi thấy được và chụp lại. Đo: API Docker dựng từ main e44449a (`tp-api-ui3`, cổng 5182, Postgres tạm 55436), Vite 5175, AI Fake, bí mật sinh bằng `openssl rand`. Ảnh mới: `tin-nhan-thread-*`, `gs-lich-day-*`, `gs-ho-so-*`, `gs-lich-ranh-*`, `gs-rut-tien-*`, `admin-gia-su-*`, `admin-gia-su-chi-tiet-*`, `admin-nguoi-dung-*`, `admin-thanh-toan-*`, `admin-khieu-nai-*`, `admin-rut-tien-*`, `admin-tai-chinh-*`, `admin-tro-giang-*` (mỗi màn 4 ảnh trước + 4 ảnh sau). Phòng học: thông tin buổi giả lập qua `page.route`, hub từ chối buổi giả nên ảnh trong phòng hiện trạng thái lỗi "Không tìm thấy buổi học" (vẫn đúng bố cục).

## Đã đổi gì và vì sao

### Nền chung
- Ký hiệu `₫` trong chữ serif: thêm họ font `TP Dong` (`@font-face` chỉ phủ U+20AB bằng Be Vietnam Pro tự host) đứng đầu `--font-serif` trong `tokens.css`. Lý do: glyph `₫` của Lora (đ gạch chân đậm) lấn át con số ở cỡ lớn (ảnh `vi-1440-sang-truoc`). Bản đầu tách `₫` thành `<span>` làm hỏng 6 test `getByText` nên đã bỏ; cách unicode-range giữ nguyên một nút văn bản. Không thêm font mới.
- `index.css`: utility `bg-ruled` — giấy kẻ dòng bằng vạch ngang 1px màu `border` (70 %) cách 2rem, cho motif "sổ ghi chép" (skill mục 8). Là hoạ tiết kẻ dòng, không phải nền gradient màu. Hiện dùng ở hero và khối trợ giảng của trang chủ.
- `main.tsx`: nạp thêm Lora italic (tự host) cho phần nhấn tiêu đề.

### Trang chủ (`HomePage.tsx`, `Illustrations.tsx`, `public.ts`)
- Trước: minh hoạ bàn học nhỏ trong ô `primary-soft` phẳng; khối AI còn câu "Đang hoàn thiện, sẽ có trong bản tiếp theo" đã lỗi thời.
- Sau: tiêu đề 56px có phần nhấn "gia sư thật" in nghiêng Lora màu `primary`; dưới ô tìm nhanh là 3 cam kết có thật (escrow, hoàn 100 %, AI chạy trên máy), không có số liệu. Cột phải là "tờ giấy" kẻ dòng với vạch lề `highlight/50` và minh hoạ nét đơn sắc mới `StudyCornerIllustration` (cửa sổ, cây, laptop, vở, ghế), lệch 1rem ra ngoài lưới; thẻ gia sư thật (từ API) nổi chồng mép trái dưới. Khối AI: 3 điểm đánh số serif, nút "Mở trợ giảng" tới `/tro-giang`.

### Thẻ gia sư + tìm gia sư (`TutorCard.tsx`, `Avatar.tsx`, `SearchPage.tsx`)
- Trước: 12 gia sư gần như cùng một chân dung, giá sans, "Xem hồ sơ" tĩnh.
- Sau: `Avatar` chọn theo hash id thêm nền (`primary-soft`/`muted`), cổ áo, kính, có viền `ring-border`; vẫn không dùng chữ viết tắt. Thẻ hàng: ảnh 112px, giá/giờ serif `tabular-nums` căn phải, "Xem hồ sơ" có mũi tên và sáng `primary-soft` khi rê cả thẻ (200ms, không phóng to). Thẻ ô: mũi tên hiện khi rê/focus. Số kết quả lên serif 22px.

### Hồ sơ gia sư (`TutorProfilePage.tsx`)
- Sau: nhãn "Hồ sơ đã được duyệt" (đúng sự thật: chỉ hồ sơ admin duyệt mới công khai), tên serif 36/48px, dải 3 ô đánh giá / kinh nghiệm / hình thức; thẻ đặt lịch có vạch `primary`, học phí serif, ghi chú escrow ngăn bằng viền đứt.

### Đặt lịch và ví (`BookingSummary.tsx`, `TransactionList.tsx`)
- Tóm tắt đặt lịch: vạch `primary` trên, tổng tiền serif sau đường đứt nét — cùng họ "biên lai" với thẻ số dư ví. Lưới tuần giữ nguyên (đã đúng chữ ký: ô trống viền đứt, ô chọn nền `primary`).
- Ví dưới 768px: mỗi giao dịch còn 3 dòng (ngày + trạng thái; nội dung + số tiền; số dư sau), số tiền thẳng cột phải; rê chuột có nền nhẹ 150ms.

### Kết quả thanh toán (`PaymentResultPage.tsx`, `PaymentOutcome.tsx`) — mục 6
- Client sinh lại từ API dựng ở commit backend 17f535f: `PaymentDto` có `outcome` và `bookingStatus`.
- `status=Succeeded` + `outcome=CreditedToWallet`: tiêu đề "Đã nạp vào ví", nêu số tiền, "Trạng thái lịch: …", nút "Đặt lại" và "Xem ví"; không còn "Thanh toán thành công" hay link tới lịch. Thêm 2 test vitest.
- Khối kết quả thành biên lai trên `surface` với vạch màu theo kết quả.

### Lượt 2 (14/11)
- **Lịch học** (`BookingRow.tsx`): ô ngày thành "trang lịch" có dải thứ nền `primary-soft` (buổi đã qua: `muted`); giờ học in đậm màu chữ chính vì trước đó giờ chìm trong dòng chữ phụ; dòng có nền nhẹ khi rê. Không nhóm theo ngày: ô ngày đã mang thông tin này, nhóm thêm sẽ lặp và đổi cấu trúc danh sách mà test đang dựa vào.
- **Trợ giảng** (`AssistantThread.tsx`, `AssistantPage.tsx`): câu hỏi thành đề mục serif 18px (kiểu sổ ghi chép); ở màn hẹp cột trái bị ẩn khi mở hội thoại nên nhãn "Chạy trên máy · không gửi dữ liệu ra ngoài" trước đây biến mất — nay hiện ngay dưới tiêu đề hội thoại. Trích dẫn `[n]` và khối trả lời trên "giấy" đã đúng chữ ký, giữ nguyên. Không phủ `bg-ruled` lên vùng hội thoại vì vạch kẻ chạy sau chữ đề mục làm khó đọc. Ảnh mới `tro-giang-thread-*-sau.png` (hội thoại có câu trả lời từ AI Fake; không có ảnh "trước" tương ứng).
- **Trang chủ**: bỏ vạch lề `highlight` trên tờ giấy; điểm nhấn cam còn gạch eyebrow và sao đánh giá.
- **Đã nạp vào ví**: "Đặt lại" tra `tutorId` qua `GET /api/bookings/{id}` (API sẵn có, học viên là chủ lịch) và dẫn tới `/dat-lich/{tutorId}`; chưa tra được thì về tìm gia sư. Test vitest đã cập nhật.
- **Tin nhắn — không sửa**: bong bóng theo đúng thiết kế §4.14 (của mình `primary-soft`, đối phương `surface` viền, góc phía người gửi 4px, giờ theo nhóm 5 phút); đây là chat người–người nên bong bóng là hợp lý, chỉ trợ giảng mới cấm.
- **Phòng học — không sửa**: thanh điều khiển, bảng trắng và ngăn trợ giảng đúng token, không vi phạm mục CẤM.
- **Dashboard gia sư, admin — không sửa**: số liệu đã serif `tabular-nums`, lưới chặt. Còn thưa ở 1440px vì dữ liệu seed ít; không thêm ô số liệu khi API chưa có số thật.

### Rà bằng `ui-ux-pro-max` (`search.py --domain ux`, chạy qua Docker `python:3-slim`)
| Truy vấn | Gợi ý chính | Đối chiếu |
|---|---|---|
| focus visible keyboard | vòng focus cho mọi điều khiển, không bỏ outline | Đạt: link kéo giãn của thẻ gia sư, nút mới đều có `focus-visible:ring-2 ring-primary/40` |
| touch target size | web theo WCAG 24×24, native 44/48 | Đạt: nút mới dùng `Button` (44px ở màn hẹp) |
| empty state action | thông điệp + hành động | Không đổi trạng thái rỗng trong đợt này |
| reduced motion animation | tôn trọng `prefers-reduced-motion`, 1–2 phần tử chuyển động | Đạt: chỉ thêm transition màu/opacity 150–200ms, quy tắc chung trong `index.css` vẫn áp |
| loading skeleton feedback | skeleton giữ bố cục | Đã chỉnh skeleton thẻ gia sư theo kích thước ảnh mới 112px |
| hover feedback transition | không dựa riêng vào hover cho hành động chính | Đạt: mũi tên ở thẻ ô chỉ trang trí, cả thẻ vẫn là link; cũng hiện khi focus |

Không có gợi ý nào đòi sửa thêm. Không lấy màu, font hay style từ skill này.

### Lượt 3 (15/11, nhánh `nang-cap-ui-web-luot-3`)
Các màn lượt 2 để nguyên nay được làm tiếp; không đụng phần chờ backend (`nextAvailableAt`, `avatarUrl`).
- **Tin nhắn** (`ChatPage.tsx`, `MessageThread.tsx`, `Composer.tsx`, `Illustrations.tsx`): khi chưa chọn hội thoại, thay icon 40px lệch trái bằng minh hoạ nét mới `NotesExchangeIllustration` (hai tờ ghi chú trên bàn, đơn sắc `primary`) căn giữa kiểu trạng thái rỗng. Ngày trong hội thoại thành vạch kẻ hai bên như dòng sổ, có `<time>`; "Đầu cuộc trò chuyện" là nhãn viền đứt. Đầu và chân hội thoại nền `surface` để tách khỏi vùng tin (ô nhập đổi sang nền `background` cho còn thấy viền). Bong bóng giữ nguyên (chat người–người).
- **Phòng học** (`VideoPanel.tsx`, `Whiteboard.tsx`, `Lobby.tsx`, `ClassroomPage.tsx`): thanh video gọn (màn hẹp hoặc khi mở trợ giảng) trước là hai ô 3:4 khác cỡ + cột nút dọc, chữ "Chưa có video" xuống dòng; nay là một dải nằm ngang trên `surface`: hai ô 16:9, icon nhỏ, nút mic/cam/chia sẻ/kết thúc thành hàng. Thanh công cụ bảng trắng chuyển lên trên bảng (thứ tự DOM đổi theo, không dùng `order`) vì ở 1440×900 nó nằm dưới mép màn hình. Sảnh chờ có "phiếu buổi học" vạch `primary`: môn · người học cùng, giờ học · ngày.
- **Dashboard gia sư** (`TutorHomePage.tsx`, `TutorBookingsPage.tsx`, `AppShell.tsx`, `navigation.ts`): "Buổi sắp tới" rỗng có hành động "Mở thêm giờ rảnh" (đúng quy tắc rỗng = 1 câu + 1 hành động). Hai nút Từ chối/Xác nhận gói thành một cụm để không tách đôi khi hàng chật (ảnh cũ: "Xác nhận" rơi một mình xuống dòng). Thanh dưới mobile dùng nhãn ngắn "Ví" thay "Ví & rút ti…" bị cắt (`NavItem.shortLabel`).
- **Admin**: tổng quan — mỗi việc cần làm là một hàng bấm được cả hàng (trước chỉ chữ "Mở" nhỏ), số đếm serif cột trái, dòng phụ "Đang chờ bạn xử lý" / "Đã xử lý hết", số 0 chìm màu. Tài chính — "7 ngày / 30 ngày / Tháng này" trước là ba nút ghost trôi phải không biết đang chọn gì; nay là nhóm chọn giống trang Trợ giảng AI, `aria-pressed` theo khoảng API trả về. Rút tiền — cột tài khoản: tên ngân hàng / số tài khoản (mono, không ngắt) / chủ tài khoản thành 3 dòng, ngày gửi không xuống dòng.
- Thanh toán (admin) — thẻ ở màn hẹp trước lấy mã giao dịch 32 ký tự hex làm tiêu đề (vỡ 2 dòng); nay tiêu đề là "Học viên → Gia sư", mã xuống dòng phụ dạng mono nhỏ.
- Các trang admin còn lại (duyệt gia sư + chi tiết, người dùng, khiếu nại, trợ giảng AI) đã chụp và soát: đúng token, bảng → thẻ ở 390px chạy tốt, không thấy lỗi cần sửa.
- **Chung**: `TabsList` khoảng cách 16px dưới `sm` (24px từ `sm`) — ở 390px tab cuối "Đã huỷ" của Lịch dạy trước bị cắt thành "Đã hu".
- **Trợ năng (axe trong ảnh "sau")**: 10/80 ảnh lượt đầu báo vi phạm, đã sửa hết: `label-content-name-mismatch` ở hàng việc cần làm admin (bỏ `aria-label`, tên lấy từ nội dung), ô giờ đầu khung đã chọn (nhãn mở đầu bằng "08:00–09:30") và nút dải ngày mobile (chữ viết tắt `aria-hidden`, tên đầy đủ `sr-only`) — hai chỗ sau có từ trước lượt này; `scrollable-region-focusable` ở thanh công cụ bảng trắng khi chưa vào lớp (đổi cuộn ngang thành xuống dòng).

## Soát lại ảnh (lượt 3)
Mở từng ảnh "sau" của lượt 1–2 (76 ảnh web; ảnh chụp cả trang). Hai hiện tượng lặp lại ở mọi ảnh là **do cách chụp**, không phải lỗi: (1) thanh dưới/thanh dính đáy nằm giữa ảnh 390px; (2) sidebar dừng ở 900px và thanh trên/thanh dưới hụt ~15px bên phải (thanh cuộn của Chromium headless Windows) — trên trình duyệt thật sidebar dính `h-dvh`, thanh cố định phủ đủ rộng.

| Ảnh | Phát hiện | Xử lý |
|---|---|---|
| `dat-lich-buoc2-1440-*` | Ô giờ đang chọn hiện "08:00–09:3" — chữ tràn và bị cắt (ô 7 cột chỉ ~75px) | Sửa `WeekSlotPicker`: hai dòng "08:00" / "–09:30". Chụp lại 4 ảnh |
| `tim-gia-su-*` | Tiêu đề "12  gia  sư  phù  hợp" giãn chữ; giá "400.000  ₫" hở rộng | Nguyên nhân: `tabular-nums` bật tnum của Lora, đổi cả khoảng trắng sang bề rộng chữ số. Bỏ `tabular-nums` ở tiêu đề; thêm U+00A0 (khoảng trắng trước ₫) vào `unicode-range` của `TP Dong`. Chụp lại 4 ảnh |
| `ket-qua-thanh-toan-390-*` | Nút chép mã giao dịch rơi xuống dòng riêng, mồ côi dưới mã | Gói mã + nút chung một dòng (`PaymentOutcome`). Chụp lại 4 ảnh |
| `dashboard-gia-su-390-*` | Thanh dưới "Ví & rút ti…" bị cắt | Nhãn ngắn "Ví" (xem trên) |
| `dashboard-gia-su-1440-*` | "Xác nhận" tách khỏi "Từ chối", rơi một mình | Gói cụm nút (xem trên) |
| `phong-hoc-*` | Hai ô video khác cỡ, cột nút dọc, chữ xuống dòng; công cụ bảng trắng dưới mép màn hình | Xem mục Lượt 3 |
| `phong-hoc-*-toi` | Bảng trắng vẫn trắng trong giao diện tối | Giữ: màu giấy cố định (`BOARD_PAPER`) để nét vẽ của hai người trông như nhau ở mọi giao diện |
| `tin-nhan-*` | Màn chưa chọn hội thoại trống trải, icon lệch trái | Minh hoạ + căn giữa (xem trên) |
| `admin-*` | Hàng việc cần làm chỉ bấm được chữ "Mở" | Cả hàng là link (xem trên) |
| `trang-chu-*` (8) | Không thấy lỗi. Thẻ gia sư ở 390px cuộn ngang có chủ đích | — |
| `ho-so-gia-su-*` (8) | Không lỗi bố cục. Ô video 390px xám khi iframe chưa tải (offline) | — |
| `dat-lich-buoc1-*`, `dat-lich-buoc3-*` | Không lỗi. Nút chính buoc3-390 nhạt hơn do đang chuyển màu lúc chụp | — |
| `thanh-toan-*` | Không lỗi | — |
| `lich-hoc-*` | Tab "Đã huỷ" sát mép 390px; cùng component ở Lịch dạy gia sư bị cắt "Đã hu" | Thu khoảng cách tab dưới `sm`. Chụp lại (tài khoản Trần Gia Bảo) |
| `admin-thanh-toan-390-*` (ảnh mới) | Tiêu đề thẻ là mã hex vỡ 2 dòng | Tiêu đề = tên hai bên |
| `admin-khieu-nai-1440-*` (ảnh mới) | "T7, 14/11 · 14:00–" / "15:00" ngắt giữa khoảng giờ | Cột buổi học `whitespace-nowrap` |
| `dat-lich-buoc2-390-*` | Dải ngày dính mép trái 0px thay vì lề 16px (cuộn bắt điểm không tính padding) | `scroll-px-4` |
| `vi-*` | Không lỗi | — |
| `tro-giang-*`, `tro-giang-thread-*` | Không lỗi. Câu hỏi ngắt dòng sớm ở 390px là `text-wrap: balance` của tiêu đề, có chủ đích. "tài liệu của bạn ." là chữ của AI giả lập | — |
| `tro-giang-tai-lieu-*`, `tro-giang-on-tap-*` | Không lỗi; tên tài liệu dài bị `truncate` ở 390px (có đủ tên khi mở) | — |
| `phong-hoc-sanh-*` | Sảnh trống ở 1440px | Thêm phiếu buổi học |

Ghi chú: ảnh `trang-chu-*`, `ho-so-gia-su-*`, `vi-*` chưa chụp lại sau khi sửa U+00A0 (khoảng cách trước ₫ hẹp lại một chút); không có thay đổi bố cục.

## Điều chưa ưng / chưa làm
- ~~Thẻ gia sư chưa có "khung giờ trống gần nhất"~~ — đã làm ở lượt 4 (xem dưới).
- ~~Avatar vẫn là hình vẽ vì API chưa có `avatarUrl`~~ — lượt 4 dùng ảnh thật khi có; hero vẫn là minh hoạ nét.
- Commit ee13718 (trang chủ) chứa bản `Money` tách span làm 6 test vitest đỏ; đã sửa ở b7f6753.
- Skill `ui-design-system` mục 9 đã ghi `bg-ruled` và `TP Dong` (commit e44449a). Lượt 3 mở rộng `TP Dong` thêm U+00A0; skill vẫn ghi "chỉ phủ U+20AB" — đề xuất sửa thành "U+00A0 và U+20AB" (cần người dùng đồng ý mới sửa tệp skill).
- Ảnh chụp cả trang ở 390px có thanh dính đáy nằm giữa ảnh (do cách chụp, không phải lỗi bố cục).
- (Lượt 3) Tab 4 mục dài ở 390px (Rút tiền admin: "Đã chuyển khoản"…) vẫn cuộn ngang, mục cuối lộ một phần — là gợi ý cuộn, chưa thêm hiệu ứng mờ mép.
- (Lượt 3) Ô ngày trong Tài chính/Thanh toán admin là `<input type="date">` gốc: định dạng hiển thị theo ngôn ngữ trình duyệt (ảnh headless hiện `mm/dd/yyyy`), giá trị gửi API vẫn `yyyy-MM-dd`.
- (Lượt 3) Đặt lịch bước 2 mở ở tuần hiện tại kể cả khi các ngày còn lại đã hết giờ trống (ảnh 390px: "Ngày này không còn giờ trống"); nên tự nhảy tới ngày/tuần có giờ trống đầu tiên — là thay đổi hành vi, để lượt sau.
- (Lượt 3) Lịch học rỗng có hai nút "Tìm gia sư" (đầu trang + trạng thái rỗng). Phòng học: chưa có ảnh khi đã kết nối được (cần buổi học đang mở thật trong seed).
- (Lượt 3) Dashboard gia sư: CSDL seed lúc chụp không có yêu cầu chờ xác nhận nên ảnh "sau" không thể hiện cụm nút Từ chối/Xác nhận mới (có test vitest hiện hành phủ hành vi nút).

## Lượt 4 (15/11, nhánh `feat/web-truong-moi-backend`) — dùng trường mới của backend (#28)
1. **Khung giờ trống gần nhất**: thẻ gia sư (`TutorCard.tsx`, dạng hàng và dạng ô) hiện "Trống hôm nay 19:00", "Trống ngày mai 08:30" hoặc "Trống T5, 20/11 · 19:00" từ `nextAvailableAt` (giờ Việt Nam, `nextAvailable.ts`); `null` thì ẩn hẳn, không bịa. Hồ sơ công khai (`PublicTutorProfileDto`) **chưa có** `nextAvailableAt`, nên trang hồ sơ tự tính bằng đúng lưới đặt lịch (`buildWeekGrid`: lịch rảnh trừ khung bận thật từ `GET /api/tutors/{id}/busy`, đặt trước ≥ 2 giờ, 60 phút, 14 ngày); đang tải/lỗi ⇒ không hiện. Đề xuất backend thêm `nextAvailableAt` vào hồ sơ để hai nơi dùng một nguồn.
2. **Ảnh đại diện thật**: `Avatar` nhận `src` (`avatarUrl`). Ảnh gia sư công khai (`/api/tutors/{id}/avatar?v=`) dùng thẳng làm `src`; ảnh tài khoản (`/api/users/{id}/avatar`, cần đăng nhập) tải qua client có token thành blob (không đặt token lên URL), object URL nằm trong cache TanStack và được thu hồi khi query bị dọn. Lỗi tải ⇒ rơi về chân dung vẽ tay. Nơi dùng: thẻ/hồ sơ gia sư, hero trang chủ, menu tài khoản. Trang mới **`/tai-khoan`** (mọi vai trò, mục "Tài khoản của tôi" trong menu) và tab Thông tin của hồ sơ gia sư có khối đổi/gỡ ảnh: kiểm PNG/JPEG/WebP và ≤ 2 MB ở client, gỡ có hộp xác nhận, lỗi ProblemDetails (`avatar.invalid_type`, `avatar.file_too_large`, 413…) hiện tiếng Việt. Chat và tóm tắt đặt lịch vẫn dùng hình vẽ vì DTO ở đó chưa có `avatarUrl`.
3. **Bỏ hằng chính sách cứng**: xoá `PAYMENT_HOLD_MS`, `JOIN_BEFORE_MS`, `JOIN_AFTER_MS`, `FREE_CANCEL_MS`, `MAX_SESSION_MS`. Đồng hồ giữ chỗ dùng `paymentExpiresAt`; huỷ miễn phí dùng `cancellableUntil` (hộp thoại hiện đúng mốc "huỷ trước 10/11/2026 19:00"); "Vào lớp" ở danh sách dùng `nextSessionId/EndsAt` (link thẳng `/phong-hoc/{id}`, bỏ lần tải chi tiết) và cửa sổ vào lớp từ `GET /api/config` (`features/config/policy.ts`); màn "buổi học đã kết thúc" dùng `canJoinFrom/Until`; khiếu nại hiện hạn `releaseAfter`. Câu chữ cần số giờ/phút (giữ chỗ, huỷ trước N giờ, giải ngân sau N giờ) đọc từ config, chưa tải được thì dùng câu không có số. Còn số cứng ở chữ marketing trang chủ (`public.ts` mục cách hoạt động), `design.ts`, thông điệp lỗi `dispute.window_closed` và hướng dẫn admin — để lượt sau.
4. **"Đặt lại" ở "Đã nạp vào ví"** dùng `tutorId` của `PaymentDto`, bỏ lần gọi `GET /api/bookings/{id}`; thiếu `tutorId` ⇒ về trang tìm gia sư.

Ảnh lượt 4 (`docs/screenshots/nang-cap-ui/`): `the-gia-su-trong-{1440,390}-{sang,toi}.png`, `ho-so-gia-su-trong-{1440,390}-{sang,toi}.png`. **Chụp với API giả** (Playwright `route`), vì máy dev không chạy được API mới build (Smart App Control chặn `TutorPlatform.Infrastructure.dll` chưa ký): dữ liệu là mẫu, ảnh đại diện của "Nguyễn Thị Lan" là biểu tượng app dùng làm ảnh thử, không phải ảnh người thật. 0 lỗi console, 390px không cuộn ngang.

## Lượt 5 (15/11, nhánh `feat/web-avatar-nextavailable`) — dùng trường mới của backend (#32)
1. **Hồ sơ gia sư dùng `nextAvailableAt` của API** (`PublicTutorProfileDto`): bỏ `useNextFree` + `firstFreeSlot` (tự tính bằng lưới đặt lịch và gọi `GET /api/tutors/{id}/busy` 14 ngày). Thẻ và hồ sơ giờ một nguồn; `nextAvailable.ts` chỉ còn hàm định dạng `nextAvailableLabel`. Trang hồ sơ không còn gọi `/busy`.
2. **Ảnh đại diện thật ở chat và lịch học** qua `Avatar` sẵn có: danh sách hội thoại + đầu hội thoại (`ConversationCounterpartDto.avatarUrl`), dòng lịch học của học viên và gia sư (`BookingSummaryDto.counterpartAvatarUrl`, ảnh 28px cạnh tiêu đề), đầu trang chi tiết lịch (`tutorAvatarUrl` khi là học viên, `studentAvatarUrl` khi là gia sư, 32px), tóm tắt đặt lịch (`avatarUrl` hồ sơ) và thanh toán (`BookingDto.tutorAvatarUrl`). URL `/api/users/{id}/avatar` tải qua client có token (blob, không đặt token lên URL), hai chỗ cùng ảnh dùng chung một lần tải; 404 hoặc ảnh hỏng ⇒ chân dung vẽ tay. Ảnh là trang trí (`alt=""`) vì tên đã hiện ngay cạnh. DTO tóm tắt lịch không có id người kia nên hình vẽ dự phòng chọn theo tên.
3. **Lưới đặt lịch theo `/api/config`**: bỏ hằng `MIN_LEAD_MS`, `MAX_ADVANCE_MS`; `buildWeekGrid`, `firstBookableWeek`, `lastBookableWeek` nhận `BookingWindow` (`minLeadMs`, `maxAdvanceMs`) lấy từ `Policy` (`minLeadTimeHours`, `maxAdvanceDays`). `WeekSlotPicker` chờ config rồi mới dựng lưới (skeleton), config lỗi ⇒ "Chưa tải được quy định đặt lịch" + Thử lại, không đoán số. Dòng chú thích dưới lưới ("Đặt trước ít nhất {hours} giờ, tối đa {days} ngày.") đọc số từ config.

Ảnh lượt 5 (`docs/screenshots/nang-cap-ui/`): `tin-nhan-anh-*`, `tin-nhan-thread-anh-*`, `lich-hoc-anh-*`, `chi-tiet-lich-anh-*`, `dat-lich-buoc2-config-*` (mỗi màn 1440/390 × sáng/tối). **Chụp với API giả** (Playwright `route`, Vite worktree cổng 5176): ảnh "thật" là biểu tượng app dùng làm ảnh thử (không phải ảnh người thật); mỗi danh sách có một người ảnh 404 và một người không có ảnh để thấy hình vẽ dự phòng. Hub SignalR không có thật (request treo). Console chỉ có lỗi 404 của các ảnh cố ý trả 404; 390px không cuộn ngang. Soát ảnh: ảnh 28px cạnh tiêu đề dòng lịch học không đẩy lệch ô ngày; ở 390px tiêu đề xuống dòng vẫn thẳng hàng với ảnh.

## Kiểm thử lượt 5 (15/11/2026)
- vitest: 40 tệp, 443/443 (mới/sửa: hồ sơ dùng `nextAvailableAt` không gọi `/busy`, ẩn khi null; chat ảnh blob kèm Bearer dùng chung một lần tải ở danh sách + đầu hội thoại; chat ảnh 404 ⇒ hình vẽ; dòng lịch học có/không ảnh; chi tiết lịch có ảnh và ảnh lỗi ⇒ hình vẽ; `buildWeekGrid`/`lastBookableWeek` theo cửa sổ 24 giờ/26 giờ/7 ngày; wizard theo config 57 giờ/3 ngày, config lỗi ⇒ Thử lại; tóm tắt có ảnh gia sư. Bỏ 4 test `firstFreeSlot` cùng hàm).
- `npm run lint`, `prettier --check .`, `tsc -b`: sạch.
- Playwright E2E: không chạy được cục bộ (`web/.env.e2e` của máy thiếu `E2E_DB_CONNECTION`); dựa vào job `e2e` trên CI.

## Kiểm thử lượt 4 (15/11/2026)
- vitest: 40 tệp, 438/438 (mới: `nextAvailable.test.ts` nhãn hôm nay/ngày mai/ngày khác theo giờ VN + `firstFreeSlot`; thẻ hiện/ẩn "Trống …"; hồ sơ hiện/ẩn khi tải khung bận lỗi; `account.test.tsx` phân loại URL ảnh, kiểm tệp, Avatar rơi về hình vẽ khi lỗi, tải/gỡ ảnh, lỗi ProblemDetails + 413; `canJoin` theo config và khi chưa có config; `cancelQuote` theo `cancellableUntil` kể cả đúng mốc; danh sách lịch "Vào lớp" theo `nextSessionId` và theo config; đồng hồ giữ chỗ theo `paymentExpiresAt`; chính sách huỷ đọc từ `/api/config`; "Đặt lại" theo `tutorId` và khi thiếu).
- `npm run lint`, `prettier --check src e2e`, `tsc -b`: sạch. `vite build`: thành công.
- Playwright E2E: thêm `e2e/account-avatar.spec.ts` (tải PNG thật, ảnh hiện qua blob, gỡ ảnh, chặn GIF) và `/tai-khoan`, `/gia-su-cua-toi/ho-so` vào smoke axe; chạy trên CI (máy dev không chạy được API mới build, xem trên).

## Kiểm thử lượt 3 (15/11/2026)
- vitest: 38 tệp, 412/412 (thêm test: nhãn ngắn "Ví" thanh dưới gia sư, khoảng nhanh tài chính `aria-pressed`, phiếu buổi học ở sảnh, dòng phụ việc cần làm; cập nhật tên ô giờ đã chọn và link việc cần làm).
- `npm run lint`, `prettier --check src e2e`, `tsc -b`: sạch. `vite build` (VITE_API_BASE_URL giả): thành công.
- Playwright E2E (API Docker từ e44449a, AI Fake, Vite dev 5175): 60/61 lần đầu — `smoke-a11y › giao diện tối › /tro-giang` trang trắng (Vite dev chưa trả module kịp, không liên quan thay đổi); chạy lại riêng các test trợ giảng 3 lần: 30/30. Smoke axe thêm 12 lượt mới (5 trang admin + rút tiền gia sư × sáng/tối): đạt. `e2e:pages` (CSP) không chạy cục bộ lượt này (cần cổng web riêng có trong CORS của API).
- axe (wcag2a/2aa/21a/21aa/22aa, mọi mức) trên ảnh "sau": lượt chụp đầu 70/80 sạch; sau khi sửa, chụp lại 52 ảnh liên quan: 52/52 sạch. 0 lỗi console, không trang nào cuộn ngang.

## Kiểm thử (14/11/2026, sau commit mã cuối e33a0ec)
- `npm run lint`: sạch. `prettier --check src`: sạch. `tsc -b`: sạch.
- vitest: 38 tệp, 409/409.
- `npm run build`: thành công.
- Playwright E2E: 49/49 (API Docker ở 17f535f, AI Fake, bí mật tạm). `e2e:pages` (CSP): 5/5.
- axe (wcag2a/2aa/21a/21aa/22aa, mọi mức độ): 0 vi phạm / 52 lượt (13 trang × 1440/390 × sáng/tối), không trang nào cuộn ngang.
- axe trong luồng thật: trang thanh toán (lịch đang giữ chỗ), trang kết quả có mã giao dịch (thành công), hội thoại trợ giảng có câu trả lời — mỗi trang 4 biến thể, không vi phạm nào được báo. Trạng thái "Đã nạp vào ví" chỉ có test vitest, chưa đo axe trên trình duyệt.
