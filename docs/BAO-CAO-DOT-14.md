# Báo cáo Đợt 14: ổn định trước buổi bảo vệ

Ngày 2026-12-13, nhánh `feat/lop-hoc-tuong-tac`. Đây là đợt dự phòng, làm sau khi xong Đợt 13. Theo yêu cầu, đợt này **không thêm tính năng mới** và chỉ ưu tiên ổn định.

## Tóm tắt

| # | Việc | Kết quả |
|---|---|---|
| 1 | Hiệu năng app | ◐ Đo được thời gian mở app nguội của bản release: trung vị ≈ 1,38 s. **Chưa đo được giật khung**: máy dev hết RAM, Claude Code tự dừng máy ảo và lệnh build. Công cụ đo đã sẵn sàng. Không sửa gì vì chưa có số (mục 1) |
| 2 | Độ phủ test mã Đợt 10–13 | ☑ Nhóm tệp Đợt 10–13: 89,9% → **91,2%**. Toàn bộ `lib`: 89,5% → 90,2%. **Tìm và sửa 1 lỗi thật**: chuông giải lao im lặng khi app ở nền (mục 2) |
| 3 | Dọn mã | ☑ Không còn TODO/FIXME, không cảnh báo analyzer/lint/build, không có tệp Dart chết. Không cần sửa gì (mục 3) |
| 4 | Web theo Vở ô li | ☑ Font và màu đúng trên 6 trang × sáng/tối. Sửa 1 chỗ lệch: lời nhắn viết tay chưa dùng mực tím (mục 4) |
| 5 | Đọc lại báo cáo như giảng viên chấm | ☑ Sửa 9 chỗ, đối chiếu số liệu với mã. Lập danh sách việc nhóm tự bổ sung `docs/bao-cao-do-an/CAN-NHOM-BO-SUNG.md` (mục 5) |

- Không có migration mới, không đổi API.
- Commit gom lại, push một lần ở cuối đợt.

## 1. Hiệu năng app

Chi tiết ở `docs/HIEU-NANG-APP.md`.

- **Mở app nguội** (release LAN x86_64 trên máy ảo, `am start -W`, 6 lần): 1747 / 1521 / 1299 / 1233 / 1409 / 1353 ms, trung vị **≈ 1,38 s**. Máy ảo dùng GPU phần mềm; chưa có số trên điện thoại thật.
- **Giật khung** khi cuộn Khám phá và trong phòng học 1-1 dùng các công cụ đã viết:
  - `integration_test/perf_test.dart` (`watchPerformance`);
  - `test_driver/integration_test.dart`;
  - `demo-e2e.sh --target … --profile`;
  - `TP_LAN_HOST` áp cho bản profile, để bản profile gọi được API HTTP trên máy ảo (có test, đã kiểm bằng bước gộp manifest).
- **Chưa có số giật khung.** Lượt đo đầu đang build bản profile thì hệ thống báo sắp hết RAM: máy ảo khoảng 5,5 GB, Gradle khoảng 1,5 GB, WSL/Docker khoảng 1 GB trên máy 16 GB. Claude Code dừng cả máy ảo lẫn lệnh build. Theo luật đợt, tôi không chạy lại.
- **Không sửa hiệu năng khung hình**, vì sửa khi chưa có số trước/sau là đoán. Các chỗ nên đo đầu tiên (trang Khám phá dựng mọi thẻ trong một `Column`, `ShaderMask` của nền vở ô li) ghi ở `HIEU-NANG-APP.md` §3.

## 2. Độ phủ test (Đợt 10–13)

Đo bằng `scripts/test.sh --coverage` (toàn bộ test mobile, không gồm ảnh golden). "Nhóm Đợt 10–13" là 107 tệp `mobile/lib` đã sửa từ 2026-12-11, không tính tệp sinh tự động; 105 tệp có trong số đo (2 tệp còn lại không có dòng mã thực thi).

| Phạm vi | Trước | Sau |
|---|---|---|
| Toàn bộ `lib` | 89,5% (22501/25141) | **90,2%** (22684/25141) |
| Nhóm tệp Đợt 10–13 | 89,9% (11818/13145) | **91,2%** (11987/13145) |
| `features/classroom` | 87,6% | 89,2% |
| `features/ai` | 85,7% | 88,1% |

| Tệp (phần) | Trước | Sau | Test mới |
|---|---|---|---|
| `classroom/data/break_alerts_plugin.dart` (giải lao) | 7/71 | 70/71 | `break_alerts_plugin_test.dart`, 9 test |
| `classroom/data/lecture_adapters.dart` (lời giảng) | 18/39 | 29/39 | `lecture_adapters_test.dart`, 7 test |
| `ai/presentation/widgets/study_content_views.dart` (tóm tắt, kế hoạch học) | 0/62 | 62/62 | `study_content_views_test.dart`, 4 test |
| `ai/presentation/widgets/markdown_text.dart` (LaTeX, trích dẫn) | 132/151 | 151/151 | `markdown_text_test.dart`, 7 test |
| `core/device/native_alarm.dart` (rung, chuông báo thức) | 11/16 | 16/16 | thêm 2 test |

Phần còn thiếu của `lecture_adapters` là lớp gọi gói `record` (micro thật), không chạy được trong test.

**Lỗi thật tìm ra khi viết test** (commit `760a972`):

- **Hiện tượng:** từ Đợt 10, thông báo **hẹn giờ** của đồng hồ giải lao dùng cấu hình "trong app": im lặng, không toàn màn hình, không lặp chuông. Thông báo hẹn giờ chỉ được đặt khi app ở nền, nên khi máy khoá thì hết giờ giải lao không kêu. Điều này ngược hẳn mục tiêu của bản sửa Đợt 10.
- **Sửa:** dùng `_details(inApp: false)` cho thông báo hẹn giờ.
- **Test:** đỏ trên mã cũ (`silent` = true), xanh sau sửa.
- **Chưa thử** trên điện thoại thật.

## 3. Dọn mã

- Tìm `TODO|FIXME|HACK|XXX` trong `mobile/lib`, `web/src`, `backend/src`: không có.
- `flutter analyze` (toàn bộ mobile), `npm run lint`, build backend: không có cảnh báo.
- Tìm tệp Dart trong `mobile/lib` không được tham chiếu từ `lib`, `test` hay `integration_test`: không có.
- Vì không có gì để dọn, không sửa mã ở mục này.

## 4. Web theo nhận diện Vở ô li

Đã chụp bằng Playwright các trang trang chủ, tìm gia sư, đăng nhập, đăng ký, blog, 404 và hồ sơ gia sư, ở cả chế độ sáng và tối, từ stack demo local. Đọc font thật bằng `getComputedStyle`.

- Font Be Vietnam Pro, nền giấy `rgb(244,246,243)`, bảng đen `rgb(14,22,19)` và màu xanh chính đều đúng.
- Soát tĩnh không có lớp màu Tailwind nằm ngoài token.
- **Lệch:** trích dẫn viết tay Patrick Hand ở trang đăng nhập/đăng ký dùng màu chữ thường, trong khi app dùng **mực tím** (token `--ink` đã có). Đã sửa thành `text-ink` (commit `4d97a03`), có test.
- Ảnh trước/sau ở `docs/screenshots/dot-14/web/`.

## 5. Đọc lại báo cáo đồ án

Commit `cd72802`. Danh sách đầy đủ ở `docs/bao-cao-do-an/CAN-NHOM-BO-SUNG.md`. Đã sửa:

1. Tham chiếu "mục 2.6.5" sai, đúng là §2.5.6.
2. "13 đợt" sửa thành 14 đợt (Đợt 0–13).
3. Tên chế độ trợ giảng sửa theo app.
4. Nguồn kiểm tra nhanh gồm cả tài liệu và bảng trắng.
5. Ngoại lệ HTTP của bản thử LAN ở §3.7.
6. Gộp đoạn lặp ở Chương 5.
7. Ghi rõ "Em chưa hiểu": 3B 0,78, 7B 0,89.
8. Hạn chế thử máy thật: bản arm64 chưa chạy thử.
9. Trích các tài liệu tham khảo [8], [17], [18] chưa được dùng.

Ngoài ra:

- **Đối chiếu với mã và khớp:** 26 ADR, 30 migration, chia đoạn 1500/150, `HoldBack` 40, mô hình thị giác, Whisper `base`, tổng 5 059 test, 332 ảnh golden.
- **Tham chiếu và đường dẫn:** mọi tham chiếu mục và đường dẫn ảnh đều trỏ tới chỗ có thật.
- **Chương 4:** thêm dòng Đợt 14 vào bảng số test.

**Nhóm phải tự bổ sung:**

- trang bìa, lời cảm ơn, lời cam đoan, nhận xét giảng viên;
- thông tin nhóm, ngày;
- khảo sát 3–5 sản phẩm tương tự;
- ngày truy cập của tài liệu trực tuyến;
- định dạng theo mẫu trường, chuyển Mermaid thành ảnh, video demo dự phòng;
- xác nhận mật khẩu trên cloud khác giá trị mẫu trong test.

## 6. Kiểm thử cuối đợt (trên máy)

| Phần | Kết quả |
|---|---|
| Mobile | `flutter analyze` sạch. `scripts/test.sh --coverage`: **1172 xanh** (~33 bỏ qua theo tag); sau đó thêm 1 test gradle, `test/android` 11/11 xanh. Tổng **1173**. Ảnh golden không chạy lại vì giao diện mobile không đổi |
| Web | `npm run lint` sạch; vitest **651/651** (59 tệp) |
| Backend | Không sửa nên không chạy lại; số giữ từ Đợt 13 (Unit 2092, Integration 1137, AiEval 37) |
| Kịch bản demo E2E | Không chạy lại vì máy ảo bị dừng do hết RAM. Bản sửa giải lao không đổi luồng trong app mà kịch bản kiểm |

CI GitHub vẫn bị chặn vì vấn đề thanh toán của tài khoản; bỏ qua theo chỉ dẫn.

## 7. Ghi chú trung thực

- **Ổ C gần đầy.** Có lúc chỉ còn 581 MB trống, khiến lượt đo độ phủ đầu tiên hỏng ("Free up space"). Tôi đã xoá thư mục tạm `flutter_tools.*`, `build/app/intermediates`, `build/test_cache`, `.dart_tool/flutter_build` (3,6 GB) và bản build LAN cũ trong thư mục tạm của phiên. Tất cả đều là tệp build tự sinh lại được. Hiện còn khoảng 8 GB. Nên dọn thêm trước buổi bảo vệ.
- **Thiếu RAM.** Máy ảo, Gradle và Docker không chạy cùng lúc được trên máy 16 GB này. Đo hiệu năng cần chuẩn bị máy như `HIEU-NANG-APP.md` §2.
- **Mật khẩu demo.** Bộ đệm kernel của các lần chạy integration_test (`.dart_tool/flutter_build`) có thể chứa hằng `DEMO_PASSWORD` truyền qua `--dart-define`, nên đã xoá. Lượt đo profile bị dừng trước khi tạo APK. Không in, không ghi log mật khẩu.
- **Chưa thử trên điện thoại thật**, kể cả bản sửa chuông giải lao.
