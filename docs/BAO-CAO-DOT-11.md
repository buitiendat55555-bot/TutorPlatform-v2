# Báo cáo Đợt 11 — Làm lại giao diện app: nhận diện "Vở ô li"

- Ngày: 2026-12-12, nhánh `feat/lop-hoc-tuong-tac` (không merge, không deploy, không đụng Neon/Render/Cloudflare)
- Lý do: thầy hướng dẫn nhận xét giao diện app "đơn giản, chưa đẹp"
- Quyết định thiết kế: `docs/adr/0026-nhan-dien-vo-o-li.md`; chi tiết token: `docs/design/DINH-HUONG-GIAO-DIEN.md`
- **Không đổi logic, API, provider hay migration.** Chỉ đổi giao diện; widget test chỉ sửa cách tìm phần tử khi phần tử nằm thấp hơn (cuộn tới).

## 1. Ý tưởng
Cuốn vở ô li của học sinh Việt Nam:
- Nền giấy kẻ ô có lề đỏ ở dải đầu các màn chính. Chế độ tối là "bảng đen" xanh thẫm, không chỉ đảo màu.
- Lời nhắn viết tay mực tím (Patrick Hand), ví dụ "Hôm nay học gì?", "Cất điện thoại, mở vở ra!".
- Xanh bảng làm màu chính, vàng mai làm điểm nhấn. Một họ chữ Be Vietnam Pro (bỏ serif Lora).
- Thẻ và nút có "mép dày" phía dưới thay cho bóng mờ; nút lún xuống khi nhấn.
- Mỗi màn có một đồ vật giấy quen thuộc làm điểm nhớ: ô ngày kiểu lịch bloc (Chủ nhật đỏ), **vé học** có đường xé răng cưa ở bước đặt lịch, thẻ ghi nhớ kẻ dòng có vạch đỏ, **con dấu "lời phê"** bút đỏ + pháo giấy khi hoàn thành phiên tập trung và khi thắng kiểm tra nhanh.
- Minh hoạ trạng thái rỗng/lỗi vẽ bằng `CustomPainter`: không ảnh, không gói ngoài, chạy offline.

## 2. Đã làm (theo thứ tự hội đồng xem)
| Commit | Nội dung |
|---|---|
| `ee64f85` | Bộ ảnh golden "trước" 27 màn × sáng/tối ở 360dp |
| `4cbec2d` | Tài liệu định hướng giao diện |
| `d030e94` | Hệ thống thiết kế: token màu/chữ mới, nút mép dày, bộ minh hoạ, logo, `PaperCard`, `NotebookBackground`, `HandNote`, `CelebrationStamp`, `ConfettiBurst` |
| `c877ecc` | Trang chủ học viên/gia sư, thẻ gia sư, lịch bloc, thẻ hero (token `hero` riêng cho chế độ tối) |
| `aac8efd` | Hồ sơ gia sư (đầu trang giấy ô li, ảnh Hero, dải 3 thông số) và màn tìm gia sư (thanh kết quả + nút lọc) |
| `38e01b2` | Đặt lịch: tóm tắt dạng vé học, đồng hồ giữ chỗ dạng viên đổi màu khi sắp hết |
| `626c033` | Trợ giảng AI dạng lưới công cụ; học tập trung có cây trên giấy ô li và con dấu "Xong!" |
| `29fe022`, `005e70a` | Phòng học: nút điều khiển, khung video, đồng hồ giải lao dạng vòng, kiểm tra nhanh thẻ A/B/C/D + bảng xếp hạng + con dấu "Giỏi lắm!", sảnh chờ, lớp nhóm |
| `da186f7` | Thẻ ôn kiểu thẻ ghi nhớ, tài khoản có dải ô li, hàng lối vào dùng chung `EntryRow` |
| `9ed4cdc` | Thẻ số dư ví kiểu hero, bài ôn dùng thẻ giấy, bỏ nhãn chữ hoa |
| `ec22428`, `7e410e3` | Test màn nhỏ, bộ ảnh "sau", cập nhật toàn bộ ảnh golden cũ |
| `97470d0` | ADR 0026, cập nhật skill `ui-design-system` |
| `19925df`, `8a52766` | Web: chỉ đồng bộ màu, font (bỏ Lora, thêm Be Vietnam Pro 800 + Patrick Hand), logo/favicon cùng hình với app |
| `1b44c1b` | Ảnh máy ảo |

## 3. Ảnh trước / sau (golden 360dp)
Ảnh đầy đủ: `docs/screenshots/dot-11/truoc/` và `docs/screenshots/dot-11/sau/`.

| Màn | Sáng — trước | Sáng — sau | Tối — trước | Tối — sau |
|---|---|---|---|---|
| Màn khởi động | <img src="screenshots/dot-11/truoc/01-khoi-dong-sang.png" width="160"> | <img src="screenshots/dot-11/sau/01-khoi-dong-sang.png" width="160"> | <img src="screenshots/dot-11/truoc/01-khoi-dong-toi.png" width="160"> | <img src="screenshots/dot-11/sau/01-khoi-dong-toi.png" width="160"> |
| Trang chủ (khách) | <img src="screenshots/dot-11/truoc/02-khach-trang-chu-sang.png" width="160"> | <img src="screenshots/dot-11/sau/02-khach-trang-chu-sang.png" width="160"> | <img src="screenshots/dot-11/truoc/02-khach-trang-chu-toi.png" width="160"> | <img src="screenshots/dot-11/sau/02-khach-trang-chu-toi.png" width="160"> |
| Đăng nhập | <img src="screenshots/dot-11/truoc/03-dang-nhap-sang.png" width="160"> | <img src="screenshots/dot-11/sau/03-dang-nhap-sang.png" width="160"> | <img src="screenshots/dot-11/truoc/03-dang-nhap-toi.png" width="160"> | <img src="screenshots/dot-11/sau/03-dang-nhap-toi.png" width="160"> |
| Đăng ký | <img src="screenshots/dot-11/truoc/04-dang-ky-sang.png" width="160"> | <img src="screenshots/dot-11/sau/04-dang-ky-sang.png" width="160"> | <img src="screenshots/dot-11/truoc/04-dang-ky-toi.png" width="160"> | <img src="screenshots/dot-11/sau/04-dang-ky-toi.png" width="160"> |
| Trang chủ học viên | <img src="screenshots/dot-11/truoc/05-hoc-vien-trang-chu-sang.png" width="160"> | <img src="screenshots/dot-11/sau/05-hoc-vien-trang-chu-sang.png" width="160"> | <img src="screenshots/dot-11/truoc/05-hoc-vien-trang-chu-toi.png" width="160"> | <img src="screenshots/dot-11/sau/05-hoc-vien-trang-chu-toi.png" width="160"> |
| Trang chủ gia sư | <img src="screenshots/dot-11/truoc/06-gia-su-trang-chu-sang.png" width="160"> | <img src="screenshots/dot-11/sau/06-gia-su-trang-chu-sang.png" width="160"> | <img src="screenshots/dot-11/truoc/06-gia-su-trang-chu-toi.png" width="160"> | <img src="screenshots/dot-11/sau/06-gia-su-trang-chu-toi.png" width="160"> |
| Tìm gia sư | <img src="screenshots/dot-11/truoc/07-tim-gia-su-sang.png" width="160"> | <img src="screenshots/dot-11/sau/07-tim-gia-su-sang.png" width="160"> | <img src="screenshots/dot-11/truoc/07-tim-gia-su-toi.png" width="160"> | <img src="screenshots/dot-11/sau/07-tim-gia-su-toi.png" width="160"> |
| Hồ sơ gia sư | <img src="screenshots/dot-11/truoc/08-ho-so-gia-su-sang.png" width="160"> | <img src="screenshots/dot-11/sau/08-ho-so-gia-su-sang.png" width="160"> | <img src="screenshots/dot-11/truoc/08-ho-so-gia-su-toi.png" width="160"> | <img src="screenshots/dot-11/sau/08-ho-so-gia-su-toi.png" width="160"> |
| Đặt lịch: chọn giờ | <img src="screenshots/dot-11/truoc/09-dat-lich-chon-gio-sang.png" width="160"> | <img src="screenshots/dot-11/sau/09-dat-lich-chon-gio-sang.png" width="160"> | <img src="screenshots/dot-11/truoc/09-dat-lich-chon-gio-toi.png" width="160"> | <img src="screenshots/dot-11/sau/09-dat-lich-chon-gio-toi.png" width="160"> |
| Đặt lịch: xem lại (vé học) | <img src="screenshots/dot-11/truoc/10-dat-lich-xem-lai-sang.png" width="160"> | <img src="screenshots/dot-11/sau/10-dat-lich-xem-lai-sang.png" width="160"> | <img src="screenshots/dot-11/truoc/10-dat-lich-xem-lai-toi.png" width="160"> | <img src="screenshots/dot-11/sau/10-dat-lich-xem-lai-toi.png" width="160"> |
| Thanh toán | <img src="screenshots/dot-11/truoc/11-thanh-toan-sang.png" width="160"> | <img src="screenshots/dot-11/sau/11-thanh-toan-sang.png" width="160"> | <img src="screenshots/dot-11/truoc/11-thanh-toan-toi.png" width="160"> | <img src="screenshots/dot-11/sau/11-thanh-toan-toi.png" width="160"> |
| Lịch học | <img src="screenshots/dot-11/truoc/12-lich-hoc-sang.png" width="160"> | <img src="screenshots/dot-11/sau/12-lich-hoc-sang.png" width="160"> | <img src="screenshots/dot-11/truoc/12-lich-hoc-toi.png" width="160"> | <img src="screenshots/dot-11/sau/12-lich-hoc-toi.png" width="160"> |
| Phòng học: sảnh chờ | <img src="screenshots/dot-11/truoc/13-phong-hoc-sanh-sang.png" width="160"> | <img src="screenshots/dot-11/sau/13-phong-hoc-sanh-sang.png" width="160"> | <img src="screenshots/dot-11/truoc/13-phong-hoc-sanh-toi.png" width="160"> | <img src="screenshots/dot-11/sau/13-phong-hoc-sanh-toi.png" width="160"> |
| Phòng học 1-1 | <img src="screenshots/dot-11/truoc/14-phong-hoc-video-sang.png" width="160"> | <img src="screenshots/dot-11/sau/14-phong-hoc-video-sang.png" width="160"> | <img src="screenshots/dot-11/truoc/14-phong-hoc-video-toi.png" width="160"> | <img src="screenshots/dot-11/sau/14-phong-hoc-video-toi.png" width="160"> |
| Phòng học: đồng hồ, phản hồi | <img src="screenshots/dot-11/truoc/15-phong-hoc-dong-ho-phan-hoi-sang.png" width="160"> | <img src="screenshots/dot-11/sau/15-phong-hoc-dong-ho-phan-hoi-sang.png" width="160"> | <img src="screenshots/dot-11/truoc/15-phong-hoc-dong-ho-phan-hoi-toi.png" width="160"> | <img src="screenshots/dot-11/sau/15-phong-hoc-dong-ho-phan-hoi-toi.png" width="160"> |
| Giải lao | <img src="screenshots/dot-11/truoc/15b-phong-hoc-giai-lao-sang.png" width="160"> | <img src="screenshots/dot-11/sau/15b-phong-hoc-giai-lao-sang.png" width="160"> | <img src="screenshots/dot-11/truoc/15b-phong-hoc-giai-lao-toi.png" width="160"> | <img src="screenshots/dot-11/sau/15b-phong-hoc-giai-lao-toi.png" width="160"> |
| Lời giảng | <img src="screenshots/dot-11/truoc/16-phong-hoc-loi-giang-sang.png" width="160"> | <img src="screenshots/dot-11/sau/16-phong-hoc-loi-giang-sang.png" width="160"> | <img src="screenshots/dot-11/truoc/16-phong-hoc-loi-giang-toi.png" width="160"> | <img src="screenshots/dot-11/sau/16-phong-hoc-loi-giang-toi.png" width="160"> |
| Kiểm tra nhanh | <img src="screenshots/dot-11/truoc/17-kiem-tra-nhanh-sang.png" width="160"> | <img src="screenshots/dot-11/sau/17-kiem-tra-nhanh-sang.png" width="160"> | <img src="screenshots/dot-11/truoc/17-kiem-tra-nhanh-toi.png" width="160"> | <img src="screenshots/dot-11/sau/17-kiem-tra-nhanh-toi.png" width="160"> |
| Lớp nhóm | <img src="screenshots/dot-11/truoc/18-lop-nhom-luoi-video-sang.png" width="160"> | <img src="screenshots/dot-11/sau/18-lop-nhom-luoi-video-sang.png" width="160"> | <img src="screenshots/dot-11/truoc/18-lop-nhom-luoi-video-toi.png" width="160"> | <img src="screenshots/dot-11/sau/18-lop-nhom-luoi-video-toi.png" width="160"> |
| Trợ giảng AI | <img src="screenshots/dot-11/truoc/19-tro-giang-danh-sach-sang.png" width="160"> | <img src="screenshots/dot-11/sau/19-tro-giang-danh-sach-sang.png" width="160"> | <img src="screenshots/dot-11/truoc/19-tro-giang-danh-sach-toi.png" width="160"> | <img src="screenshots/dot-11/sau/19-tro-giang-danh-sach-toi.png" width="160"> |
| Trợ giảng: hội thoại | <img src="screenshots/dot-11/truoc/20-tro-giang-hoi-thoai-sang.png" width="160"> | <img src="screenshots/dot-11/sau/20-tro-giang-hoi-thoai-sang.png" width="160"> | <img src="screenshots/dot-11/truoc/20-tro-giang-hoi-thoai-toi.png" width="160"> | <img src="screenshots/dot-11/sau/20-tro-giang-hoi-thoai-toi.png" width="160"> |
| Chụp bài tập | <img src="screenshots/dot-11/truoc/21-chup-bai-goi-y-sang.png" width="160"> | <img src="screenshots/dot-11/sau/21-chup-bai-goi-y-sang.png" width="160"> | <img src="screenshots/dot-11/truoc/21-chup-bai-goi-y-toi.png" width="160"> | <img src="screenshots/dot-11/sau/21-chup-bai-goi-y-toi.png" width="160"> |
| Học tập trung | <img src="screenshots/dot-11/truoc/22-tap-trung-sang.png" width="160"> | <img src="screenshots/dot-11/sau/22-tap-trung-sang.png" width="160"> | <img src="screenshots/dot-11/truoc/22-tap-trung-toi.png" width="160"> | <img src="screenshots/dot-11/sau/22-tap-trung-toi.png" width="160"> |
| Thẻ ôn | <img src="screenshots/dot-11/truoc/23-the-on-sang.png" width="160"> | <img src="screenshots/dot-11/sau/23-the-on-sang.png" width="160"> | <img src="screenshots/dot-11/truoc/23-the-on-toi.png" width="160"> | <img src="screenshots/dot-11/sau/23-the-on-toi.png" width="160"> |
| Bài ôn buổi học | <img src="screenshots/dot-11/truoc/24-bai-on-sang.png" width="160"> | <img src="screenshots/dot-11/sau/24-bai-on-sang.png" width="160"> | <img src="screenshots/dot-11/truoc/24-bai-on-toi.png" width="160"> | <img src="screenshots/dot-11/sau/24-bai-on-toi.png" width="160"> |
| Tài khoản | <img src="screenshots/dot-11/truoc/25-tai-khoan-sang.png" width="160"> | <img src="screenshots/dot-11/sau/25-tai-khoan-sang.png" width="160"> | <img src="screenshots/dot-11/truoc/25-tai-khoan-toi.png" width="160"> | <img src="screenshots/dot-11/sau/25-tai-khoan-toi.png" width="160"> |
| Ví | <img src="screenshots/dot-11/truoc/26-vi-sang.png" width="160"> | <img src="screenshots/dot-11/sau/26-vi-sang.png" width="160"> | <img src="screenshots/dot-11/truoc/26-vi-toi.png" width="160"> | <img src="screenshots/dot-11/sau/26-vi-toi.png" width="160"> |

### Máy ảo (APK debug thật, tài khoản gia sư demo)
`docs/screenshots/dot-11/sau/may-ao/`: 5 tab gia sư (tổng quan, lịch dạy, tin nhắn, ví, tài khoản) × sáng/tối. Chế độ tối bật bằng `adb shell cmd uimode night yes`. Font, nền ô li, chữ viết tay, thẻ hero và minh hoạ hiện đúng như ảnh golden.

<img src="screenshots/dot-11/sau/may-ao/gia-su-tong-quan-sang.png" width="200"> <img src="screenshots/dot-11/sau/may-ao/gia-su-tong-quan-toi.png" width="200"> <img src="screenshots/dot-11/sau/may-ao/gia-su-lich-day-sang.png" width="200">

### Web (chỉ đồng bộ màu, font, logo)
`docs/screenshots/dot-11/web/`: trang chủ, đăng nhập, tìm gia sư, hồ sơ gia sư ở 1440 và 390px, sáng/tối; trang `/_design`; logo phóng to.

## 4. Kiểm tra chất lượng
| Hạng mục | Kết quả |
|---|---|
| `flutter analyze` | Không có lỗi |
| Test mobile toàn bộ (`scripts/test.sh`) | 1086 test chạy, 1085 qua. Test còn lại (`chat_thread_controller_test`, mã Đợt 10, không bị sửa) lỗi một lần do máy tải nặng; chạy riêng 3 lần đều qua |
| Ảnh golden (`--tags screenshots`) | 328 qua; mọi ảnh cũ đã cập nhật theo giao diện mới |
| Màn nhỏ 360×800, chữ 1.3 | `small_screen_test.dart` 10/10 (sáng + tối, font thật); cả 27 màn của bộ ảnh Đợt 11 chạy lại với `SHOT_TEXT_PCT=130`: không tràn |
| Tương phản WCAG AA | `contrast_test.dart` thêm cặp chữ trên thẻ hero; web thêm 2 test tương phản; axe trên 5 trang web × 2 chế độ: 0 vi phạm |
| Chuỗi tiếng Việt hard-code | `no_hardcoded_strings_test` qua; chuỗi mới vào ARB |
| Web | `npm run lint` sạch; vitest 58 file, 650/650 |
| Backend | Không sửa dòng nào; CI chạy lại |
| Review mã (tác tử `code-reviewer`) | Không có lỗi nghiêm trọng, không chỗ nào chạm logic. Đã sửa: icon môn học bắt nhầm chuỗi con (có test), minh hoạ đăng nhập không ẩn khi bàn phím mở, `Semantics` lồng thừa, chú thích web lỗi thời. Ghi lại ở mục 5 |

## 5. Còn lại / chưa ưng (trung thực)
- **Máy ảo mới chụp tài khoản gia sư.** Dữ liệu demo theo thời gian tương đối đã cũ nên lịch dạy trống. Không đăng nhập học viên vì mật khẩu demo nằm trong thư mục khoá, mà luật đợt này cấm đọc thư mục đó. Các màn học viên được kiểm bằng ảnh golden 360dp.
- **Chưa thử trên điện thoại thật.**
- Phòng học nhóm phía gia sư: tiêu đề phòng dài vẫn bị cắt "…". Bảng trắng giữ màu giấy riêng (`boardPaper`), chưa theo giấy ô li.
- Con dấu `CelebrationStamp` có một vệt nâu nhỏ ở góc trên trái chữ "Giỏi lắm!" (thấy trong ảnh golden kiểm tra nhanh), chưa sửa.
- Chạm vào thẻ chỉ có hiệu ứng lún (thu nhỏ), không có gợn sóng (ripple) vì thẻ đục che lớp mực. Người bật "giảm chuyển động" gần như không thấy phản hồi chạm.
- Ô "Hành động nhanh" ở trang chủ để 1 dòng: chữ rất to có thể bị cắt "…" (không tràn).
- Web: tiêu đề cột chân trang và nhãn ô thông số vẫn viết hoa; trích dẫn blog in nghiêng giả (không tải bản nghiêng); `bg-ruled` chưa dùng `--grid-line`.
- Không có màn onboarding nhiều trang: app mở bằng màn khởi động có thương hiệu rồi vào trang chủ khách/đăng nhập có minh hoạ.

## 6. Bàn giao
- APK debug (đã kiểm chuỗi địa chỉ trong gói):
  - `C:\DoAn\GiaSuViet-test.apk` → `http://10.12.95.67:5081` (IP Wi-Fi hiện tại, cần chạy `demo-local.sh --lan` khi thử bằng điện thoại).
  - `C:\DoAn\GiaSuViet-emulator.apk` → `http://10.0.2.2:5081`.
- Không có migration mới, không đổi API. PR nháp #43: CI chạy lại sau mỗi lần push, không merge.
- Stack demo đã dừng bằng `infra/scripts/demo-local.sh --down` (giữ dữ liệu), máy ảo đã tắt.
