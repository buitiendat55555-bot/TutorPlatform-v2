# Chương 4. Cài đặt và kiểm thử

Mọi số liệu trong chương lấy từ lần chạy thật, có ghi nguồn. Chỗ chưa đạt hoặc chưa đo được ghi rõ là **chưa**. Ảnh màn hình ứng dụng chụp trên máy ảo Android (1080×2400) với stack demo local, ở Đợt 12, sau khi làm lại giao diện "Vở ô li". Đường dẫn ảnh tính từ thư mục `docs/bao-cao-do-an/`.

## 4.1. Môi trường cài đặt

| Thành phần | Cấu hình |
|---|---|
| Máy phát triển và đo | Windows 11, GPU NVIDIA RTX 3050 Laptop **4 GB bộ nhớ đồ hoạ (Video RAM, VRAM)**, 16 GB bộ nhớ trong (Random Access Memory, RAM) |
| Backend | .NET 10, ASP.NET Core 10, EF Core + Npgsql, PostgreSQL 17 + pgvector (Docker) |
| AI | Ollama trên máy (không chạy trong Docker để dùng được GPU), Whisper.net ggml `large-v3-turbo` (`base` khi chạy `--fast-speech`) |
| Mobile | Flutter (Dart 3), Android minSdk 24, máy ảo Android `GiaSuViet` |
| Web | React 19 + TypeScript + Vite |
| Demo local | `infra/scripts/demo-local.sh --reset --start-in 16 [--fast] [--lan]`: dựng API (cổng 5081), web (5174), CSDL có seed, hẹn giờ mở phòng học sau 16 phút |

Mã nguồn công khai: https://github.com/buitiendat55555-bot/TutorPlatform-v2

Mã nguồn tổ chức theo monorepo (mục 3.4): `backend/`, `mobile/`, `web/`, `ai/` (prompt, script tải mô hình, bộ đánh giá), `infra/` (Docker Compose), `docs/`.

Có hai môi trường triển khai, đều miễn phí (ADR 0015):

1. **Local đầy đủ**: Docker Compose + Ollama trên máy. AI chạy hoàn toàn offline.
2. **Cloud demo**: Neon (PostgreSQL + pgvector), Render (API, Docker) và Cloudflare Pages (web). AI dùng Gemini qua cờ tường minh. Địa chỉ web: https://tutorplatform-1ex.pages.dev

Ngày 21/12/2026, toàn bộ Đợt 0–21 đã được gộp vào nhánh `main` và triển khai lên cloud; CSDL trên Neon đã áp đủ 31 migration và 14/14 bước thử nhanh trên cloud đều qua. Bản cloud không chạy Whisper, nên chép lời giảng, hỏi bằng giọng nói và các tính năng dựa trên lời giảng chỉ có ở bản local.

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

Ảnh golden 360 dp của các công cụ trong lớp (đồng hồ giải lao, lời giảng trực tiếp, kiểm tra nhanh, bảng xếp hạng) ở Phụ lục B (mục B.9).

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

Ảnh chế độ tối (bảng đen) dùng hậu tố `-toi-sau`. Ảnh từng màn ở `docs/screenshots/`.

### 4.2.4. Lớp học mở cho khách và hoàn thiện giao diện (Đợt 16–17)

Gia sư bấm "Mời khách (mã QR)" trong lớp. Người xem (ví dụ thành viên hội đồng) quét mã, ghi tên và vào trang web `/khach/<mã>`, không cần tài khoản. Khách không có camera hay micro, chỉ thả cảm xúc, trả lời kiểm tra nhanh kiểu Kahoot, gửi câu hỏi ẩn danh kiểu Slido và bình chọn. Màn trình chiếu `/trinh-chieu/<mã>` cho máy chiếu hiện mã QR, bảng xếp hạng, kết quả bình chọn và câu hỏi nổi bật, cập nhật trực tiếp qua SignalR bằng vé chỉ đọc. Từ Đợt 17, lời mời lưu trong CSDL (chỉ giữ băm SHA-256 của vé) nên khởi động lại API không làm khách mất kết nối.

Đợt 17 hoàn thiện thêm hiệu ứng mở khoá huy hiệu và chuỗi ngày học, hộp ký hiệu toán trên bảng trắng (app), biểu đồ dòng tiền 30 ngày ở trang quản trị và hiệu ứng chuyển trang (web). Mô tả chi tiết và ảnh chụp các màn này ở Phụ lục B, mục B.1 và B.2.

### 4.2.5. Cảnh báo học viên treo máy

Theo yêu cầu của giảng viên hướng dẫn, ngày 25/12/2026 nhóm bổ sung tính năng cảnh báo khi học viên vào lớp nhưng không thật sự theo dõi buổi học (ADR 0030). Gia sư mở "Công cụ lớp", chọn "Nhắc treo máy" và bật riêng từng mục:

- **Không có mặt trước camera**: cảnh báo khi không thấy khuôn mặt học viên liên tục quá số phút gia sư đặt (1–60 phút, gợi ý sẵn 15 phút), kể cả khi học viên tắt camera.
- **Không chạm vào màn hình**: cảnh báo khi học viên không thao tác quá số phút gia sư đặt (gợi ý sẵn 10 phút).
- **Rời khỏi ứng dụng**: cảnh báo khi học viên chuyển sang ứng dụng khác hoặc tắt màn hình quá 10 giây.

| Gia sư đặt mức nhắc | Gia sư nhận cảnh báo | Học viên được báo trước | Học viên được nhắc |
|---|---|---|---|
| ![](../screenshots/nhac-treo-may/gs1.png) | ![](../screenshots/nhac-treo-may/gs2.png) | ![](../screenshots/nhac-treo-may/hv1.png) | ![](../screenshots/nhac-treo-may/hv3.png) |

> Hình 4.5. Cảnh báo học viên treo máy trên ứng dụng gia sư và học viên.

Học viên luôn biết gia sư đang bật mục nào và được nhắc trước tối đa một phút với hai mục đầu; giờ giải lao không tính. Khuôn mặt được nhận diện ngay trên máy học viên bằng thư viện ML Kit của Google; ứng dụng không gửi và không lưu ảnh, chỉ báo kết quả cho gia sư. Thư viện này có gửi số liệu sử dụng, không kèm ảnh, về Google.

Lần chạy test ngày 25/12/2026 trên bản phát triển ở máy của nhóm đều đạt: Unit 2295, Integration 1157, mobile 1262. Bản này có thêm một số sửa đổi chưa đưa lên GitHub, nên mã nguồn trên GitHub có ít test hơn (Unit 2266, đều đạt). Tính năng cũng đã được chạy thử với đủ thời gian thật (15 phút, 5 phút và 10 giây) trên bản ứng dụng chạy trong trình duyệt, nối với backend thật và dùng đoạn quay sẵn thay cho camera; cả ba cảnh báo đều hiện đúng. Phần còn hạn chế nêu ở mục 4.7.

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
| Đợt 9 (kiểm tra toàn bộ) | 2050 | 1130 | — | 975 + 268 | 648 |
| Đợt 13 | 2092 | 1137 | 37 | 1143 + 332 | 650 |
| Đợt 17 | 2159 | 1147 | 49 | 1226 + 350 | 690 |
| Đợt 21 (lần chạy cuối) | **2247** | **1151** | **49** | **1238** + 350 | **696** |

Bảng đủ 14 mốc kèm chú thích từng lần không chạy lại ở Phụ lục B (mục B.3).

Nguồn: ghi chú từng đợt trong `docs/ROADMAP.md`. Cách chạy trên máy dev:

- **Backend** chạy test trong Docker (`backend/scripts/test-in-docker.sh`), vì Smart App Control của Windows chặn thư viện liên kết động (Dynamic-Link Library, DLL) của test trên máy dev.
- **Mobile** chạy bằng `mobile/scripts/test.sh`, có timeout chống treo. Các test ảnh golden (350 ảnh) được tách riêng và chạy bằng `--tags screenshots`.

### 4.3.3. Kiểm thử tự động kịch bản demo trên máy ảo (Đợt 13)

`mobile/integration_test/demo_flow_test.dart` chạy **ứng dụng thật** trên máy ảo Android, nối với backend và AI local, đi lần lượt theo `docs/KICH-BAN-DEMO-HOI-DONG.md`: đăng nhập học viên, gợi ý gia sư bằng ngôn ngữ tự nhiên, đặt lịch và thanh toán, phòng học 1-1, trợ giảng, chụp bài, bài ôn, học tập trung; rồi đăng nhập gia sư, vào lớp nhóm, mở đồng hồ giải lao và kiểm tra nhanh. Chạy bằng một lệnh `mobile/scripts/demo-e2e.sh`.

**Kết quả lần chạy cuối** (2026-12-13, 08:41): **xanh toàn bộ** sau 5 phút 23 giây, đủ 12 bước, trên máy ảo RAM 2 GB với stack `--lan --fast` (model 3B). Trước khi xanh, kịch bản đã chạy khoảng 19 lượt và tìm ra **4 lỗi thật** mà widget test không bắt được (WebView thanh toán trên máy ảo, WebView khi APK trỏ địa chỉ IP (Internet Protocol) LAN, icon là logo Flutter, màn đỏ khi thêm chữ lên bảng trắng). Mỗi lỗi đã sửa và có test chặn hồi quy; nguyên nhân và cách sửa ở Phụ lục B (mục B.4).

### 4.3.4. Diễn tập demo và video giới thiệu (Đợt 18–20)

- **Đợt 18.** Kịch bản demo tự động thêm bước hỏi đáp ẩn danh và bắt buộc vào lớp 1-1. Chạy **3/3 lần liên tiếp sau `--reset` đều qua** (440–503 s).
- **Đợt 19.** Quay tự động video giới thiệu khoảng 10 phút (bản dựng lại ở Đợt 21 dài 10 phút 50 giây) (1080p, lời đọc tiếng Việt, phụ đề) trên máy ảo, hai màn gia sư và học viên cạnh nhau. Khi quay tìm ra **4 lỗi thật**, đã sửa và có test:
  - `--reset` buổi tối (qua nửa đêm) làm mất buổi 1-1;
  - vé màn trình chiếu chỉ cần mã QR công khai;
  - buổi 1-1 hiện khung đen khi đối phương tắt camera;
  - thông báo "Bài ôn đã sẵn sàng" che nút, và widget "Buổi học tới" bị cắt dòng.

  Kiểm tra nhanh bằng 7B mất 98–150 s trên GPU 4 GB, nên thêm chế độ demo `--fast-quiz` (3B); mặc định vẫn 7B.
- **Đợt 20.** Chạy lại toàn bộ test (mục 4.3.2) và diễn tập kịch bản demo tự động 2 lần sau `--reset` với mã mới: **2/2 lần liên tiếp sau `--reset` đều qua** (kịch bản 6 phút 27 giây và 5 phút 15 giây); kiểm tra nhanh 3B đạt ngay lần soạn đầu (8,1–8,7 s), gợi ý bài chụp 3B 10,7–11,3 s.

### 4.3.5. Bản release Android và dung lượng APK (Đợt 13)

Bản release trỏ IP LAN (package riêng `vn.edu.tutorplatform.lan`) được thử trên máy ảo với các luồng đăng nhập, trợ giảng streaming, đặt lịch và thanh toán qua WebView, xin quyền camera/micro, phòng học 1-1 và lớp nhóm, đồng hồ giải lao. Logcat không có crash hay lỗi do R8; **không phát hiện lỗi nào chỉ xảy ra ở bản release**. Nhờ tách theo giao diện nhị phân ứng dụng (Application Binary Interface, ABI), làm rối mã Dart và nén thư viện native, APK cho điện thoại arm64 giảm từ **109,7 MB xuống 19,6 MB** (khoảng 82 %). Bảng dung lượng từng cách build và ảnh bản release ở Phụ lục B (mục B.5).

### 4.3.6. Rà soát mã và bảo mật

- **Đợt 9.** Rà soát bảo mật toàn nhánh bằng lệnh `/security-review` của Claude Code: không có lỗ hổng mức cao hoặc trung bình. Rà soát mã mức cao cùng rà trường hợp biên và hiệu năng ra 18 mục: 0 nghiêm trọng, 6 trung bình (đã sửa), 5 nhỏ (đã sửa), 7 nhỏ (ghi lại). Chi tiết ở `docs/KIEM-TRA-TOAN-BO.md`.
- **Đợt 18.** Chạy lại `/security-review` trên phần khác với `main`: không có lỗ hổng mức cao hoặc trung bình. `/code-review high` tìm ra 3 lỗi ở API khách. Hai lỗi quan trọng đã sửa ngay, có test: khách của lời mời cũ hoặc hết hạn vẫn nhận sự kiện lớp, và mỗi lần quét lại mã QR chiếm thêm một chỗ khách. Rà bảo mật có thêm một ghi chú mức thấp, cũng đã sửa: bảng xếp hạng gửi cho khách lộ id và họ tên học viên. Lỗi nhỏ còn lại (ai có mã cũng xin được vé màn trình chiếu) sửa ở Đợt 19: vé cần khoá riêng của gia sư.
- **Đợt 10.** Rà từng dòng mã chỉ có trên `main`. Sửa lỗi chat gửi lại tạo tin trùng (migration `AddMessageClientId`) và lỗi mã giảm giá chặn nhầm. Nâng hai gói NuGet có lỗ hổng đã công bố.

## 4.4. Đánh giá trợ giảng AI

### 4.4.1. Chất lượng

Đo trên Ollama thật, cấu hình máy ở mục 4.1.

| Bộ đánh giá | Mô hình | Kết quả | Nguồn |
|---|---|---|---|
| RAG 30 câu | 7B | Recall@5 0,97; câu trả lời đạt 0,97; trích dẫn hợp lệ 1,00; chống chèn lệnh 1,00; từ chối ngoài phạm vi 1,00; không bịa nguồn 1,00. **Mọi ngưỡng đạt** | ADR 0013, 0014, 0020 |
| RAG 30 câu | 3B | Không đạt (câu trả lời 0,70). Vì vậy không dùng 3B cho RAG | ADR 0013 |
| Gợi ý gia sư, 5 nhu cầu | 7B | 5/5 | ADR 0014 |
| "Em chưa hiểu" | 7B / 3B | 0,89 / 0,78 (ngưỡng 0,80: **3B chưa đạt**) | `ai/eval/README.md` |
| Bài lời văn 15 bài (Đợt 7) | 7B | Đúng 14/15; 13 nhãn "đã kiểm" đều đúng; trung vị 81 s | `docs/BAO-CAO-DOT-7.md` |
| Bài lời văn 15 bài (Đợt 10) | 3B (nhanh) | Đúng 9/15; **6 nhãn "đã kiểm" đều đúng**; 5–18,5 s mỗi bài | `docs/BAO-CAO-DOT-10.md` |
| Bài ôn từ buổi học, 10 ca | 7B / 3B | Đủ bộ 9/10 (120 s) / 8/10 (20 s) | `docs/BAO-CAO-DOT-8.md` |
| Câu kiểm tra nhanh, 20 lần soạn × 3 câu (Đợt 20) | 3B | Câu lỗi (cụt, trùng, sai hoặc thiếu đáp án đúng) **14/54 → 0/57**; lần hỏng hẳn 2/20 → 1/20; trung vị 6,5 s | ADR 0029 |
| Chụp bài: 5 bài của kịch bản demo + 1 ảnh mới (Đợt 20) | 3B / 7B | Bài hình chữ nhật gõ đề: "đã kiểm" 4/4 trong 10–12 s (3B); 4 bài gõ đề với 7B đều "đã kiểm" (56–83 s); ảnh phương trình bậc hai luôn "chưa chắc" | `KICH-BAN-DEMO` mục 5 |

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

`.github/workflows/ci.yml` chạy trên mỗi push và pull request với 6 job: Backend (.NET), Web (React), E2E (Playwright), Mobile (Flutter), Infra và Docker images; nội dung từng job ở Phụ lục B (mục B.6). Ngoài ra có `deploy.yml` (triển khai Render và Cloudflare Pages) và `release-apk.yml` (phát hành APK qua GitHub Releases).

**Trạng thái thật:**
- Yêu cầu hợp nhất (pull request, PR) #43 đã gộp Đợt 0–21 vào `main` ngày 21/12/2026 (commit `9542881`). Vì hết phút GitHub Actions, bản này được triển khai lên cloud bằng tay.
- Trước khi hết phút, lần CI chạy đủ và xanh gần nhất là run 48954611848 (commit `4198837`, giữa Đợt 12).
- Từ chiều 12/12/2026, tài khoản đã dùng hết số phút GitHub Actions của gói Free. GitHub không khởi động job nào: mỗi job đỏ sau 2–5 giây, chưa chạy dòng mã nào. Số phút được cấp lại ngày 1/1/2027.
- Trong thời gian đó, mọi thay đổi được kiểm bằng các lệnh test giống các job CI, chạy trên máy dev. Kết quả lần chạy cuối:

| Phần | Lệnh chạy trên máy | Kết quả |
|---|---|---|
| Backend (.NET), 20/12/2026 | `backend/scripts/test-in-docker.sh` (chạy trong Docker vì Smart App Control chặn DLL test trên Windows) | Unit **2247/2247**, Integration **1151/1151** (PostgreSQL thật qua Testcontainers), AiEval **49/49**; 0 lỗi |
| Mobile (Flutter), 21/12/2026 | `mobile/scripts/test.sh`; `flutter analyze` trên các tệp sửa | **1238 qua**, 0 lỗi; 35 test bỏ qua theo cấu hình như CI (tag `screenshots` ảnh golden, `contract` cần backend thật, `tool`); analyze sạch |
| Web (React), 21/12/2026 | `npx vitest run`, `npm run lint` | **698/698**, eslint sạch |
| E2E (Playwright), 21/12/2026 | `npx playwright test` | **110/110**; kiểm CSP trên bản build 5/5 |

Số test web tăng từ 696 (Bảng 4.3) lên 698 vì bổ sung test cho các lỗi tìm ra khi chạy lại E2E trước lúc gộp. Hai job Infra và Docker images không chạy lại trên máy trong lần này.

## 4.7. Hạn chế đã biết

1. TTFT < 3 s chưa đạt với 7B trên GPU 4 GB (4,6 s).
2. "Em chưa hiểu" với 3B đạt 0,78, dưới ngưỡng 0,80. Gợi ý bài lời văn ở chế độ nhanh 3B chỉ đúng 9–10/15, đổi lại nhanh.
3. Chưa thử lại trên điện thoại thật sau Đợt 10. Lần thử thật duy nhất (11/12) phát hiện 5 lỗi, đã sửa.
4. Trạng thái tạm (kiểm tra nhanh, hỏi đáp ẩn danh, hàng đợi bài ôn, Quiz Battle) nằm trong bộ nhớ, nên chỉ đúng với một instance API và mất khi khởi động lại. Riêng lời mời khách đã lưu CSDL (Đợt 17).
5. Lớp nhóm dùng mesh, không mở rộng quá 5 người.
6. Whisper: từ Đợt 15 dùng large-v3-turbo + câu mồi theo môn, WER trên 20 câu giọng thật (bộ dữ liệu FLEURS – Few-shot Learning Evaluation of Universal Representations of Speech) giảm 58,8% → 7,1%; đổi lại mỗi khúc 15 s cần ~15 s để chép. Chưa đo trên lời giảng toán thật. Bảng chuẩn hoá thuật ngữ mới phủ môn Toán.
7. Bản cloud: Render Free ngủ sau 15 phút; chưa khai IPN VNPay thật; chưa có Cloudflare Tunnel tới Ollama; chưa thử gọi video giữa hai máy.
8. Cảnh báo treo máy: chưa thử bằng camera của điện thoại thật; chưa theo dõi được học viên học trên web; ảnh chân dung đặt trước camera vẫn được tính là có mặt.
