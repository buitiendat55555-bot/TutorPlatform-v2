# Báo cáo Đợt 16: làm đẹp, logo mới, demo QR + kiểm tra nhanh kiểu Kahoot

Ngày 2026-12-19, nhánh `feat/lop-hoc-tuong-tac`. Làm theo thứ tự yêu cầu; mỗi phần một commit riêng.

## Tóm tắt

| # | Việc | Kết quả | Commit |
|---|---|---|---|
| 1 | `--fast` không ép Whisper về base | ☑ Demo dùng large-v3-turbo khi đã tải; chỉ `--fast-speech` mới dùng base. Script kiểm `test-demo-local-speech.sh` | `21fa7e5` |
| 2 | Logo mới | ☑ 3 phương án SVG ở `docs/brand/logo-options.html`, chọn **C — vở mở + bóng nói** (rõ nhất ở 48 px và 24 px). Áp vào icon Android adaptive + monochrome, màn khởi động (Android 12+ và cũ hơn), favicon + logo web, widget. PNG 1024 ở `docs/brand/` | `771fd12` |
| 3 | Hiệu ứng | ☑ flutter_animate, lottie, confetti, animations. Tắt hết khi bật "giảm chuyển động". Khởi động nguội **không chậm đi** | `e96334f` |
| 4a | Khách vào lớp bằng mã QR | ☑ Backend + web `/khach/:code` + nút "Mời khách (mã QR)" trên app. Có test bảo mật | `207f969`, `239c12a`, `59f17c1` |
| 4b | Kiểm tra nhanh kiểu Kahoot | ☑ Đếm ngược, điểm theo tốc độ, bảng xếp hạng trực tiếp, pháo giấy top 3, chạy cả trên web cho khách | như trên |
| 5 | Kịch bản demo + ảnh | ☑ Mục 3b trong `KICH-BAN-DEMO-HOI-DONG.md`; ảnh sáng/tối ở `docs/screenshots/dot-16/`; `--lan` mở cả web cho khách | commit docs |

- **Không có migration mới.** Lời mời khách giữ trong bộ nhớ API (khởi động lại thì mất, như kiểm tra nhanh).
- ADR mới: `docs/adr/0028-khach-vao-lop-bang-ma-qr.md`.

## 1. Giọng nói
- `demo-local.sh`: `--fast` chỉ còn bật 3B cho gợi ý bài tập + bài ôn và phiên tập trung 60 giây. Whisper chọn large-v3-turbo nếu có tệp, thiếu thì base (in rõ lý do). `--fast-speech` ép base.
- `infra/scripts/test-demo-local-speech.sh` kiểm cách chọn model (chạy `--print-speech`, không cần khoá).
- Cập nhật ADR 0027, `ai/README.md`, kịch bản demo.

## 2. Logo
- Ba phương án: A vở + mũ tốt nghiệp, B bút chì + bóng chat, C vở mở + bóng nói vàng. Xem ở 192/48/24 px, nền sáng/tối, mặt nạ tròn, đơn sắc (`docs/screenshots/dot-16/00-logo-3-phuong-an.png`).
- Chọn **C**: ở 24 px vẫn đọc được "cuốn vở" (nhận diện Vở ô li) và bóng nói (trợ giảng AI); A mất mũ ở cỡ nhỏ, B giống icon app chat.
- Màu cố định xanh `#1E8A6E`, vàng `#F4B400`.
- Test: mobile kiểm icon và XML adaptive/splash/widget; web kiểm `BrandMark` cùng hình với `logo.svg`/`favicon.svg`.

## 3. Hiệu ứng
| Yêu cầu | Làm |
|---|---|
| Chuyển màn mượt | `SharedAxisTransition` (gói animations) |
| Thẻ so le | Danh sách phân trang, trang chủ học viên/gia sư; mỗi thẻ chỉ một lần |
| Shimmer khi tải | Skeleton dùng shimmer |
| Số đếm chạy | Số dư ví, thống kê tập trung, tổng XP |
| Nút phản hồi khi nhấn | **Đã có từ Đợt 11** ("mép dày" lún 3→1 px, `Pressable`); giữ nguyên |
| Pháo giấy | Đúng câu quiz, xong phiên tập trung, top 3 kiểm tra nhanh (trước chỉ hạng 1), lên cấp |
| Cây tập trung | Lớn dần mượt, đung đưa nhẹ quanh gốc |
| Giảm chuyển động | Mọi hiệu ứng tắt; có test |

**Khởi động nguội** (bản release, máy ảo, 19 lần mỗi bản, đo xen kẽ): trung vị **1246 ms trước → 1210 ms sau**. Không chậm đi (chênh lệch nằm trong nhiễu đo).

## 4. Demo cho hội đồng: khách + kiểm tra nhanh

### Luồng
1. Gia sư (app, trong lớp đang mở) → Công cụ lớp → **Mời khách (mã QR)** → QR + mã 6 số + giờ hết hạn + danh sách khách.
2. Khách quét QR → web `/khach/<mã>` → ghi tên → vào lớp. Không cần tài khoản, không cài app.
3. Khách chỉ được: xem tên lớp/môn/gia sư, thả **Đã hiểu / Chậm lại** (gia sư thấy thông báo), trả lời **kiểm tra nhanh**.
4. Kiểm tra nhanh: đếm ngược 5 s, 20 s mỗi câu, 6 s xem đáp án. Đúng = 100 + tối đa 50 điểm theo tốc độ. Bảng xếp hạng chung học viên + khách ("Tên (khách)"). Top 3 có con dấu "Top 3!" + pháo giấy.

### Giới hạn và bảo mật (chi tiết ADR 0028)
| Mục | Cách làm | Test |
|---|---|---|
| Chỉ gia sư của buổi tạo mời | 401 ẩn danh, 403 học viên, 404 người ngoài (chống IDOR), 400 ngoài giờ phòng | `ClassroomGuestTests` |
| Thời hạn | Mặc định 30 phút, tối đa 120, **không quá giờ đóng phòng**; hết hạn/thu hồi thì token mất hiệu lực, hub báo khách | có |
| Số khách | Mặc định 10, tối đa 30; đủ thì 409 | có |
| Mã đoán được? | Mã 6 số từ `RandomNumberGenerator`; endpoint vào lớp ẩn danh có rate limit theo IP (chung chính sách đăng nhập) | có |
| Token khách | 32 byte ngẫu nhiên, API chỉ giữ băm SHA-256; **không** mở được API REST nào (401) hay hub có đăng nhập; token bịa bị ngắt kết nối | có |
| Tên khách | Gộp khoảng trắng, ≤ 40 ký tự, chặn ký tự điều khiển/định dạng ẩn, luôn thêm "(khách)" | unit |
| Không lộ đáp án | Đáp án chỉ gửi khi câu đã đóng | có |
| Không có | Video/âm thanh, chat, lời giảng, bảng trắng, tài liệu — **khách không thấy video** (cố ý, ADR 0028) | — |

### Lỗi thật tìm ra khi chụp ảnh
Ảnh chụp trạng thái kiểm tra nhanh (`GetLiveQuiz`) về **sau** sự kiện "đã dừng" làm bài kiểm tra chạy lại trên máy khách. Lỗi có ở **cả web lẫn app**. Đã sửa: khi đang ở trạng thái dừng thì giữ trạng thái dừng và thời điểm kết thúc sớm hơn. Mỗi bên có test; test app đỏ trên mã cũ.

### Chạy trên mạng LAN
`demo-local.sh --lan` nay mở cả web (`0.0.0.0:5174`) và đặt `App:WebBaseUrl` = IP LAN, nên link trong QR mở được từ điện thoại. Web build trong Docker dùng `VITE_API_BASE_URL=http://{host}:5081`: `{host}` lấy theo máy đang mở trang (laptop ⇒ localhost, điện thoại ⇒ IP LAN), không phải build lại theo IP. CORS thêm origin IP LAN. Có test `baseUrl.test.ts`.

## 5. Ảnh màn hình (`docs/screenshots/dot-16/`)
- `00`–`02`: logo, màn khởi động, icon adaptive.
- `10`–`15`: trang khách — nhập tên, chờ, đếm ngược, trả lời, xem đáp án, top 3 + pháo giấy; mỗi màn điện thoại 390 px (`dt`) và máy tính 1440 px (`pc`), sáng/tối. Chụp bằng Playwright với API + hub giả.
- `20`: bảng "Mời khách" trên app (ảnh golden), sáng/tối.

Soát ảnh đã sửa: nhãn "(Bạn)" bị cắt trên bảng xếp hạng điện thoại → thành viên nhãn "Bạn"; chữ trên nền vàng mai ở chế độ tối thiếu tương phản → thêm token `--highlight-foreground` (có test ≥ 4,5:1); mã QR chấm tròn (mặc định qr_flutter 4.1) → mô-đun vuông + lề trắng để camera quét chắc hơn.

## Kiểm thử
Chạy trên máy ngày 2026-12-19 sau commit cuối, tất cả **xanh**:

| Phần | Kết quả |
|---|---|
| Backend (Docker) | Unit **2133**, Integration **1143**, AiEval **49** — 0 lỗi (Đợt 15: 2118 / 1137 / 49) |
| Web | lint sạch, `tsc` sạch, vitest **671/671** (Đợt 14: 651) |
| Mobile | `flutter analyze` sạch, `scripts/test.sh` **1201** qua (34 bỏ qua là test ảnh, chạy riêng), ảnh golden **334/334** |
| Script demo | `test-demo-local-speech.sh` qua, `bash -n demo-local.sh`, `docker compose config` hợp lệ |

Test mới của Đợt 16: backend 14 unit + 6 integration (khách) cùng cập nhật test hợp đồng realtime/OpenAPI; web 15 test trang khách + 1 test `baseUrl` + 2 test tương phản; mobile 12 ca hiệu ứng, 4 ca top 3, 5 ca bảng mời khách, 1 ca ảnh chụp kiểm tra nhanh cũ, test icon/splash/widget.

## Chưa làm / hạn chế
- **Chưa thử trên điện thoại thật**, kể cả quét QR bằng camera thật (ảnh QR sinh từ đúng thư viện, đã soát bằng mắt).
- Lời mời khách và kiểm tra nhanh nằm trong bộ nhớ một tiến trình API: khởi động lại API thì mất; chạy nhiều instance cần chuyển sang kho chung (ghi trong ADR 0028).
- GitHub Actions vẫn bị chặn vì thanh toán; mọi test chạy trên máy.
