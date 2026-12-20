# Chương 4. Cài đặt và kiểm thử

Mọi số liệu trong chương lấy từ lần chạy thật, có ghi nguồn. Chỗ chưa đạt hoặc chưa đo được ghi rõ là **chưa**. Ảnh màn hình ứng dụng chụp trên máy ảo Android (1080×2400) với stack demo local, ở Đợt 12, sau khi làm lại giao diện "Vở ô li". Đường dẫn ảnh tính từ thư mục `docs/bao-cao-do-an/`.

## 4.1. Môi trường cài đặt

| Thành phần | Cấu hình |
|---|---|
| Máy phát triển và đo | Windows 11, GPU NVIDIA RTX 3050 Laptop **4 GB VRAM**, 16 GB RAM |
| Backend | .NET 10, ASP.NET Core 10, EF Core + Npgsql, PostgreSQL 17 + pgvector (Docker) |
| AI | Ollama trên máy (không chạy trong Docker để dùng được GPU), Whisper.net ggml `base` |
| Mobile | Flutter (Dart 3), Android minSdk 24, máy ảo Android `GiaSuViet` |
| Web | React 19 + TypeScript + Vite |
| Demo local | `infra/scripts/demo-local.sh --reset --start-in 16 [--fast] [--lan]`: dựng API (cổng 5081), web (5174), CSDL có seed, hẹn giờ mở phòng học sau 16 phút |

Mã nguồn tổ chức theo monorepo (mục 3.4): `backend/`, `mobile/`, `web/`, `ai/` (prompt, script tải mô hình, bộ đánh giá), `infra/` (Docker Compose), `docs/`.

Có hai môi trường triển khai, đều miễn phí (ADR 0015):

1. **Local đầy đủ**: Docker Compose + Ollama trên máy. AI chạy hoàn toàn offline.
2. **Cloud demo**: Neon (PostgreSQL + pgvector), Render (API, Docker) và Cloudflare Pages (web). AI dùng Gemini qua cờ tường minh.

Nhánh `feat/lop-hoc-tuong-tac` (Đợt 1–13) **chưa** triển khai lên cloud. Cloud đang chạy bản `main`.

## 4.2. Kết quả cài đặt: các màn hình chính

### 4.2.1. Học viên: tìm và đặt gia sư

| Trang chủ | Hồ sơ gia sư | Đặt lịch (vé học) | Lịch học |
|---|---|---|---|
| ![](../screenshots/dot-12/may-ao/hs-01-trang-chu-sang-sau.png) | ![](../screenshots/dot-12/may-ao/hs-16-ho-so-gia-su-sang-sau.png) | ![](../screenshots/dot-12/may-ao/hs-18-dat-lich-sang-sau.png) | ![](../screenshots/dot-12/may-ao/hs-04-lich-hoc-sang-sau.png) |

> Hình 4.1. Luồng tìm và đặt gia sư trên ứng dụng.
>
> - Trang chủ có lời nhắn viết tay "Hôm nay học gì?" trên nền giấy ô li.
> - Hồ sơ gia sư có dải ba thông số (đánh giá, học phí, số buổi).
> - Bước xem lại khi đặt lịch trình bày dạng vé học có đường xé.
> - Lịch học có ô ngày kiểu lịch bloc.

### 4.2.2. Lớp học trực tuyến (gia sư)

| Lớp nhóm | Sảnh phòng học | Trong lớp nhóm | Công cụ lớp |
|---|---|---|---|
| ![](../screenshots/dot-12/may-ao/gs-08-lop-nhom-sang-sau.png) | ![](../screenshots/dot-12/may-ao/gs-09-sanh-phong-hoc-sang-sau.png) | ![](../screenshots/dot-12/may-ao/gs-10-lop-nhom-trong-phong-sang-sau.png) | ![](../screenshots/dot-12/may-ao/gs-12-cong-cu-lop-sang-sau.png) |

> Hình 4.2. Lớp học nhóm (1 gia sư + tối đa 4 học viên).
>
> - Ô video chưa có hình hiển thị trang vở có chân dung vẽ tay.
> - Menu "Công cụ lớp" gồm Ghi lời giảng, Đồng hồ giải lao và Kiểm tra nhanh.
> - Ảnh chụp ở chế độ sáng; bộ ảnh tối nằm cùng thư mục, hậu tố `-toi-sau`.

Ảnh golden 360 dp của đồng hồ giải lao, lời giảng trực tiếp, kiểm tra nhanh và bảng xếp hạng nằm ở `docs/screenshots/dot-12/sau/` (15–17).

### 4.2.3. Trợ giảng AI và ôn tập

| Trợ giảng | Hội thoại (công thức) | Bài ôn từ buổi học | Thẻ ôn lật 3D | Học tập trung |
|---|---|---|---|---|
| ![](../screenshots/dot-12/may-ao/hs-14-tro-giang-sang-sau.png) | ![](../screenshots/dot-12/may-ao/hs-15-tro-giang-hoi-thoai-sang-sau.png) | ![](../screenshots/dot-12/may-ao/hs-07-bai-on-sang-sau.png) | ![](../screenshots/dot-12/may-ao/hs-10-the-on-sang-sau.png) | ![](../screenshots/dot-12/may-ao/hs-13-tap-trung-sang-sau.png) |

> Hình 4.3. Trợ giảng AI và các công cụ ôn tập.
>
> - Lưới công cụ của trợ giảng: chụp bài tập, hỏi bằng giọng nói, ôn tập, tài liệu, gợi ý gia sư, học tập trung.
> - Hội thoại vẽ công thức LaTeX, ví dụ `x²` và phân số.
> - Bài ôn gồm 8 thẻ và 4 câu, sinh từ lời giảng Whisper và tóm tắt buổi học.
> - Học tập trung có XP hôm nay, chuỗi ngày liên tiếp và khu vườn.

Ảnh chế độ tối (bảng đen) dùng hậu tố `-toi-sau`. Ảnh trước/sau từng màn ở `docs/BAO-CAO-DOT-11.md` và `docs/BAO-CAO-DOT-12.md`.

### 4.2.4. Lớp học mở cho khách: mã QR, hỏi đáp ẩn danh, bình chọn và màn trình chiếu (Đợt 16–17)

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

> Hình 4.4. Hỏi đáp ẩn danh. Học viên hỏi và thả tim; gia sư có thêm nút đánh dấu đã trả lời và ẩn câu hỏi; khách hỏi từ trình duyệt điện thoại.

| Màn trình chiếu (1920 × 1080) |
|---|
| ![](../screenshots/dot-17/web/trinh-chieu-1920-sang.png) |

> Hình 4.5. Màn trình chiếu cho máy chiếu (1920 × 1080): mã QR và mã vào lớp, bảng xếp hạng kiểm tra nhanh, câu hỏi nổi bật. Ảnh chụp trên bộ demo thật; bản tối và bản màn hẹp ở `docs/screenshots/dot-17/web/`.

| Bình chọn (gia sư, app) | Bình chọn (học viên, app) | Khách chọn (web) |
|---|---|---|
| ![](../screenshots/dot-17/03-binh-chon-gia-su-sang.png) | ![](../screenshots/dot-17/03-binh-chon-hoc-vien-sang.png) | ![](../screenshots/dot-17/web/khach-binh-chon-390-sang.png) |

> Hình 4.6. Bình chọn nhanh. Gia sư xem kết quả, đóng hoặc mở bình chọn mới; học viên thấy dấu ở lựa chọn của mình; khách chọn trên trình duyệt điện thoại. Kết quả hiện cùng lúc trên màn trình chiếu.

Lần đầu mở app có hướng dẫn nhanh 3 trang (Đợt 17); các nút quan trọng (vào lớp, gửi câu hỏi, nộp câu trả lời) rung nhẹ khi bấm.

### 4.2.5. Hoàn thiện giao diện Đợt 17

- **Mở khoá huy hiệu và chuỗi ngày học (app):** huy hiệu vừa đạt hiện một lần trong hộp chúc mừng, kèm huy chương bật lên, vòng sáng và pháo giấy. Lần đầu mở màn Thành tích, app chỉ ghi nhớ huy hiệu đã có để không chúc mừng huy hiệu cũ. Khi phiên học tập trung làm chuỗi ngày tăng, ngọn lửa "mở khoá" hiện ra; các mốc 3/7/14/21/30/50/100 ngày có thêm chữ "Mốc mới!". Mọi hiệu ứng tắt khi máy bật giảm chuyển động.
- **Ký hiệu toán trên bảng trắng (app):** hộp nhập chữ có 20 ký hiệu chèn tại con trỏ (², √, Δ, ≥, π, x₁…). Gõ `x^2` thì lên bảng thành `x²`, gõ `x1` thì thành `x₁`. Chữ vẫn là Unicode nên hai bên đồng bộ như cũ, không đổi giao thức bảng trắng.
- **Trang quản trị (web):** biểu đồ cột dòng tiền 30 ngày, chọn được tiền vào cổng, đã giải ngân hoặc phí nền tảng. Biểu đồ có tooltip khi trỏ chuột hoặc Tab và có bảng thay thế cho trình đọc màn hình. Số liệu lấy từ sổ cái kép (`GET /api/admin/finance/trend`), gom theo ngày giờ Việt Nam; test tích hợp kiểm tổng các ngày bằng số tổng hợp.
- **Chuyển trang (web):** nội dung hiện dần khi đổi trang, danh sách gia sư xuất hiện so le; hiệu ứng không gắn lại component nên không mất dữ liệu đang nhập.

| Huy hiệu mới (app) | Chuỗi 7 ngày (app) | Ký hiệu toán (app) |
|---|---|---|
| ![](../screenshots/dot-17/04-huy-hieu-moi-sang.png) | ![](../screenshots/dot-17/05-chuoi-ngay-sang.png) | ![](../screenshots/dot-17/06-ky-hieu-toan-sang.png) |

> Hình 4.7. Hiệu ứng mở khoá huy hiệu, chuỗi ngày học lên mốc 7 ngày, và hộp chèn ký hiệu toán của bảng trắng.

| Biểu đồ dòng tiền (quản trị, 1440 px) |
|---|
| ![](../screenshots/dot-17/web/quan-tri-bieu-do-1440-sang.png) |

> Hình 4.8. Trang tổng quan quản trị với biểu đồ dòng tiền 30 ngày, chụp trên bộ demo thật.

## 4.3. Kiểm thử phần mềm

### 4.3.1. Chiến lược

| Lớp | Công cụ | Phạm vi |
|---|---|---|
| Unit (backend) | xUnit | Handler, validator, domain, bộ giải phương trình, prompt builder, guard AI |
| Integration (backend) | WebApplicationFactory + Testcontainers PostgreSQL | Mọi endpoint (gồm phân quyền, IDOR), SignalR hub, ràng buộc CSDL, seed demo |
| Đánh giá AI (AiEval) | xUnit `[Trait("Category","AI")]` + bộ `ai/eval` | Kiểm định dạng và ngưỡng trên Ollama thật |
| Widget và unit (mobile) | flutter_test, mocktail, fake_async | Màn hình, controller, định dạng, LaTeX, markdown |
| Ảnh golden (mobile) | flutter_test `--tags screenshots` | 27+ màn × sáng/tối ở 360 dp; kiểm chữ phóng 1.3 không tràn |
| Integration trên máy ảo (mobile, Đợt 13) | `integration_test` | Kịch bản demo hội đồng, chạy bằng một lệnh (mục 4.3.3) |
| Web | Vitest, MSW, Playwright + axe | Thành phần, gọi API, E2E tìm, đặt, thanh toán |

Quy tắc dự án: mỗi tính năng có test; mỗi lỗi sửa có test tái hiện, được xác nhận đỏ trên mã cũ; không xoá hay bỏ qua test để được "xanh".

### 4.3.2. Số liệu qua các đợt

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

Nguồn: ghi chú từng đợt trong `docs/ROADMAP.md` và `docs/BAO-CAO-DOT-N.md`. Lần chạy Đợt 12 và lần chạy cuối Đợt 13 (2026-12-13, trên máy dev) đều xanh toàn bộ. Mobile Đợt 13 tăng 18 test so với Đợt 12, đều là test chặn hồi quy cho các lỗi do kịch bản demo tìm ra:

- **Backend** chạy test trong Docker (`backend/scripts/test-in-docker.sh`), vì Smart App Control của Windows chặn DLL test trên máy dev.
- **Mobile** chạy bằng `mobile/scripts/test.sh`, có timeout chống treo. 32 test ảnh golden được tách riêng và chạy bằng `--tags screenshots`.

### 4.3.3. Kiểm thử tự động kịch bản demo trên máy ảo (Đợt 13)

`mobile/integration_test/demo_flow_test.dart` chạy **ứng dụng thật** trên máy ảo Android, nối với backend và AI local, đi lần lượt theo `docs/KICH-BAN-DEMO-HOI-DONG.md`:

1. Đăng nhập học viên.
2. Trang chủ.
3. Gợi ý gia sư bằng ngôn ngữ tự nhiên.
4. Hồ sơ và đặt lịch, thanh toán bằng ví hoặc cổng giả lập.
5. Phòng học 1-1.
6. Trợ giảng.
7. Chụp bài (gõ đề).
8. Bài ôn.
9. Học tập trung.
10. Đăng nhập gia sư, vào lớp nhóm, mở đồng hồ giải lao, kiểm tra nhanh.

Chạy bằng một lệnh `mobile/scripts/demo-e2e.sh`. Hướng dẫn ở `docs/KIEM-THU-DEMO-E2E.md`.


**Kết quả lần chạy cuối** (2026-12-13, 08:41): **xanh toàn bộ** sau 5 phút 23 giây. Lần chạy dùng máy ảo Android với RAM 2 GB, stack `--lan --fast` (model 3B), và app trỏ IP LAN giống APK cho điện thoại. Đủ 12 bước, gồm phòng 1-1 và lớp nhóm. Log không chứa mật khẩu demo.

Trước khi xanh, kịch bản đã chạy khoảng 19 lượt và tìm ra **4 lỗi thật** mà widget test không bắt được. Mỗi lỗi đã sửa và có test chặn hồi quy:

| Lỗi | Nguyên nhân | Sửa |
|---|---|---|
| Trang cổng thanh toán giả lập không tải được trên máy ảo | URL `localhost` trỏ nhầm vào chính máy ảo | `paymentLoadUri` đổi host sang host của API |
| APK debug trỏ IP LAN: WebView thanh toán bị chặn | `network_security_config` bản debug chỉ cho HTTP thường tới `10.0.2.2` và `localhost`; dio không bị ảnh hưởng nên API vẫn chạy | Bản debug cho HTTP thường mọi host; bản release không đổi |
| Icon app và màn khởi động là logo Flutter mặc định | Chưa thay `ic_launcher` từ lúc khởi tạo | Sinh icon từ chính logo `BrandMark` |
| Gia sư bấm "Thêm" chữ lên bảng trắng: màn đỏ | Controller của hộp thoại bị huỷ trong lúc hộp thoại còn chạy hiệu ứng đóng | Hộp thoại thành `StatefulWidget`, huỷ controller trong `dispose` |

Kịch bản cũng cho thấy một giới hạn của môi trường thử. Máy ảo không có micro thật, nên lớp nhóm không có lời giảng; khi không có lời giảng, tài liệu hay chữ trên bảng, kiểm tra nhanh trả "Chưa soạn được câu hỏi". Đây là hành vi đúng. Kịch bản xử lý bằng cách cho gia sư ghi đề lên bảng trắng trước, đúng như cách làm lúc demo.

### 4.3.4. Diễn tập demo và video giới thiệu (Đợt 18–20)

- **Đợt 18.** Kịch bản demo tự động thêm bước hỏi đáp ẩn danh và bắt buộc vào lớp 1-1. Chạy **3/3 lần liên tiếp sau `--reset` đều qua** (440–503 s).
- **Đợt 19.** Quay tự động video giới thiệu 10 phút (1080p, lời đọc tiếng Việt, phụ đề) trên máy ảo, hai màn gia sư và học viên cạnh nhau. Khi quay tìm ra **4 lỗi thật**, đã sửa và có test:
  - `--reset` buổi tối (qua nửa đêm) làm mất buổi 1-1;
  - vé màn trình chiếu chỉ cần mã QR công khai;
  - buổi 1-1 hiện khung đen khi đối phương tắt camera;
  - thông báo "Bài ôn đã sẵn sàng" che nút, và widget "Buổi học tới" bị cắt dòng.

  Kiểm tra nhanh bằng 7B mất 98–150 s trên GPU 4 GB, nên thêm chế độ demo `--fast-quiz` (3B); mặc định vẫn 7B.
- **Đợt 20.** Chạy lại toàn bộ test (mục 4.3.2) và diễn tập kịch bản demo tự động 2 lần sau `--reset` với mã mới: **2/2 lần liên tiếp sau `--reset` đều qua** (kịch bản 6 phút 27 giây và 5 phút 15 giây); kiểm tra nhanh 3B đạt ngay lần soạn đầu (8,1–8,7 s), gợi ý bài chụp 3B 10,7–11,3 s.

### 4.3.5. Bản release Android và dung lượng APK (Đợt 13)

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

### 4.3.6. Rà soát mã và bảo mật

- **Đợt 9.** Chạy `/security-review` toàn nhánh: không có lỗ hổng mức cao hoặc trung bình. Rà soát mã mức cao cùng rà trường hợp biên và hiệu năng ra 18 mục: 0 nghiêm trọng, 6 trung bình (đã sửa), 5 nhỏ (đã sửa), 7 nhỏ (ghi lại). Chi tiết ở `docs/KIEM-TRA-TOAN-BO.md`.
- **Đợt 18.** `/security-review` trên phần khác với `main`: không có lỗ hổng mức cao hoặc trung bình. `/code-review high` tìm ra 3 lỗi ở API khách. Hai lỗi quan trọng đã sửa ngay, có test: khách của lời mời cũ hoặc hết hạn vẫn nhận sự kiện lớp, và mỗi lần quét lại mã QR chiếm thêm một chỗ khách. Rà bảo mật có thêm một ghi chú mức thấp, cũng đã sửa: bảng xếp hạng gửi cho khách lộ id và họ tên học viên. Lỗi nhỏ còn lại (ai có mã cũng xin được vé màn trình chiếu) sửa ở Đợt 19: vé cần khoá riêng của gia sư.
- **Đợt 10.** Rà từng dòng mã chỉ có trên `main`. Sửa lỗi chat gửi lại tạo tin trùng (migration `AddMessageClientId`) và lỗi mã giảm giá chặn nhầm. Nâng hai gói NuGet có lỗ hổng đã công bố.

## 4.4. Đánh giá trợ giảng AI

### 4.4.1. Chất lượng

Đo trên Ollama thật, cấu hình máy ở mục 4.1.

| Bộ đánh giá | Mô hình | Kết quả | Nguồn |
|---|---|---|---|
| RAG 30 câu | 7B | Recall@5 0,97; câu trả lời đạt 0,97; trích dẫn hợp lệ 1,00; chống chèn lệnh 1,00; từ chối ngoài phạm vi 1,00; không bịa nguồn 1,00. **Mọi ngưỡng đạt** | ADR 0013, 0014, 0020 |
| RAG 30 câu | 3B | Không đạt (câu trả lời 0,70). Vì vậy không dùng 3B cho RAG | ADR 0013 |
| Gợi ý gia sư, 5 nhu cầu | 7B | 5/5 | PROGRESS |
| "Em chưa hiểu" | 7B / 3B | 0,89 / 0,78 (ngưỡng 0,80: **3B chưa đạt**) | `ai/eval/README.md` |
| Bài lời văn 15 bài (Đợt 7) | 7B | Đúng 14/15; 13 nhãn "đã kiểm" đều đúng; trung vị 81 s | BAO-CAO-DOT-7 |
| Bài lời văn 15 bài (Đợt 10) | 3B (nhanh) | Đúng 9/15; **6 nhãn "đã kiểm" đều đúng**; 5–18,5 s mỗi bài | BAO-CAO-DOT-10 |
| Bài ôn từ buổi học, 10 ca | 7B / 3B | Đủ bộ 9/10 (120 s) / 8/10 (20 s) | BAO-CAO-DOT-8 |
| Câu kiểm tra nhanh, 20 lần soạn × 3 câu (Đợt 20) | 3B | Câu lỗi (cụt, trùng, sai hoặc thiếu đáp án đúng) **14/54 → 0/57**; lần hỏng hẳn 2/20 → 1/20; trung vị 6,5 s | ADR 0029 |
| Chụp bài: 5 bài của kịch bản demo + 1 ảnh mới (Đợt 20) | 3B / 7B | Bài hình chữ nhật gõ đề: "đã kiểm" 4/4 trong 10–12 s (3B); 4 bài gõ đề với 7B đều "đã kiểm" (56–83 s); ảnh phương trình bậc hai luôn "chưa chắc" | KICH-BAN-DEMO mục 5 |

Kiểm tra nhanh (Đợt 20) dùng cùng tinh thần "máy kiểm": mỗi câu do mô hình soạn được kiểm cụt, trùng và nhãn thừa. Với câu về một phương trình bậc hai cụ thể, máy tự tính Δ để đối chiếu đáp án. Câu lỗi được gửi lại mô hình sinh lại (tối đa 2 lần). Sai chỗ mà máy tính chắc chắn thì tự sửa. Sau 3 lần vẫn lỗi thì gom các câu đạt từ cả 3 lần. Lỗi gặp khi quay video, câu cụt "…có nghiệm khi Δ ≥", đã tái hiện được và bị bắt.

Điểm nhấn của thiết kế: **không có trường hợp nào đáp án sai mà vẫn mang nhãn "đã kiểm"**, ở cả 7B lẫn 3B. Bài sai không mang nhãn, và ứng dụng nhắc học viên tự thế số kiểm tra.

### 4.4.2. Độ trễ token đầu tiên (TTFT)

Prompt thật kèm ngữ cảnh RAG, đo nóng, lấy p50 (ADR 0014, 0020):

| Mô hình | Trước tối ưu | Sau tối ưu (khởi động nóng đúng `num_ctx`, giới hạn ngữ cảnh RAG) | Mục tiêu < 3 s |
|---|---|---|---|
| `qwen2.5:7b-instruct` | 9,21 s | 4,60 s | **Chưa đạt** |
| `qwen2.5:3b-instruct` | 3,58 s | 1,80 s | Đạt |

Mô hình 7B không vừa 4 GB VRAM nên một phần chạy trên CPU. Mặc định vẫn dùng 7B vì chỉ 7B đạt ngưỡng chất lượng RAG. Chế độ demo nhanh `--fast` dùng 3B cho các việc không cần RAG.

### 4.4.3. Chạy offline

1. **Test tự động.** Khởi động từ chối endpoint AI không cục bộ; `LocalOnlyGuardHandler` chặn host lạ.
2. **Mạng Docker cô lập** (`internal: true`). Đăng nhập, hội thoại SSE, RAG có trích dẫn, quiz và chép lời đều chạy được trong khi `curl` ra Internet thất bại.
3. **Tắt Wi-Fi thật trên máy demo: chưa làm.**

## 4.5. Hiệu năng API

k6, 20 VU × 2 phút, 8 endpoint đọc, API bản Release trong Docker. Mọi endpoint đọc có **p95 ≤ 38,4 ms, p99 ≤ 49,0 ms**, thấp hơn ngưỡng 300 ms hơn 7 lần, kể cả khi dữ liệu phóng to tới 3012 gia sư và khi AI đang sinh. Riêng đăng nhập có p95 82,5–97,1 ms, vì bao gồm băm mật khẩu. Bảng đầy đủ ở `docs/bao-cao/chuong-4-cai-dat-ket-qua.md` mục 4.6 và `perf/results/`.

Còn ba việc **chưa đo**:

- đường ghi (đặt lịch, thanh toán);
- SignalR;
- độ trễ trên Render Free và Neon.

## 4.6. Tích hợp và triển khai liên tục (CI/CD)

`.github/workflows/ci.yml` chạy trên mỗi push và pull request:

| Job | Nội dung |
|---|---|
| Backend (.NET) | Restore, kiểm định dạng CSharpier, build (cảnh báo là lỗi), unit + integration (Testcontainers) |
| Web (React) | Lint, kiểm kiểu, Vitest, build |
| E2E (Playwright) | Dựng backend thật, chạy luồng tìm, đặt, thanh toán; kiểm CSP và header của bản build |
| Mobile (Flutter) | `flutter analyze`, kiểm file sinh (build_runner) khớp mã nguồn, `flutter test` |
| Infra | Kiểm cú pháp compose, lint workflow (actionlint) |
| Docker images | Build image API và web (không push) |

Ngoài ra có `deploy.yml` (triển khai Render và Cloudflare Pages) và `release-apk.yml` (phát hành APK qua GitHub Releases).

**Trạng thái thật:**
- PR nháp #43 của nhánh dùng để CI chạy, không merge.
- Lần CI xanh gần nhất là run 48954611848 (commit `4198837`, giữa Đợt 12).
- Từ chiều 12/12/2026, tài khoản đã dùng hết số phút GitHub Actions của gói Free. GitHub không khởi động job nào: mỗi job đỏ sau 2–5 giây, chưa chạy dòng mã nào. Số phút được cấp lại ngày 1/1/2027.
- Trong thời gian đó, mọi thay đổi được kiểm bằng các lệnh test giống các job CI, chạy trên máy dev. Kết quả lần chạy cuối:

| Phần | Lệnh chạy trên máy | Kết quả |
|---|---|---|
| Backend (.NET), 20/12/2026 | `backend/scripts/test-in-docker.sh` (chạy trong Docker vì Smart App Control chặn DLL test trên Windows) | Unit **2247/2247**, Integration **1151/1151** (PostgreSQL thật qua Testcontainers), AiEval **49/49**; 0 lỗi |
| Mobile (Flutter), 21/12/2026 | `mobile/scripts/test.sh`; `flutter analyze` trên các tệp sửa | **1238 qua**, 0 lỗi; 35 test bỏ qua theo cấu hình như CI (tag `screenshots` ảnh golden, `contract` cần backend thật, `tool`); analyze sạch |
| Web (React), 21/12/2026 | `npx vitest run`, `npm run lint` | **696/696**, eslint sạch |

Các job E2E (Playwright), Infra và Docker images không chạy lại trên máy trong lần này. Khi có lại phút CI, cần đẩy lại nhánh để CI chạy đủ 6 job.

## 4.7. Hạn chế đã biết

1. TTFT < 3 s chưa đạt với 7B trên GPU 4 GB (4,6 s).
2. "Em chưa hiểu" với 3B đạt 0,78, dưới ngưỡng 0,80. Gợi ý bài lời văn ở chế độ nhanh 3B chỉ đúng 9–10/15, đổi lại nhanh.
3. Chưa thử lại trên điện thoại thật sau Đợt 10. Lần thử thật duy nhất (11/12) phát hiện 5 lỗi, đã sửa.
4. Trạng thái tạm (kiểm tra nhanh, hỏi đáp ẩn danh, hàng đợi bài ôn, Quiz Battle) nằm trong bộ nhớ, nên chỉ đúng với một instance API và mất khi khởi động lại. Riêng lời mời khách đã lưu CSDL (Đợt 17).
5. Lớp nhóm dùng mesh, không mở rộng quá 5 người.
6. Whisper: từ Đợt 15 dùng large-v3-turbo + câu mồi theo môn, WER trên 20 câu giọng thật (FLEURS) giảm 58,8% → 7,1%; đổi lại mỗi khúc 15 s cần ~15 s để chép. Chưa đo trên lời giảng toán thật. Bảng chuẩn hoá thuật ngữ mới phủ môn Toán.
7. Bản cloud: Render Free ngủ sau 15 phút; chưa khai IPN VNPay thật; chưa có Cloudflare Tunnel tới Ollama.
