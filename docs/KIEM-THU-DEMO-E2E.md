# Kiểm thử tự động kịch bản demo trên máy ảo (Đợt 13)

`mobile/integration_test/demo_flow_test.dart` chạy **ứng dụng thật** trên máy ảo Android (hoặc điện thoại cắm cáp), nối với backend và AI local, đi theo `docs/KICH-BAN-DEMO-HOI-DONG.md`.

| # | Bước | Kiểm gì |
|---|---|---|
| 0 | Mở app, đăng xuất phiên cũ nếu có | Màn đầu ổn định, không màn đỏ |
| 1 | Đăng nhập học viên `minhanh.nguyen` | Thanh tab, lời chào "Hôm nay học gì?" |
| 2 | Trợ giảng → Gợi ý gia sư bằng câu tự nhiên | Có ít nhất một gia sư "Phù hợp vì…" (embedding cục bộ) |
| 3 | Dọn lịch "Chờ thanh toán" cũ → hồ sơ cô Lan → đặt lịch 3 bước → thanh toán | Ví đủ: "Thanh toán thành công". Ví không đủ: trang cổng giả lập **tải được** (không còn "Không tải được trang thanh toán."), thoát cổng, rồi huỷ lịch vừa tạo để lần sau chạy lại được |
| 4 | Lịch học → "Vào lớp" (nếu phòng 1-1 đang mở) | Sảnh → phòng → thả "Đã hiểu" → rời lớp |
| 5 | Trợ giảng: hỏi `Giải x^2 - 5x + 6 = 0` | Trả lời streaming xong, công thức hiện `x²` |
| 6 | Chụp bài tập → "Hoặc gõ đề bài" | Có gợi ý bước 1 và nút "Gợi ý tiếp" |
| 7 | Ôn tập → bài ôn mẫu của buổi Toán | Lật thẻ, chấm "Đã nhớ" |
| 8 | Học tập trung | Bắt đầu, bỏ cuộc, "Cây đã héo" |
| 9 | Đăng xuất → đăng nhập gia sư `lan.nguyen` | Trang chủ "Hôm nay dạy gì nào?" |
| 10 | Tài khoản → Lớp học nhóm → Vào lớp | Sảnh "Phòng học đã mở" → vào phòng |
| 11 | Công cụ lớp → Đồng hồ giải lao `1 / 1 · thử nhanh` | Đồng hồ chạy |
| 12 | Công cụ lớp → Kiểm tra nhanh | AI soạn được "Câu 1/…" từ lời giảng hoặc tài liệu; dừng; dừng đồng hồ; rời lớp |

## Chạy bằng một lệnh

```bash
# 1) Stack demo local, mới reset để phòng 1-1 và lớp nhóm đang mở
#    (mở sau 16 phút; thêm --fast để AI 3B trả lời nhanh)
infra/scripts/demo-local.sh --reset --start-in 16 --fast

# 2) Khởi động máy ảo (Android Studio > Device Manager), đợi 16 phút rồi:
mobile/scripts/demo-e2e.sh
```

Script `demo-e2e.sh`:

- Kiểm API `http://localhost:5081/health` và kiểm có thiết bị trong `adb devices`.
- Cấp sẵn quyền CAMERA, RECORD_AUDIO, POST_NOTIFICATIONS bằng `adb shell pm grant`, cả sau khi Flutter cài APK mới. Lý do: hộp thoại quyền là của hệ điều hành, `integration_test` không bấm được.
- Đọc mật khẩu tài khoản demo từ tệp env cục bộ, mặc định `C:/DoAn/keys/demo-local.env` (đổi bằng `DEMO_ENV_FILE`), **trong một subshell**, rồi truyền thẳng vào `--dart-define=DEMO_PASSWORD`. Mật khẩu không nằm trong mã nguồn, không in ra và không ghi log. Logger HTTP của app chỉ in URI, không in thân yêu cầu; đã kiểm log của các lần chạy không chứa chuỗi mật khẩu.

Tham số:

- `--device <id>`: chọn thiết bị.
- `--api <url>`: mặc định `http://10.0.2.2:5081`, là địa chỉ máy host nhìn từ máy ảo.
- `--health <url>`: địa chỉ kiểm sức khoẻ API, nhìn từ máy host. Mặc định `http://localhost:5081/health`.
- Biến `DEMO_AI_TIMEOUT_SECONDS` (mặc định 240): thời gian chờ mỗi câu trả lời AI.

Thử giống APK cài cho điện thoại thật, tức app gọi API qua IP LAN thay vì `10.0.2.2`:

```bash
infra/scripts/demo-local.sh --reset --lan --fast --start-in 16
mobile/scripts/demo-e2e.sh --api http://<IP LAN>:5081 --health http://<IP LAN>:5081/health
```

Chạy mất khoảng 5–15 phút, tuỳ mô hình (7B hay 3B) và GPU.

## Đọc kết quả

- Log in từng bước dạng `▶ KỊCH BẢN: …`.
- Khi hỏng, test in `Hết Ns mà chưa thấy <điều chờ>` kèm danh sách chữ đang có trên màn (`── Màn hình lúc hỏng …`), đủ để biết dừng ở màn nào.
- Test chờ theo điều kiện, không dùng `pumpAndSettle`, vì app có hoạt ảnh lặp (con trỏ chạy chữ, vòng chờ).

## Lỗi kịch bản đã tìm ra

| Lỗi | Nguyên nhân | Sửa |
|---|---|---|
| Máy ảo: thanh toán qua cổng giả lập báo "Không tải được trang thanh toán." | Backend phát URL theo `Payments:Simulator:BaseUrl`, mà stack demo đặt thành `http://localhost:5081` (biến `APP_PUBLIC_HOST`); trong máy ảo `localhost` là chính máy ảo. Bộ kiểm URL coi `localhost` và `10.0.2.2` là cùng máy chủ nên cho qua, nhưng WebView mở sai máy | `paymentLoadUri()` đổi host sang host của API khi URL là cùng origin qua bí danh loopback; URL VNPay thật giữ nguyên. Có unit test và widget test |
| APK test trỏ IP LAN (`GiaSuViet-test.apk`): WebView thanh toán báo "Không tải được trang thanh toán." | `network_security_config` của bản debug chỉ cho phép HTTP thường tới `10.0.2.2` và `localhost`. dio (dart:io) không theo cấu hình này nên API vẫn chạy, còn WebView bị Android chặn tới `http://<IP LAN>`. Đã tái hiện lỗi (test đỏ) bằng `--api http://192.168.1.7:5081` với cấu hình cũ | Bản debug cho phép HTTP thường tới mọi host (`base-config`); bản release không đổi, chỉ dùng HTTPS. Test ở `test/android/network_security_config_test.dart` |
| Icon app và màn khởi động hiện logo Flutter mặc định | `mipmap-*/ic_launcher.png` chưa được thay từ lúc khởi tạo dự án | Sinh lại từ `BrandMark` bằng `test/tools/launcher_icon_test.dart`. Test `test/android/launcher_icon_test.dart` kiểm màu nền |

## Giới hạn

- Không bấm được bên trong WebView, nên chỉ kiểm cổng giả lập *tải được*, chưa bấm "Thanh toán thành công" trong trang. Luồng IPN đã có integration test ở backend và E2E Playwright ở web.
- Không kiểm âm thanh hay video thật. Máy ảo dùng camera giả và micro im lặng, nên kiểm tra nhanh dùng tài liệu của buổi khi chưa có lời giảng.
- Phụ thuộc giờ mở phòng: phòng 1-1 và lớp nhóm chỉ mở trong khoảng hẹn của lần `--reset --start-in N`. Ngoài khoảng đó, bước 4 được bỏ qua (có ghi log), còn bước 10 hỏng với thông báo rõ.
