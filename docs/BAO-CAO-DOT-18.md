# Báo cáo Đợt 18: chốt bản bảo vệ

Ngày 2026-12-19, nhánh `feat/lop-hoc-tuong-tac`. Không thêm tính năng lớn. Thứ tự làm theo ưu tiên của yêu cầu:
1 → 2 → 3 → 4 → 5 → 7 → 8 → 6. Mỗi phần một commit riêng và đã đẩy lên nhánh. Không đụng `main`, Neon, Render,
Cloudflare. Không đọc `C:\DoAn\keys`: mật khẩu demo chỉ đi qua `demo-local.sh` và `demo-e2e.sh`, không in ra.

## Tóm tắt

| # | Việc | Kết quả | Commit |
|---|---|---|---|
| 1 | Dọn ổ C | ☑ Còn trống **2,5 GB → 93 GB** (cuối đợt 88 GB, sau khi build lại). Phần lớn lấy lại từ đĩa ảo Docker: 115 GB → 26,6 GB | (không có mã) |
| 2 | Rà lỗi so với `main` | ☑ `/code-review high` ra 3 lỗi API khách, `/security-review` không có lỗ hổng mức cao/trung bình và có 1 ghi chú lộ tên học viên. Đã sửa 3 lỗi + ghi chú đó, mỗi lỗi có test. Còn 1 mục nhỏ ghi lại | `0a18a11` |
| 3 | Diễn tập demo tự động | ☑ Kịch bản có thêm hỏi đáp ẩn danh, vào lớp 1-1 là bắt buộc. **3/3 lần liên tiếp sau `--reset` đều qua** (440–503 s). Tìm ra 2 lỗi của kịch bản test | `24a8301` |
| 4 | Video dự phòng | ☑ 6 video, mỗi video một luồng (8–112 s), ở `C:\DoAn\demo-du-phong\`. Không quay màn đăng nhập. Khi quay tìm ra **1 lỗi seed thật**: reset buổi tối mất buổi 1-1. Đã sửa, có test | `f1e161b`, `bdea4b8` |
| 5 | Dữ liệu demo | ☑ 10 học viên, 42 buổi đã học có đánh giá (tổng **48 đánh giá**), đủ Toán/Lý/Hoá/Anh/Văn. Thêm bài ôn buổi Hoá + IELTS. Ví có giao dịch thanh toán và giải ngân | `6e639fb` |
| 7 | Kế hoạch gộp `main` | ☑ Danh sách 5 migration chờ áp Neon (có `AddGuestInvites`), trình tự gộp + deploy sau 1/1/2027. **Không gộp, không deploy** | commit docs |
| 8 | Slide + báo cáo này | ☑ 10 câu hỏi về tính năng mới trong `SLIDE-BAO-VE.md` | commit docs |
| 6 | Bảng trắng cho khách | ☐ Không làm. Hết thời gian sau khi xong 1–5, 7, 8; không đổi luồng cũ sát ngày bảo vệ | — |

- **Lỗi thật tìm thêm khi quay video:** seed bỏ buổi 1-1 "sắp diễn ra" khi `--reset` sau khoảng 22:00 (mục 4).
- **Không có migration mới.** Danh sách chờ áp Neon vẫn là 5 migration của các đợt trước (`docs/KE-HOACH-GOP-MAIN.md`, mục 8).
- Không có ADR mới.

## 1. Dọn ổ C

Ghi bằng `df` và `docker system df`:

| | Trước | Sau |
|---|---|---|
| Ổ C còn trống | **2,5 GB** (236/238 GB đã dùng) | **93 GB** ngay sau khi dọn; 88 GB cuối đợt (sau khi build lại image và APK) |
| `docker_data.vhdx` | 115 GB | 26,6 GB |
| Docker build cache | 71,5 GB | 0 (cuối đợt 3,6 GB do build lại) |
| Docker image | 46 image, 30,5 GB | 33 image, 13,7 GB |

Đã làm:
- Xoá 4 container đã thoát từ nhiều tuần trước.
- Xoá image cũ không dùng: `tp-api-*` thử nghiệm, `tpsmoke-*`, `tutorplatform-offline-api`, `ghcr.io/cirruslabs/flutter` (7 GB), `ollama/ollama` (8,5 GB). Ollama chạy trực tiếp trên máy, nên image Docker của Ollama không dùng tới.
- `docker volume prune`: chỉ xoá volume **ẩn danh** (35 volume, sót lại từ Testcontainers).
- `docker builder prune -a`.
- `npm cache clean`, cache http/temp của NuGet, các thư mục `%TEMP%` của flutter_tools, wsl-crashes, DockerDesktopUpdates, DiagOutputDir.
- `flutter clean` trong `mobile/`.

Dọn xong bên trong, `docker_data.vhdx` vẫn 115 GB vì tệp không phải sparse. Vì vậy:
1. `fstrim` trong máy ảo Docker;
2. dừng Docker Desktop và `wsl --shutdown`;
3. `diskpart compact vdisk` (máy có quyền admin), còn 26,6 GB;
4. khởi động lại Docker. Stack `tpdemo` và `tutorplatform` tự chạy lại (restart `unless-stopped`), đều healthy.

**Không xoá:**
- volume có tên: `tpdemo_pgdata`, `tpdemo_whisper_models`, `tpdemo_api_uploads`, `tutorplatform_*`;
- model Ollama: `qwen2.5:7b/3b-instruct`, `qwen2.5vl:3b`, `nomic-embed-text`;
- model Whisper;
- cache Gradle `9.3.1` (là bản đang dùng, không có bản cũ) và gói NuGet.

Không dọn thư mục build ở bản checkout `C:\DoAn\TutorPlatform` (nhánh `main`): công cụ từ chối, đúng luật "không đụng main".

## 2. Rà lỗi toàn bộ thay đổi so với `main`

Diff nhánh so với `main` rất lớn: 1 710 tệp, khoảng 115 000 dòng thêm. Hai lượt rà chạy song song.

### 2.1. `/security-review`

**Không có lỗ hổng mức cao hoặc trung bình** đạt ngưỡng tin cậy. Riêng API cho khách đã kiểm:
- **Token:** 256 bit ngẫu nhiên (`RandomNumberGenerator`). Chỉ lưu băm SHA-256, cả trong bộ nhớ lẫn CSDL. Token dài quá 128 ký tự bị từ chối. Token khách không phải JWT, nên không gọi được API hay hub của học viên.
- **Giới hạn:**
  - hạn tối đa 120 phút và không quá giờ đóng phòng;
  - 1–30 khách, kiểm trong khoá;
  - tối đa 3 vé máy chiếu, không tính vào số khách;
  - vào bằng mã bị giới hạn 10 lần/phút/IP.
- **Quyền:** chỉ gia sư của buổi được tạo, xem và thu hồi lời mời. Vé máy chiếu bị chặn ở mọi lệnh ghi. Khách không có bảng trắng, WebRTC hay lời giảng.
- **Dữ liệu người khác:**
  - đáp án kiểm tra nhanh chỉ lộ khi câu đã đóng;
  - hỏi đáp không có id hay tên người hỏi;
  - bình chọn không lộ ai chọn gì.
- **CORS:** không đổi trên nhánh. Chỉ `WithOrigins` theo danh sách, không `AllowAnyOrigin`; hub khách không gửi cookie.

Ghi chú mức thấp đã sửa (xem 2.3): bảng xếp hạng gửi cho khách có `UserId` và họ tên đầy đủ của học viên.

### 2.2. `/code-review high`: 3 lỗi

| # | Lỗi | Mức | Xử lý |
|---|---|---|---|
| 1 | Khách của lời mời đã bị **tạo lại**, **hết hạn**, hoặc khách sửa client để bỏ qua lệnh ngắt sau khi bị thu hồi, vẫn ở trong nhóm SignalR của buổi. Họ tiếp tục nhận câu hỏi kiểm tra nhanh, hỏi đáp, bình chọn và bảng xếp hạng | Quan trọng | **Đã sửa** |
| 2 | Mỗi lần quét lại QR hoặc mở tab mới chiếm thêm một chỗ khách, vì phiên chỉ lưu trong `sessionStorage`. Lớp báo "đủ khách" dù ít người xem | Quan trọng | **Đã sửa** |
| 3 | Ai có mã cũng xin được vé máy chiếu. Quá 3 vé thì vé cũ nhất bị thay, nên người cố tình có thể làm màn trình chiếu phải mở lại | Nhỏ (bên rà bảo mật xếp vào DoS, loại trừ) | **Ghi lại, chưa sửa.** Sửa đúng cần cấp vé từ phía gia sư (đổi luồng) |

### 2.3. Cách sửa (`0a18a11`)

- **Nhóm khách theo mã mời:** `RealtimeGroups.ClassroomGuests(session, code)`.
  - `IGuestInviteStore.GuestGroup` trả nhóm của lời mời **còn hiệu lực**. Hết hạn hoặc đã thu hồi thì trả `null` và không gửi gì.
  - Tạo lại lời mời thì khách của mã cũ nhận `GuestSessionEnded`.
  - `GuestBroadcaster` gom mọi chỗ gửi tới khách: hub lớp, hub khách, bắt đầu kiểm tra nhanh.
- **Web giữ phiên khách ở `localStorage`** tới khi lời mời hết hạn. Quét lại hay mở tab mới đều dùng lại token, không gọi `guest/join` nữa. Phiên hết hạn thì bị xoá.
- **Bảng xếp hạng cho khách** (`GuestLeaderboard`): tên rút gọn kiểu "Minh Anh N.", id thật thay bằng bí danh SHA-256 theo từng lượt kiểm tra (ổn định trong lượt để web dùng làm khoá dòng). Dòng của khách giữ nguyên. Học viên và gia sư vẫn thấy bảng đầy đủ.

Test:
- unit `GuestGroup` (theo lời mời, tạo lại thì đổi nhóm, hết hạn/thu hồi thì `null`) và `GuestLeaderboardTests`;
- integration `Dot18_RecreatedOrExpiredInvite_OldGuestsStopReceivingClassEvents`: khách mã cũ nhận `GuestSessionEnded` rồi không nhận `GuestQnaChanged`; hết hạn thì không ai nhận;
- integration: khách không thấy id hay họ tên học viên trên bảng xếp hạng;
- web: dùng lại phiên đã lưu mà không gọi `join`; phiên hết hạn bị xoá.

## 3. Diễn tập demo tự động

`mobile/integration_test/demo_flow_test.dart` chạy theo `docs/KICH-BAN-DEMO-HOI-DONG.md`:
1. học viên đăng nhập;
2. gợi ý gia sư bằng AI;
3. hồ sơ và đặt lịch;
4. **vào lớp 1-1** (nay bắt buộc), thả "Đã hiểu", **gửi câu hỏi ẩn danh**;
5. trợ giảng;
6. chụp bài (gõ đề) và gợi ý từng bước;
7. bài ôn;
8. học tập trung;
9. gia sư: trang chủ, lớp nhóm, viết đề lên bảng trắng, đồng hồ giải lao;
10. **kiểm tra nhanh kiểu Kahoot** do AI soạn từ bảng;
11. **gia sư mở hỏi đáp**, rồi rời lớp.

Chạy: `infra/scripts/demo-local.sh --reset --fast --whisper-volume --no-build`, rồi `mobile/scripts/demo-e2e.sh`. Máy ảo chạy `-memory 2048`. Lặp 3 lần, mỗi lần reset lại.

| Lần | Kết quả | Thời gian |
|---|---|---|
| 1 | Qua | 461 s |
| 2 | Qua | 440 s |
| 3 | Qua | 503 s |

**Trung thực về các lần hỏng trước đó:**
- **Lỗi kịch bản test 1:** hướng dẫn nhanh 3 trang (Đợt 17) che form đăng nhập ở lần mở đầu sau khi cài. `flutter test` cài lại app mỗi lần chạy nên lần nào cũng gặp. Đã thêm bước "Bỏ qua".
- **Lỗi kịch bản test 2:** thẻ ôn và quiz của bài ôn mẫu có cùng giờ tạo, nên thứ tự trong danh sách không cố định và test bấm nhầm quiz. Nay chọn đúng mục "Thẻ ôn buổi học: Toán (bài ôn mẫu)".
- **Máy ảo sập 2 lần** (mã 139), cả hai lần ngay sau khi cài app. Nhật ký máy ảo không ghi lý do. Lần đầu RAM còn khoảng 2 GB vì Gradle, Kotlin daemon và Docker chạy cùng lúc. Lần 2 rơi vào lần thứ 3 của loạt đầu (lần 1 và 2 của loạt đó đã qua). Đã mở lại máy ảo, dừng Gradle daemon sau mỗi lần, rồi chạy lại **cả loạt 3 lần**. Bảng trên là loạt thứ hai.
- Cả hai lỗi đều nằm ở kịch bản test, không phải lỗi của app.

## 4. Video dự phòng

`mobile/scripts/record-demo-videos.sh` chạy kịch bản tự động ở mục 3. Mỗi mốc bước của kịch bản bật hoặc tắt `adb shell screenrecord`, mỗi luồng một tệp. Tệp tối đa 180 s; luồng dài hơn được tách thành `-phan2`, `-phan3`…

Kết quả ở `C:\DoAn\demo-du-phong\` (ngoài repo), quay ngày 19/12 lúc 22:51–22:57:

| Tệp | Nội dung | Thời lượng |
|---|---|---|
| `01-hoc-vien-tim-gia-su-bang-AI-va-dat-lich.mp4` | Trang chủ, gợi ý gia sư bằng câu tự nhiên, hồ sơ, đặt lịch | 94,6 s |
| `02-hoc-vien-vao-lop-1-1-tha-cam-xuc-hoi-dap-an-danh.mp4` | Vào lớp 1-1, thả "Đã hiểu", gửi câu hỏi ẩn danh | 15,3 s |
| `03-tro-giang-AI-va-chup-bai-goi-y-tung-buoc.mp4` | Hỏi trợ giảng, chụp bài (gõ đề), gợi ý từng bước | 112,4 s |
| `04-bai-on-tu-buoi-hoc-va-hoc-tap-trung.mp4` | Thẻ ôn từ buổi học, bắt đầu học tập trung | 7,8 s |
| `05-gia-su-lop-nhom-bang-trang-dong-ho-giai-lao.mp4` | Gia sư vào lớp nhóm, viết đề lên bảng trắng, đồng hồ giải lao | 20,0 s |
| `06-gia-su-kiem-tra-nhanh-kieu-Kahoot-va-hoi-dap.mp4` | AI soạn kiểm tra nhanh từ bảng, chạy câu hỏi, mở hỏi đáp | 100,3 s |

- **Không lộ mật khẩu:** script dừng quay ở bước "Đăng nhập"/"Đăng xuất" và chỉ quay lại ở bước kế tiếp, nên màn đăng nhập không lên video. Mật khẩu chỉ đi qua `demo-e2e.sh` (đọc tệp env trong subshell, không in ra).
- **Đã kiểm:** đọc thời lượng từ header mp4 và trích một khung hình mỗi video (`ffmpeg` trong Docker). Khung đúng màn của luồng, không có màn đăng nhập.
- **Lưu ý khi dùng:** video quay ở tốc độ của test tự động. Luồng 02, 04, 05 rất ngắn vì test bấm liền tay. Khi trình bày nên tạm dừng hoặc tua chậm để giải thích. Luồng 01, 03, 06 dài vì chờ AI thật (3B, chế độ `--fast`).
- **Lỗi của script ở lần quay đầu:** `adb shell` chạy nền đọc chung stdin với vòng đọc log, nuốt mất các mốc bước nên chỉ ra luồng 01. Đã thêm `</dev/null` cho mọi lệnh adb.

### 4.1. Lỗi seed thật tìm ra khi quay (`bdea4b8`)

Lần quay thứ hai (reset lúc 22:32) hỏng ở bước "Vào lớp": không có buổi 1-1 nào. Log API ghi: `bỏ qua lịch "sắp diễn ra" của huy.bui… vì giờ 22:38 nằm ngoài lịch rảnh`.

- **Nguyên nhân:**
  - thầy Huy rảnh 00:00–23:30;
  - seed tạo lịch qua domain ở mốc 30 phút **làm tròn lên** (23:00), nên buổi 60 phút kết thúc 24:00, ngoài lịch rảnh;
  - seed còn đòi giờ chính xác (22:38–23:38) cũng nằm trong lịch rảnh;
  - hệ quả: **mọi lần `--reset` sau khoảng 22:00 đều mất buổi 1-1**. Nếu tập demo buổi tối trước ngày bảo vệ thì sẽ gặp.
- **Sửa:**
  - hàm thuần `DemoSeeder.SoonBookingStart` thử mốc làm tròn lên, rồi tới mốc ngay trước giờ chính xác (22:30–23:30 hợp lệ); buổi được dời sang giờ chính xác sau khi lưu, lệch dưới 30 phút;
  - chỉ bỏ khi buổi ở giờ chính xác vắt qua nửa đêm, tức reset sau khoảng 22:55. Domain không cho buổi qua ngày nên đây là giới hạn có chủ ý, log vẫn báo.
- **Test:**
  - 4 unit test (`DemoSoonBookingStartTests`): 22:32 cho mốc 22:30 (trước khi sửa thì bị bỏ), buổi chiều giữ mốc làm tròn lên, 23:05 bỏ, không có giờ chính xác thì như cũ;
  - integration `SeedingTests` cập nhật kỳ vọng.
- **Kiểm trên stack demo:** reset lúc 22:47 tạo buổi 22:54–23:54, video quay trên chính dữ liệu đó.

## 5. Dữ liệu demo

- `SeedData.History.cs`:
  - 10 học viên mới; 40 buổi đã học có đánh giá, cộng 2 buổi của Minh Anh;
  - mỗi buổi một ngày riêng (22–61 ngày trước), nên không trùng giờ của cùng gia sư hay cùng học viên;
  - nhận xét viết tự nhiên, có 3, 4 và 5 sao.
- Theo môn: Toán 9, Vật lý 4, Hoá học 9, tiếng Anh/IELTS/TOEIC 13, Ngữ văn 5, Sinh/Sử/Tin/Lập trình 4.
- Gia sư chưa được duyệt bị loại, vì seed bỏ qua lịch của họ (lần chạy test đầu bắt được điều này).
- Thanh toán và giải ngân ghi sổ qua đúng nghiệp vụ, nên **ví có giao dịch**: nhiều khoản thanh toán, giải ngân và phí nền tảng.
- `DemoSeeder.History.cs`: **bài ôn** (tóm tắt + thẻ ôn) cho buổi Hoá với thầy Phúc và buổi IELTS với thầy Quân của Minh Anh. Thêm vào buổi Toán đã có từ Đợt 8.
- Đã kiểm trên CSDL demo sau `--reset`: 48 đánh giá, 13 học viên, 7 tóm tắt/bài ôn mẫu.
- Test:
  - `SeedDataConsistencyTests`: ≥ 40 đánh giá, đủ môn chính, có 3–4 sao, nhận xét không trùng, gia sư dạy đúng môn/hình thức và đã duyệt, không trùng ngày;
  - `SeedingTests` đếm theo dữ liệu thay vì số cứng.
- Lộ ra một test sổ cái phụ thuộc thứ tự khi hai bút toán trùng giờ (hai buổi giải ngân cùng lúc). Test nay kiểm theo nhóm bút toán trùng giờ.

## 7. Kế hoạch gộp `main`

`docs/KE-HOACH-GOP-MAIN.md` thêm mục 8 cho thời điểm sau 1/1/2027:
- danh sách 5 migration chờ áp Neon;
- trình tự: kiểm Actions → PR + CI → kiểm fast-forward → sao lưu Neon → gộp → `deploy.yml` → kiểm sau deploy;
- lưu ý seed demo không tự chạy trên Render (`Seed__Demo=false`);
- những việc không được làm.

Sửa luôn chỗ sai cũ "4 migration" thành 5.

## 8. Slide

`docs/bao-cao-do-an/SLIDE-BAO-VE.md` thêm "10 câu hỏi về tính năng mới (Đợt 16–18)":
1. bảo mật khách quét QR;
2. khách làm được gì;
3. hỏi đáp ẩn danh;
4. chống gian lận kiểm tra nhanh;
5. vì sao AI chạy cục bộ;
6. tỉ lệ lỗi Whisper (58,8% → 7,1%, chưa đo trên lời giảng toán thật);
7. mesh tối đa 5 người;
8. màn trình chiếu;
9. dữ liệu demo là dữ liệu mẫu;
10. phương án khi demo hỏng.

## Kiểm thử

Chạy trên máy, sau commit cuối có mã (`bdea4b8`). Backend chạy trong Docker vì Smart App Control chặn DLL test trên máy.

| Phần | Lệnh | Kết quả |
|---|---|---|
| Backend AiEval | `bash backend/scripts/test-in-docker.sh` | 49/49 |
| Backend Unit | như trên | **2175/2175** (Đợt 17: 2159) |
| Backend Integration (Testcontainers) | như trên | **1148/1148** (Đợt 17: 1147) |
| Web | `npm run lint` + `npx vitest run` | lint sạch; **692/692** (67 tệp; Đợt 17: 690). Web không sửa thêm sau lần chạy này |
| Mobile | `flutter analyze` + `bash scripts/test.sh` | không có cảnh báo; **1226 qua**, 35 bỏ qua (ảnh golden chỉ chạy khi bật cờ, như các đợt trước) |
| Kịch bản demo trên máy ảo | `mobile/scripts/demo-e2e.sh` | 3/3 lần liên tiếp sau `--reset` (mục 3), thêm 1 lần khi quay video |

Test mới của đợt:
- unit: `GuestAccessTests` (nhóm khách theo lời mời), `GuestLeaderboardTests`, `DemoSoonBookingStartTests` (4), `SeedDataConsistencyTests` (4 test Đợt 18);
- integration: khách mã cũ/hết hạn không nhận sự kiện lớp, khách không thấy danh tính học viên; `SeedingTests` đếm theo dữ liệu;
- web: phiên khách dùng lại và hết hạn;
- `integration_test/demo_flow_test.dart`: hỏi đáp ẩn danh hai phía, vào lớp 1-1 bắt buộc.

## Chưa làm / hạn chế

- **Bảng trắng cho khách (mục 6):** không làm.
- **Vé máy chiếu** xin được bằng mã và vé cũ nhất bị thay (mục 2.2, lỗi 3): ghi lại, chưa sửa.
- **Máy ảo sập** khi RAM thấp lúc cài app (mục 3). Trước buổi bảo vệ nên tắt Gradle và trình duyệt thừa nếu chạy máy ảo cạnh Docker.
- **Reset sau khoảng 22:55** vẫn không có buổi 1-1: buổi 60 phút sẽ vắt qua nửa đêm, domain không cho. Ghi trong `KICH-BAN-DEMO-HOI-DONG.md`.
- Video dự phòng quay ở tốc độ test tự động, không có tiếng, không có thao tác của người thật.
- Chưa thử trên điện thoại thật.
- CI GitHub vẫn bị chặn vì thanh toán. Toàn bộ test chạy trên máy.
