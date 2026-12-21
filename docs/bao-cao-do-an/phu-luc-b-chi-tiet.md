# Phụ lục B. Chi tiết kết quả cài đặt và kiểm thử

Phụ lục này giữ nguyên các mô tả chi tiết, bảng số liệu và ảnh chụp đã được rút gọn trong Chương 3 và Chương 4, để phần chính tập trung vào kết quả.

## B.1. Lớp học mở cho khách: mã QR, hỏi đáp ẩn danh, bình chọn và màn trình chiếu (Đợt 16–17)

Gia sư bấm "Mời khách (mã QR)" trong lớp. Người xem (ví dụ thành viên hội đồng) quét mã bằng điện thoại, ghi tên rồi vào trang web `/khach/<mã>`, không cần tài khoản. Khách không có camera hay micro. Khách làm được bốn việc: thả cảm xúc, trả lời kiểm tra nhanh kiểu Kahoot, gửi câu hỏi ẩn danh và bình chọn.

Hỏi đáp ẩn danh hoạt động giống Slido:

- Học viên (trên app) và khách (trên web) gửi câu hỏi 3–200 ký tự, cách nhau ít nhất 10 giây. Câu hỏi qua bộ lọc từ cấm.
- Mỗi người thả tim một lần cho mỗi câu; danh sách xếp câu chưa trả lời lên trước, rồi theo số tim.
- Chỉ gia sư được đánh dấu "đã trả lời" hoặc ẩn câu hỏi. Người xem không biết ai hỏi, chỉ thấy câu đó từ học viên hay từ khách.

Bình chọn nhanh: gia sư mở một câu hỏi với 2–4 lựa chọn từ "Công cụ lớp". Học viên (app) và khách (web) chọn một đáp án và được đổi ý tới khi gia sư đóng bình chọn. Kết quả là các thanh phần trăm cập nhật theo từng phiếu; sự kiện gửi đi chỉ có số phiếu, không có ai chọn gì. Mỗi buổi có một bình chọn; mở bình chọn mới thì thay bình chọn cũ.

Màn trình chiếu `/trinh-chieu/<mã>` dành cho máy chiếu. Màn này hiện mã QR và mã 6 số cỡ lớn, bảng xếp hạng kiểm tra nhanh (5 người đầu) hoặc kết quả bình chọn (cái nào mở sau thì hiện), và 5 câu hỏi nổi bật, tất cả cập nhật trực tiếp qua SignalR. Màn chỉ dùng vé "trình chiếu" chỉ đọc: không tính vào số khách, không gửi được gì vào lớp, mỗi lời mời giữ tối đa 3 vé.

Từ Đợt 17, lời mời và danh sách khách lưu trong CSDL (chỉ giữ băm SHA-256 của vé). Khởi động lại API thì lời mời còn hạn được nạp lại và khách đang xem không phải quét lại.

| Hỏi đáp (học viên, app) | Hỏi đáp (gia sư, app) | Trang khách (web, điện thoại) |
|---|---|---|
| ![](../screenshots/dot-17/02-hoi-dap-hoc-vien-sang.png) | ![](../screenshots/dot-17/02-hoi-dap-gia-su-sang.png) | ![](../screenshots/dot-17/web/khach-hoi-dap-390-sang.png) |

> Hình B.1. Hỏi đáp ẩn danh. Học viên hỏi và thả tim; gia sư có thêm nút đánh dấu đã trả lời và ẩn câu hỏi; khách hỏi từ trình duyệt điện thoại.

| Màn trình chiếu (1920 × 1080) |
|---|
| ![](../screenshots/dot-17/web/trinh-chieu-1920-sang.png) |

> Hình B.2. Màn trình chiếu cho máy chiếu (1920 × 1080): mã QR và mã vào lớp, bảng xếp hạng kiểm tra nhanh, câu hỏi nổi bật. Ảnh chụp trên bộ demo thật; bản tối và bản màn hẹp ở docs/screenshots/dot-17/web/.

| Bình chọn (gia sư, app) | Bình chọn (học viên, app) | Khách chọn (web) |
|---|---|---|
| ![](../screenshots/dot-17/03-binh-chon-gia-su-sang.png) | ![](../screenshots/dot-17/03-binh-chon-hoc-vien-sang.png) | ![](../screenshots/dot-17/web/khach-binh-chon-390-sang.png) |

> Hình B.3. Bình chọn nhanh. Gia sư xem kết quả, đóng hoặc mở bình chọn mới; học viên thấy dấu ở lựa chọn của mình; khách chọn trên trình duyệt điện thoại. Kết quả hiện cùng lúc trên màn trình chiếu.

Lần đầu mở app có hướng dẫn nhanh 3 trang (Đợt 17); các nút quan trọng (vào lớp, gửi câu hỏi, nộp câu trả lời) rung nhẹ khi bấm.

## B.2. Hoàn thiện giao diện Đợt 17

- **Mở khoá huy hiệu và chuỗi ngày học (app):** huy hiệu vừa đạt hiện một lần trong hộp chúc mừng, kèm huy chương bật lên, vòng sáng và pháo giấy. Lần đầu mở màn Thành tích, app chỉ ghi nhớ huy hiệu đã có để không chúc mừng huy hiệu cũ. Khi phiên học tập trung làm chuỗi ngày tăng, ngọn lửa "mở khoá" hiện ra; các mốc 3/7/14/21/30/50/100 ngày có thêm chữ "Mốc mới!". Mọi hiệu ứng tắt khi máy bật giảm chuyển động.
- **Ký hiệu toán trên bảng trắng (app):** hộp nhập chữ có 20 ký hiệu chèn tại con trỏ (², √, Δ, ≥, π, x₁…). Gõ `x^2` thì lên bảng thành `x²`, gõ `x1` thì thành `x₁`. Chữ vẫn là Unicode nên hai bên đồng bộ như cũ, không đổi giao thức bảng trắng.
- **Trang quản trị (web):** biểu đồ cột dòng tiền 30 ngày, chọn được tiền vào cổng, đã giải ngân hoặc phí nền tảng. Biểu đồ có tooltip khi trỏ chuột hoặc Tab và có bảng thay thế cho trình đọc màn hình. Số liệu lấy từ sổ cái kép (`GET /api/admin/finance/trend`), gom theo ngày giờ Việt Nam; test tích hợp kiểm tổng các ngày bằng số tổng hợp.
- **Chuyển trang (web):** nội dung hiện dần khi đổi trang, danh sách gia sư xuất hiện so le; hiệu ứng không gắn lại component nên không mất dữ liệu đang nhập.

| Huy hiệu mới (app) | Chuỗi 7 ngày (app) | Ký hiệu toán (app) |
|---|---|---|
| ![](../screenshots/dot-17/04-huy-hieu-moi-sang.png) | ![](../screenshots/dot-17/05-chuoi-ngay-sang.png) | ![](../screenshots/dot-17/06-ky-hieu-toan-sang.png) |

> Hình B.4. Hiệu ứng mở khoá huy hiệu, chuỗi ngày học lên mốc 7 ngày, và hộp chèn ký hiệu toán của bảng trắng.

| Biểu đồ dòng tiền (quản trị, 1440 px) |
|---|
| ![](../screenshots/dot-17/web/quan-tri-bieu-do-1440-sang.png) |

> Hình B.5. Trang tổng quan quản trị với biểu đồ dòng tiền 30 ngày, chụp trên bộ demo thật.

## B.3. Số lượng test tự động qua từng đợt

Bản đầy đủ của Bảng 4.3, lấy từ ghi chú từng đợt trong `docs/ROADMAP.md` và `docs/BAO-CAO-DOT-N.md`. Số in đậm là số thay đổi so với đợt trước. Lần chạy Đợt 12 và lần chạy cuối Đợt 13 (2026-12-13) đều xanh toàn bộ; mobile Đợt 13 tăng 18 test, đều là test chặn hồi quy cho các lỗi do kịch bản demo tìm ra.

| Thời điểm | Unit | Integration | AiEval | Mobile (test + golden) | Web |
|---|---|---|---|---|---|
| Đợt 5 | 1909 | 1113 | — | 947 + 258 | 648 |
| Đợt 7 | 2006 | 1120 | — | 965 + 268 | 648 |
| Đợt 9 (kiểm tra toàn bộ) | 2050 | 1130 | — | 975 + 268 | 648 |
| Đợt 10 | 2080 | 1135 | — | 1021 + 274 | 648 |
| Đợt 12 | **2092** | **1137** | **37** | **1125 + 332** | **650** |
| Đợt 13 | **2092** | **1137** | **37** | **1143 + 332** (+ 1 kịch bản trên máy ảo) | **650** |
| Đợt 14 | 2092¹ | 1137¹ | 37¹ | **1173** + 332¹ | **651** |
| Đợt 15 | **2118** | 1137 | **49** | **1176** + 332 | 651 |
| Đợt 16 | **2133** | **1143** | 49 | **1201** + 334 | **671** |
| Đợt 17 | **2159** | **1147** | 49 | **1226** + 350 | **690** |
| Đợt 18 | **2175** | **1148** | 49 | 1226 + 350 | **692** |
| Đợt 19 | **2190** | **1151** | 49 | **1235** + 350 | 692² |
| Đợt 20 | **2236** | **1151** | **49** | **1235** + 350 | **694** |
| Đợt 21 (lần chạy cuối) | **2247** | 1151 | 49 | **1238** + 350³ | **696** |

³ Đợt 21 không sửa giao diện nên không chạy lại ảnh golden (tag `screenshots` chạy riêng); số giữ từ Đợt 20. Test mới của Đợt 21: chuẩn hoá "≥ không" của Whisper và chặn câu quiz so sánh thiếu vế (backend), hiển thị phép nhân `*` thành `×` trong gợi ý AI (app + web).

² Đợt 19 không sửa web nên không chạy lại; số giữ từ Đợt 18.

¹ Đợt 14 không sửa backend và giao diện mobile nên không chạy lại backend và ảnh golden; số giữ từ Đợt 13. Mobile tăng 30 test nhờ đợt tăng độ phủ: phủ dòng của `lib` từ 89,5% lên 90,2%, nhóm tệp sửa ở Đợt 10–13 từ 89,9% lên 91,2% (`docs/BAO-CAO-DOT-14.md`).

³ Đợt 21 không sửa giao diện nên không chạy lại ảnh golden (tag `screenshots` chạy riêng); số giữ từ Đợt 20. Test mới của Đợt 21: chuẩn hoá "≥ không" của Whisper và chặn câu quiz so sánh thiếu vế (backend), hiển thị phép nhân `*` thành `×` trong gợi ý AI (app + web).

## B.4. Bốn lỗi do kịch bản demo trên máy ảo tìm ra (Đợt 13)

Kịch bản ở mục 4.3.3 đã chạy khoảng 19 lượt trước khi xanh. Bốn lỗi dưới đây widget test không bắt được; mỗi lỗi đã sửa và có test chặn hồi quy.

| Lỗi | Nguyên nhân | Sửa |
|---|---|---|
| Trang cổng thanh toán giả lập không tải được trên máy ảo | URL `localhost` trỏ nhầm vào chính máy ảo | `paymentLoadUri` đổi host sang host của API |
| APK debug trỏ IP LAN: WebView thanh toán bị chặn | `network_security_config` bản debug chỉ cho HTTP thường tới `10.0.2.2` và `localhost`; dio không bị ảnh hưởng nên API vẫn chạy | Bản debug cho HTTP thường mọi host; bản release không đổi |
| Icon app và màn khởi động là logo Flutter mặc định | Chưa thay `ic_launcher` từ lúc khởi tạo | Sinh icon từ chính logo `BrandMark` |
| Gia sư bấm "Thêm" chữ lên bảng trắng: màn đỏ | Controller của hộp thoại bị huỷ trong lúc hộp thoại còn chạy hiệu ứng đóng | Hộp thoại thành `StatefulWidget`, huỷ controller trong `dispose` |

Kịch bản cũng cho thấy một giới hạn của môi trường thử. Máy ảo không có micro thật, nên lớp nhóm không có lời giảng; khi không có lời giảng, tài liệu hay chữ trên bảng, kiểm tra nhanh trả "Chưa soạn được câu hỏi". Đây là hành vi đúng. Kịch bản xử lý bằng cách cho gia sư ghi đề lên bảng trắng trước, đúng như cách làm lúc demo.

## B.5. Bản release Android và dung lượng APK (Đợt 13)

Bản release được thử trên máy ảo. Bản này trỏ IP LAN, có package riêng `vn.edu.tutorplatform.lan`, và chỉ cho HTTP thường tới đúng IP nội bộ được khai báo. Không build bản trỏ cloud. Các luồng đã thử trên bản release:

- đăng nhập;
- trợ giảng streaming, công thức được hiển thị đẹp;
- đặt lịch rồi thanh toán qua WebView cổng giả lập, tới màn "Thanh toán thành công";
- hộp thoại xin quyền camera và micro của hệ điều hành;
- phòng học 1-1 và lớp nhóm có WebRTC (camera giả hiện hình);
- đồng hồ giải lao: xin quyền thông báo, và thông báo "Đến giờ giải lao" hiện đúng khi hết giờ học.

Logcat không có crash, không có `ClassNotFoundException` do R8, không có màn xám. **Không phát hiện lỗi nào chỉ xảy ra ở bản release.** Ảnh chụp ở `docs/screenshots/dot-13/release-lan/`.

| Bản | Dung lượng APK |
|---|---|
| Debug, gộp 3 ABI | 208,6 MB |
| Release gộp 3 ABI (R8 mặc định) | 109,7 MB |
| Release tách theo ABI, làm rối mã Dart: arm64-v8a / armeabi-v7a / x86_64 | 38,3 / 31,0 / 43,5 MB |
| Thêm nén thư viện native (`useLegacyPackaging`): arm64-v8a / armeabi-v7a / x86_64 | **19,6 / 17,7 / 20,8 MB** |

Phần lớn dung lượng là thư viện native: WebRTC khoảng 12–15 MB và mã Dart AOT khoảng 12–14 MB cho mỗi ABI, cùng engine Flutter. Vì vậy tách theo ABI và nén `.so` là hai bước giảm nhiều nhất. Với điện thoại arm64 phổ biến, APK giảm từ 109,7 MB xuống 19,6 MB, tức giảm khoảng 82 %.

## B.6. Các job CI trên GitHub Actions

`.github/workflows/ci.yml` chạy trên mỗi push và pull request (khi còn phút GitHub Actions, xem mục 4.6):

| Job | Nội dung |
|---|---|
| Backend (.NET) | Restore, kiểm định dạng CSharpier, build (cảnh báo là lỗi), unit + integration (Testcontainers) |
| Web (React) | Lint, kiểm kiểu, Vitest, build |
| E2E (Playwright) | Dựng backend thật, chạy luồng tìm, đặt, thanh toán; kiểm CSP (Content Security Policy) và header của bản build |
| Mobile (Flutter) | `flutter analyze`, kiểm file sinh (build_runner) khớp mã nguồn, `flutter test` |
| Infra | Kiểm cú pháp compose, lint workflow (actionlint) |
| Docker images | Build image API và web (không push) |

## B.7. Sơ đồ thực thể – liên kết bổ sung

Hai sơ đồ rút gọn còn lại của mục 3.3, cột lấy đúng từ các lớp trong `TutorPlatform.Domain`. ERD đầy đủ ở `docs/diagrams/erd.md`.

| Lớp nhóm và lời giảng |
|---|
| ![](hinh/so-do-3-2c.png) |

> Hình B.7. Sơ đồ thực thể – liên kết (rút gọn): lớp nhóm và lời giảng.

| Trợ giảng AI và tự học |
|---|
| ![](hinh/so-do-3-2d.png) |

> Hình B.8. Sơ đồ thực thể – liên kết (rút gọn): trợ giảng AI và tự học.

## B.8. Sơ đồ tuần tự thanh toán: VNPay, IPN và ví escrow

Luồng thanh toán (cơ sở lý thuyết ở mục 2.6) được tóm trong sơ đồ dưới. Ứng dụng **không tin** tham số `status` trên URL trả về. App chỉ tin kết quả đọc từ API, vì kết quả đó đã được IPN hoặc return URL chốt bằng cùng một luồng có kiểm chữ ký.

| Thanh toán VNPay, IPN và ví escrow |
|---|
| ![](hinh/so-do-3-6.png) |

> Hình B.9. Sơ đồ tuần tự: thanh toán VNPay, IPN và ví escrow.

## B.9. Ảnh golden các công cụ trong lớp học

Ảnh golden 360 dp của đồng hồ giải lao, lời giảng trực tiếp, kiểm tra nhanh và bảng xếp hạng nằm ở `docs/screenshots/dot-12/sau/` (15–17).
