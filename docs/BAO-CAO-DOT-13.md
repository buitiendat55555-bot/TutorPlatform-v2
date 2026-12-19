# Báo cáo Đợt 13 — Kiểm thử tự động kịch bản demo, bản release thử LAN, bản nháp báo cáo đồ án

- **Thời gian và phạm vi:** 2026-12-12 → 13, nhánh `feat/lop-hoc-tuong-tac`. Không merge, không deploy, không động tới Neon, Render hay Cloudflare.
- **Mật khẩu demo:** script chỉ đọc `C:\DoAn\keys\demo-local.env` trong một subshell rồi truyền thẳng vào `--dart-define` hoặc `adb input`. Mật khẩu không in, không ghi log, không commit. Đã kiểm log của mọi lần chạy kịch bản: không tệp nào chứa mật khẩu. Không đọc tệp nào khác trong `C:\DoAn\keys`.
- **Không có migration mới, không đổi API backend.**

## Tóm tắt

| Việc | Kết quả |
|---|---|
| 1. Kiểm thử tự động kịch bản demo | `integration_test` chạy 12 bước kịch bản hội đồng trên máy ảo bằng một lệnh, **xanh toàn bộ**. Tìm ra và sửa **4 lỗi thật** |
| 2. Bản release thử LAN | Build và chạy trên máy ảo. **Không có lỗi chỉ xảy ra ở release.** APK arm64 giảm từ **109,7 MB xuống 19,6 MB** |
| 3. Kịch bản demo và README | Cập nhật theo giao diện Vở ô li, có ảnh mới |
| 4. Bản nháp báo cáo đồ án | 5 chương ở `docs/bao-cao-do-an/`, sơ đồ Mermaid, số liệu lấy từ các báo cáo đợt |
| 5. Slide bảo vệ | `docs/bao-cao-do-an/SLIDE-BAO-VE.md`: 14 slide và 15 câu hỏi có gợi ý trả lời |
| 6. Test toàn bộ, APK, báo cáo | Xanh toàn bộ trên máy. CI GitHub bị chặn do vấn đề thanh toán của tài khoản (bỏ qua, ghi lại). Đã build 2 APK debug theo IP 192.168.1.7 |
| Thêm theo yêu cầu | Quét bí mật toàn bộ lịch sử git: **AN TOÀN ĐỂ PUBLIC** (`docs/QUET-BI-MAT.md`). Viết quy trình khi GitHub Actions hết phút (`docs/KE-HOACH-GOP-MAIN.md` §7) |

## 1. Kiểm thử tự động kịch bản demo

- **Mã:** `mobile/integration_test/demo_flow_test.dart` cùng trình điều khiển `integration_test/support/demo_driver.dart`.
- **Cách chạy:** một lệnh `mobile/scripts/demo-e2e.sh [--api URL --health URL]`.
- **Tài liệu:** `docs/KIEM-THU-DEMO-E2E.md`.

Kịch bản đi qua app thật, nối với backend và AI chạy cục bộ:

1. đăng nhập học viên;
2. trang chủ;
3. gợi ý gia sư bằng câu tự nhiên;
4. hồ sơ, đặt lịch 3 bước, thanh toán bằng ví hoặc cổng giả lập;
5. phòng học 1-1 và thả cảm xúc "Đã hiểu";
6. trợ giảng (streaming, công thức);
7. chụp bài (gõ đề), gợi ý từng bước;
8. bài ôn mẫu, lật thẻ;
9. học tập trung, bỏ cuộc thì cây héo;
10. đăng nhập gia sư vào lớp nhóm, ghi đề lên bảng trắng, đồng hồ giải lao, kiểm tra nhanh do AI soạn, rời lớp.

Kịch bản chờ theo điều kiện, không dùng `pumpAndSettle`. Khi hỏng, test in danh sách chữ đang có trên màn hình. Script tự cấp quyền camera, micro và thông báo bằng `adb`, vì test không bấm được hộp thoại của hệ điều hành.

**Lần chạy cuối** (2026-12-13, 08:41) xanh toàn bộ (`+1: All tests passed!`) sau 5 phút 23 giây:

- máy ảo `GiaSuViet` chạy `-memory 2048`;
- stack chạy `demo-local.sh --reset --lan --fast --start-in 16`, dùng model 3B;
- app trỏ `http://192.168.1.7:5081`, giống APK cho điện thoại.

Trước khi xanh, kịch bản đã chạy khoảng 19 lượt. Phần lớn là chỉnh chính test: nút icon chỉ có tooltip, tab của lớp nhóm, giờ mở phòng. Bốn lỗi thật của app được tìm ra như sau:

| # | Lỗi | Nguyên nhân | Sửa và test |
|---|---|---|---|
| 1 | Máy ảo: trang cổng thanh toán giả lập báo "Không tải được trang thanh toán." | Backend phát URL `http://localhost:5081/...`; trong máy ảo, `localhost` là chính máy ảo | `paymentLoadUri()` đổi host sang host của API. Có unit test và widget test |
| 2 | APK debug trỏ IP LAN (`GiaSuViet-test.apk` cũ): WebView thanh toán bị chặn | `network_security_config` bản debug chỉ cho HTTP thường tới `10.0.2.2` và `localhost`. dio không theo cấu hình này nên API vẫn chạy, chỉ WebView hỏng. Đã tái hiện lỗi (test đỏ) bằng kịch bản với `--api http://192.168.1.7:5081` | Bản debug cho HTTP thường mọi host; manifest release không đổi. Có `test/android/network_security_config_test.dart` |
| 3 | Icon app và màn khởi động Android 12+ là logo Flutter mặc định | `mipmap-*/ic_launcher.png` chưa được thay từ lúc khởi tạo dự án | Sinh 5 mật độ từ `BrandMark` bằng `test/tools/launcher_icon_test.dart` (tag `tool`). Test `launcher_icon_test.dart` kiểm nền xanh bảng, đỏ với icon cũ |
| 4 | Gia sư bấm "Thêm" chữ lên bảng trắng thì màn đỏ ("TextEditingController was used after being disposed") | Hộp thoại huỷ controller ngay khi `showDialog` trả về, trong lúc TextField vẫn còn dựng trong hiệu ứng đóng | Tách thành `BoardTextDialog` (StatefulWidget, huỷ controller trong `dispose`). Có `whiteboard_text_dialog_test.dart`, 2 test, đỏ với mã cũ |

Kịch bản cũng cho thấy một giới hạn của môi trường thử, không phải lỗi. Máy ảo không có micro thật nên lớp nhóm không có lời giảng. Lớp nhóm lại không có tài liệu, nên kiểm tra nhanh trả "Chưa soạn được câu hỏi" kèm hướng dẫn; đây là hành vi đúng. Kịch bản cho gia sư ghi đề lên bảng trắng và lưu bảng trước, đúng như cách làm lúc demo, và AI soạn câu hỏi từ chữ trên bảng.

## 2. Bản release thử LAN

- **Cấu hình Gradle:** `TP_LAN_HOST=<IPv4 nội bộ>` (IP khác bị từ chối). Gradle sinh `network_security_config` chỉ cho HTTP thường tới đúng IP đó và `10.0.2.2`. Package là `vn.edu.tutorplatform.lan`, nhãn "Gia Sư Việt LAN", cài song song với bản thường.
- **Cờ trong app:** `--dart-define=LAN_TEST=true` cho phép `http://` tới IP nội bộ ở bản release. Bản release thường vẫn bắt buộc HTTPS.
- **Script:** `mobile/scripts/build-lan-release-apk.sh <IP>`, gồm tách theo ABI, R8 và làm rối mã Dart (symbol để riêng). Khoá ký thử do người chạy tự cung cấp qua `TP_SIGNING_ENV`. Script **không** đọc khoá phát hành thật.
- **Không build bản trỏ cloud.**

**Thử trên máy ảo** với bản x86_64, không cấp quyền trước:

- đăng nhập;
- trợ giảng streaming;
- đặt lịch rồi thanh toán qua WebView cổng giả lập, tới màn "Thanh toán thành công";
- hộp thoại xin quyền camera và micro của hệ điều hành;
- phòng 1-1 và lớp nhóm có WebRTC (camera giả hiện hình);
- đồng hồ giải lao `1 / 1`: xin quyền thông báo, và thông báo "Đến giờ giải lao" hiện đúng khi hết giờ học.

Logcat (cả bộ đệm `crash`) không có crash, `ClassNotFoundException`, `MissingPluginException` hay lỗi Gson của R8. Không có màn xám. **Không tìm thấy lỗi nào chỉ xảy ra ở bản release.** Chỉ có log `AppOps attributionTag` của hệ thống, vô hại. Ảnh chụp ở `docs/screenshots/dot-13/release-lan/` (9 ảnh).

**Dung lượng APK:**

| Bản | arm64-v8a | armeabi-v7a | x86_64 |
|---|---|---|---|
| Debug, gộp 3 ABI | 208,6 MB (một tệp) | | |
| Release gộp 3 ABI, R8 mặc định của Flutter | 109,7 MB (một tệp) | | |
| Release tách ABI, làm rối mã Dart | 38,3 MB | 31,0 MB | 43,5 MB |
| Thêm nén thư viện native (`packaging.jniLibs.useLegacyPackaging`) | **19,6 MB** | **17,7 MB** | **20,8 MB** |
| Debug sau khi nén thư viện native (2 APK demo) | 127,3 MB (một tệp) | | |

Phần lớn dung lượng là thư viện native: WebRTC 12–15 MB, mã Dart AOT 12–14 MB và engine Flutter 8–12 MB cho mỗi ABI. APK cho điện thoại arm64 giảm khoảng **82 %** (109,7 → 19,6 MB). Bản nén đã được cài lại trên máy ảo: đăng nhập và lớp nhóm WebRTC vẫn chạy. Đổi lại, Android giải nén `.so` khi cài, nên app tốn thêm chỗ trên máy một chút. Luồng phát hành bản trỏ cloud (`build-release-apk.sh`, `release-apk.yml`) vẫn build một APK gộp; ở đó chỉ có thay đổi nén thư viện native.

## 3. Kịch bản demo và README

- **`docs/KICH-BAN-DEMO-HOI-DONG.md`:**
  - mô tả theo giao diện Vở ô li: giấy kẻ ô, chữ tím viết tay, đổi chế độ tối ở "Tài khoản → Giao diện";
  - đường đi mới tới trợ giảng và lớp nhóm, menu "Công cụ lớp";
  - bảng ảnh minh hoạ; thêm bước chuẩn bị chạy `demo-e2e.sh`.
- **`README.md`:**
  - phần ảnh Vở ô li gồm 6 ảnh máy ảo;
  - lệnh test mobile mới, mục kịch bản demo tự động;
  - dòng APK có dung lượng.

## 4. Bản nháp báo cáo đồ án và slide

Thư mục `docs/bao-cao-do-an/` gồm:

- `README.md` (mục lục);
- Chương 1: tổng quan;
- Chương 2: cơ sở lý thuyết (.NET, Flutter, React, PostgreSQL/pgvector, SignalR/WebRTC, Ollama/Whisper/RAG, Gemini);
- Chương 3: phân tích thiết kế. Gồm use case, ERD, kiến trúc, 3 sơ đồ tuần tự (lớp học, trợ giảng, thanh toán) vẽ bằng Mermaid. Tên bảng, enum và phương thức hub đã đối chiếu với mã;
- Chương 4: cài đặt và kiểm thử, đã điền số liệu Đợt 13;
- Chương 5: kết luận.

`SLIDE-BAO-VE.md` có 14 slide kèm gợi ý hình và 15 câu hỏi hội đồng có gợi ý trả lời. Chỗ nhóm cần tự điền được ghi **[Nhóm bổ sung]**: trang bìa, lời cảm ơn, ngày truy cập tài liệu, kết quả CI sau khi xử lý Billing.

## 5. Kiểm thử toàn bộ, CI, APK

Kết quả chạy trên máy ngày 2026-12-13, lần lượt từng phần, không chạy song song với máy ảo:

| Phần | Lệnh | Kết quả |
|---|---|---|
| Backend | `backend/scripts/test-in-docker.sh` | Unit **2092**, Integration **1137**, AiEval **37**: xanh |
| Mobile | `flutter analyze` + `scripts/test.sh` | analyze sạch. **1143** test xanh; 33 test theo tag được bỏ qua và chạy riêng |
| Mobile golden | `flutter test --run-skipped --tags screenshots test/screenshots` | **332/332** xanh |
| Mobile trên máy ảo | `scripts/demo-e2e.sh` | Kịch bản demo **xanh** |
| Web | `npm run lint`, `npx vitest run`, `npm run build` | lint sạch; **650/650**; build xanh (cần `VITE_API_BASE_URL`, dùng URL giả như CI) |

- **Mobile tăng 18 test** so với Đợt 12, gồm: thanh toán 3, cấu hình env 3, cấu hình Android 10 (mạng 3, icon 5, đóng gói 2), bảng trắng 2.
- **Playwright E2E của web** không chạy lại ở đợt này, vì web không đổi.
- **CI GitHub (PR #43)** bỏ qua theo chỉ đạo: từ 12/12, GitHub chặn mọi job vì tài khoản hết phút Actions hoặc có vấn đề thanh toán. Lần xanh gần nhất là run 48954611848. Quy trình thay thế ghi ở `docs/KE-HOACH-GOP-MAIN.md` §7.
- **APK debug cho demo:** build lại theo IP LAN hiện tại 192.168.1.7, mỗi bản 127,3 MB, đều có cấu hình mạng debug mới (WebView mở được IP LAN):
  - `C:\DoAn\GiaSuViet-test.apk` trỏ `http://192.168.1.7:5081`;
  - `C:\DoAn\GiaSuViet-emulator.apk` trỏ `http://10.0.2.2:5081`.

## 6. Ghi chú trung thực

- **Chưa thử trên điện thoại thật.** Mọi thử nghiệm đều trên máy ảo x86_64. Bản arm64-v8a chỉ được build, chưa chạy.
- **Kịch bản tự động có giới hạn:**
  - không bấm được bên trong WebView, nên chỉ kiểm trang cổng giả lập tải được; khi thử tay bản release thì đã bấm "Thanh toán thành công";
  - không kiểm âm thanh hay video thật;
  - phụ thuộc giờ mở phòng của lần `--reset`.
- **Kịch bản chạy với model 3B** (`--fast`). Với 7B, bước chụp bài mất khoảng 97 s; một lượt trước đó qua được bước 1–6.
- **Máy dev thiếu RAM khi chạy song song** máy ảo, build Gradle và Ollama. Một lượt kịch bản bị Claude Code dừng vì thiếu bộ nhớ. Sau đó máy ảo chạy với 2 GB RAM, mọi bước nặng chạy lần lượt, và model Ollama được giải phóng khỏi RAM khi build.
- **Tệp bị ghi nhầm chỗ:** công cụ chụp màn hình cũ ghi ảnh vào `docs/screenshots/dot-12/`. Ảnh đó đã được chuyển sang `dot-13`; không ảnh Đợt 12 nào bị ghi đè.
