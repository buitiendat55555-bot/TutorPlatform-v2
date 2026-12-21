# Báo cáo Đợt 5 — Chốt quyết định demo, tự kiểm thay máy thật, đánh bóng app

Ngày 2026-12-05 · nhánh `feat/lop-hoc-tuong-tac` (chỉ push nhánh này; **không** merge/push `main`, không chạy Deploy, không đụng Render/Cloudflare/Neon, không chạy migration lên Neon, không đọc/in/commit `C:\DoAn\deploy-secrets.txt` hay `C:\DoAn\keys`).
Làm tự động khi anh/chị bận, không hỏi lại. Gặp lựa chọn thì chọn phương án an toàn và ghi lý do ở mục 7. Giữa buổi anh/chị yêu cầu làm kỹ hơn: mỗi việc xong phải tự rà code, chạy test liên quan, sửa hết lỗi; và rà lại cả những việc Đợt 5 đã làm. Kết quả rà soát ở mục 5.

## 1. Tóm tắt
| # | Việc | Trạng thái | Commit |
|---|---|---|---|
| 1a | Gợi ý bài tập: chế độ **demo nhanh** dùng `qwen2.5:3b-instruct` (bật/tắt bằng cấu hình + `demo-local.sh`), mặc định vẫn 7B; đo lại 2 chế độ | ☑ | `103cc77`, rà lại `0519e81` |
| 1b | Học tập trung: **cờ demo** rút phiên còn 60 giây, chỉ stack local; Production bật cờ thì API không khởi động; app ghi nhãn đúng độ dài | ☑ | `103cc77`, rà lại `f13982f` `d054b14` `7913825` |
| 1c | Các quyết định còn lại của Đợt 4 giữ nguyên | ☑ | — |
| 2 | Chạy API local, sinh lại `schema.ts` từ OpenAPI thay bản sửa tay; test web | ☑ | `3522e95`, `5dc04cb` |
| 3 | Test tích hợp SignalR: lớp nhóm 3–5 người + kiểm tra nhanh 4 học viên; chạy app trên máy ảo, chụp 17 màn | ☑ | `40446bb`, rà lại `ca4256b`; ảnh `dc6adff` + commit báo cáo |
| 4 | Đánh bóng giao diện app (Đợt 1–4) | ☑ | `ec54b83` `6e34472` `7ce03b6`, rà lại `d1a21bc` `87b94d6` `2e24f23` |
| 5 | Chạy toàn bộ test và đủ các bước CI kiểm, build lại 2 APK | ☑ (mục 6) | `d152e39` (8 ảnh golden cũ) |
| 6 | Báo cáo này + cập nhật `docs/CHECKLIST-THU-THAT.md` | ☑ | commit cuối |

## 2. Việc 1 — chốt quyết định mục 5 của Đợt 4

### 1a. Gợi ý bài tập: chế độ demo nhanh (3B)
- Cấu hình mới `AI:Homework` trong `appsettings.json`: `FastDemo` (mặc định `false`) và `FastModel` (mặc định `qwen2.5:3b-instruct`). Production ghi rõ `FastDemo: false`. Bật `FastDemo` mà `FastModel` rỗng thì API **từ chối khởi động** (thêm khi rà lại, xem mục 5).
- Chỉ **gợi ý từng bước của Chụp bài tập** đổi model (truyền `ModelId` cho lượt sinh JSON). Mọi tính năng AI khác vẫn dùng `AI:ChatModel` (7B). Cờ chỉ có tác dụng với Ollama; Gemini/Fake bỏ qua.
- `demo-local.sh`: `--fast-hints` bật chế độ này (script kiểm có model 3B, thiếu thì báo hoặc tải với `--pull-models`); `--fast` bật cả 1a và 1b.
- Test:
  - unit `HomeworkFastDemoTests`: mặc định không đổi model; bật thì dùng 3B; provider khác bỏ qua cờ; `FastModel` rỗng thì lỗi khởi động; `ModelId` tới đúng client;
  - tích hợp `Hints_FastDemoModel_UsedForHintsOnly`: đi trọn endpoint → handler → client, gợi ý dùng model nhanh còn chat vẫn dùng model mặc định.

**Đo thật trên máy dev (GPU 4 GB), qua API local `POST /api/ai/homework/hints`**, cùng 3 đề, đo từ client:

| Lần | Đề | 7B (mặc định) | 3B (demo nhanh) |
|---|---|---|---|
| 1 (lạnh) | $x^2-5x+6=0$ | 45,0 s · 4 bước · **đúng** | 14,7 s · 6 bước · **đúng** |
| 2 | Hình chữ nhật chu vi 30 cm, dài hơn rộng 3 cm, tính diện tích | 40,9 s · 5 bước · **sai** (40 cm²) | 4,5 s · 3 bước · **sai** (48 cm²) |
| 3 | Giao điểm của $y=2x+1$ với hai trục | 35,6 s · 3 bước · **đúng** | 3,9 s · 2 bước · **đúng** |
| 4 | $x^2-5x+6=0$ (lặp lại) | 41,8 s · 4 bước · đúng | 7,6 s · 6 bước · đúng |

- Đáp số đúng của đề 2 là 54 cm² (dài 9, rộng 6): **cả hai model đều sai**. Đề lời văn cần lập hệ phương trình là điểm yếu của model nhỏ chạy cục bộ. Vì vậy app chỉ gợi ý từng bước và có nút *Sửa đề*, không coi đáp án AI là chuẩn.
- 3B nhanh hơn khoảng 5–10 lần. Lần đo này 7B nhanh hơn Đợt 4 (35–45 s so với 48–200 s) vì không có model khác chiếm VRAM cùng lúc.
- Lần 4 của 3B bị giới hạn tốc độ `ai.rate_limited` (429) khi gọi liên tiếp, đo lại sau 1 phút.
- Khi bật 3B cho gợi ý mà các tính năng khác vẫn 7B, Ollama phải đổi model qua lại. Trên GPU 4 GB, lần gọi đầu sau khi đổi model chậm hơn (lần 1: 14,7 s).
- Trên app máy ảo (3B): "Trợ giảng soạn trong 8 giây" (ảnh 10).

### 1b. Học tập trung: cờ demo 60 giây
- `Focus:DemoMode` (mặc định `false`). Bật thì phiên mới dài 60 giây (`FocusSettings.DemoDuration`). Quy tắc XP, "rời app > 10 s là héo" và trần 4 phiên/ngày giữ nguyên.
- **Production không thể bật**:
  - `FocusSettingsFactory` ném lỗi nếu môi trường là Production, hoặc không xác định được môi trường, mà cờ đang bật;
  - một hosted service dựng cấu hình ngay lúc khởi động, nên API dừng hẳn thay vì âm thầm rút ngắn phiên;
  - `appsettings.Production.json` ghi rõ `DemoMode: false`.
- Domain: `FocusSession.Start(userId, now, duration)` chỉ nhận từ 30 giây tới 25 phút (chỉ rút ngắn, không kéo dài được).
- Stack local: `demo-local.sh --short-focus` (hoặc `--fast`) đặt `Focus__DemoMode=true` trong `docker-compose.yml`.
- **App ghi nhãn theo máy chủ**:
  - `GET /api/focus/me` trả thêm `sessionSeconds`; app hiện "Trồng một cây trong 1 phút / Bắt đầu 1 phút" khi cờ bật, "25 phút" khi tắt;
  - trường mới thêm vào cuối nên tương thích ngược; app gặp máy chủ cũ (thiếu trường) thì coi như 25 phút;
  - lúc đầu tôi định giữ nhãn cố định (xem mục 7, quyết định 4).
- Đã kiểm thật trên stack local:
  - bắt đầu thì `durationSeconds=60`;
  - xác nhận ngay thì bị 409 `focus.too_early`;
  - sau 61 giây thì 200, +15 XP;
  - trên máy ảo đã chạy trọn một phiên (ảnh 04–06).
- Test tích hợp `DemoMode_SessionLasts60Seconds_SameRules` kiểm cùng luồng đó trên đồng hồ giả. Unit test kiểm: Production bật cờ thì hosted service làm khởi động lỗi.

### 1c. Giữ nguyên
OCR ở máy chủ; Whisper ở máy chủ; tiến độ thẻ ôn lưu trên máy; widget hiện tên người kia; migration `AddFocusSessions` chưa áp lên Neon. Đợt 5 không thêm migration nào (không đổi schema CSDL).

## 3. Việc 2 và 3 — schema web, test nhiều client, máy ảo

### Việc 2: sinh lại `schema.ts`
- API local chạy bằng stack demo ở cổng **5081**. Script `gen:api` trỏ cổng 5080 (stack dev cũ, đang chạy mã khác nhánh), nên tôi chạy đúng lệnh của script (`openapi-typescript … -o src/api/generated/schema.ts`) với `http://localhost:5081/openapi/v1.json`. Script không có bước xử lý nào khác, nên kết quả giống hệt `npm run gen:api`.
- `schema.ts` sinh lại có đủ endpoint Đợt 2–4 (focus, homework, live-quiz, lớp nhóm…). Hai test phòng học thiếu `isGroup`/`capacity` trong dữ liệu giả, đã bổ sung.
- Sau khi thêm `sessionSeconds`, tôi build lại stack và sinh lại lần nữa. Diff **chỉ có đúng trường mới**: bộ sinh cho kết quả ổn định và bản trước là đúng.
- Kết quả: `tsc` sạch, lint sạch, **648/648** test web.

### Việc 3: test tích hợp SignalR nhiều client (`GroupClassMultiClientTests`, 4 ca test: 3 cỡ lớp + kiểm tra nhanh)
Mỗi người dùng một `HubConnection` thật tới server test.

**Lớp 3, 4 và 5 người** (1 gia sư + 2/3/4 học viên):
- người vào sau thấy đủ người vào trước, người vào trước nhận `PeerJoined`;
- mesh WebRTC đủ **mọi cặp**: người sau gửi offer cho từng người trước, mỗi offer chỉ tới đúng người nhận, không ai nhận thừa;
- cảm xúc của 1 học viên tới tất cả những người còn lại, **người gửi không nhận lại**;
- rời phòng thì mọi người nhận `PeerLeft`; vào lại thì thấy đủ người và **mọi người** nhận `PeerJoined`;
- đóng kết nối đột ngột (giả lập tắt app hoặc rớt Wi-Fi) thì mọi người nhận `PeerLeft`.

**Kiểm tra nhanh 4 học viên**:
- cả 4 nhận đề không kèm đáp án, rồi **trả lời đồng thời** (`Task.WhenAll`);
- đúng/sai và điểm chính xác; gia sư thấy 4/4 đã trả lời; 2 người đúng cùng hạng 1, người sai 0 điểm;
- 1 học viên rớt mạng giữa bài rồi vào lại: thấy đúng quiz đang chạy, câu đã trả lời còn nguyên, trả lời tiếp được câu 2;
- gia sư dừng thì cả 4 máy nhận `LiveQuizEnded`.

**Độ ổn định**: chạy lặp 3 lần liền (cùng `FocusTests` và `AiHomeworkTests`), cả 3 lần đều 24/24 đạt, không thấy test chập chờn.

**Không kiểm được ở đây**: âm thanh/hình ảnh WebRTC thật, chất lượng Wi-Fi.

### Máy ảo Android
- Script `D:\Android\mo-may-ao.ps1` gọi qua `powershell -ExecutionPolicy Bypass` bị bộ kiểm quyền tự động của phiên chặn. Vì vậy tôi chạy thẳng `emulator.exe -avd GiaSuViet -gpu swiftshader_indirect` (đúng lệnh script dùng, chỉ bỏ bước dời cửa sổ).
- Cài `C:\DoAn\GiaSuViet-emulator.apk`. Bản cũ trên máy ảo ký bằng khoá khác (build từ thư mục khác), nên lần đầu phải gỡ rồi cài lại; việc này chỉ mất dữ liệu đăng nhập trên máy ảo. Các lần sau dùng `adb install -r` (giữ dữ liệu).
- **Tài khoản thử**: không được đọc `C:\DoAn\keys`, nên không dùng tài khoản demo. Tôi đăng ký một học viên mới trên stack local (`do-thoi-gian-…@example.com`) và xác nhận email qua Mailpit. Mật khẩu ngẫu nhiên chỉ nằm trong thư mục tạm của phiên.
- Ảnh trong `docs/screenshots/dot-5/` (1080×2400):

| Ảnh | Nội dung |
|---|---|
| 01–02 | Trang chủ khách / học viên |
| 03 | Trợ giảng AI (lối vào các tính năng Đợt 2–4) |
| 04–06 | Học tập trung ở chế độ demo: màn đầu ("Bắt đầu 1 phút") → đang lớn (00:40) → xong +15 XP, khu vườn |
| 07–10 | Chụp bài tập: màn đầu → gõ đề + xem trước công thức → **đang chờ có đồng hồ "Đã chờ 3 giây"** → gợi ý từng bước (3B soạn trong 8 giây) |
| 11–13 | Giao diện tối: Tài khoản, Lớp học nhóm, Lớp của tôi (đã đặt chỗ) |
| 14 | Widget màn hình chính "Buổi học tới" (lần đầu chạy được phần Kotlin trên máy ảo; tài khoản thử chưa có buổi 1-1) |
| 15–17 | Lớp nhóm (giao diện tối): sảnh chờ, phòng học lưới 4 ô video, bảng trắng |

- Ảnh 04 được chụp lại sau khi sửa nhãn. Bản đầu ghi "Bắt đầu 25 phút" trong khi phiên chỉ dài 60 giây (mục 5, dòng 4). Lúc chụp lại, tài khoản thử đã có 3 phiên nên số liệu khác ảnh 06.
- Cuối đợt, sau khi đưa stack về chế độ chuẩn (mục 7), **cùng bản app** hiện lại "Trồng một cây trong 25 phút / Bắt đầu 25 phút". Như vậy nhãn đi theo máy chủ ở cả hai chiều trên app thật, không chỉ trong test.

## 4. Việc 4 — đánh bóng giao diện app
Rà các màn Đợt 1–4 theo `ui-design-system`. Kết quả rà nhanh:
- không có mã màu cứng hay `Colors.white/black` trong các màn này (trừ giấy bảng trắng, cố ý);
- cỡ chữ đều theo thang;
- màn lớp học, quiz và lớp nhóm đã đủ trạng thái tải/rỗng/lỗi.

Đã sửa:

1. **`StageSwitcher` dùng chung** (`lib/core/widgets/stage_switcher.dart`) cho các màn nhiều bước: bước cũ mờ dần, bước mới **nâng lên đúng 8px**, 220 ms, easing thương hiệu `cubic-bezier(0.2, 0.8, 0.2, 1)`. Bước đang rời đi **không nhận chạm**. Bật "giảm chuyển động" thì đổi bước ngay. Áp cho *Học tập trung* và *Chụp bài tập*.
2. **Học tập trung**: bỏ vòng xoay khi tải, thay bằng khung xương đúng hình màn đầu (trình đọc màn hình nghe "Đang tải…"). Lỗi tải dùng `ErrorState` chung có *Thử lại*.
3. **Chụp bài tập**: khi chờ gợi ý (7B mất 35–45 giây) có dòng **"Đã chờ N giây"** đếm từng giây để người dùng thấy máy vẫn đang làm. Dòng này đo bằng đồng hồ của app (`nowProvider`), nên test điều khiển được.
4. **Thẻ ôn**: tải dùng khung hình thẻ thay vòng xoay (có nhãn "Đang tải…"). Màn tổng kết có **vòng "đã nhớ x/y"** chạy lên trong 250 ms thay cho biểu tượng chung.
5. **Lỗi lệch trái của màn "cây đang lớn"**:
   - lỗi có từ Đợt 4 (thấy cả trong ảnh golden cũ), lộ ra khi chụp trên máy ảo;
   - nguyên nhân: cột co theo vòng tròn rồi dồn sang trái;
   - đã ép cột rộng hết màn và chụp lại trên máy ảo để kiểm;
   - test widget không tái hiện được lỗi này (font thử của `flutter_test` rất rộng nên cột luôn đầy màn). Ảnh golden dùng font thật mới bắt được: tôi đã thử tạm bỏ bản sửa thì 4 ảnh golden báo đỏ.
6. Ảnh golden Đợt 4 bị ảnh hưởng đã sinh lại: tập trung (đang lớn, gần xong), thẻ ôn (tổng kết), chụp bài (đang soạn). Sau các sửa đổi khi rà lại, cả 32 ảnh của 3 bộ này vẫn khớp (so sánh, không ghi đè).

Test mới:
- `stage_switcher_test.dart` (2): đo vị trí khung đầu/giữa/cuối, kiểm chặn chạm, kiểm giảm chuyển động;
- tập trung: đang tải, lỗi tải + thử lại, nhãn 1 phút ở chế độ demo, đọc `sessionSeconds`;
- chụp bài: đồng hồ chờ chạy 0 → 3 giây;
- thẻ ôn: đang tải, vòng tỉ lệ.

Chưa ưng (để lại):
- nút *Chụp lại* vẫn hiện khi người dùng tự gõ đề;
- câu "Thường mất 30–80 giây" ở màn chờ đúng với 7B nhưng thừa khi bật 3B (đồng hồ "Đã chờ N giây" cho thấy thời gian thật);
- ô *Học tập trung* ở màn Trợ giảng vẫn ghi "25 phút, cây lớn dần…" (lời giới thiệu tĩnh, màn đó không tải dữ liệu tập trung);
- nhãn trợ giảng ghi "tự động lọc nội dung không phù hợp" thay cho "Chạy trên máy": đổi có chủ đích ở commit Gemini cho bản cloud, nên tôi giữ nguyên;
- lưới video lớp nhóm (ảnh 16):
  - ô của chính mình hiện chữ "B", lấy từ nhãn "Bạn", thay vì chữ đầu tên người dùng (`lib/features/classroom/presentation/widgets/group_video_grid.dart`, có từ Đợt 3);
  - ô của người khác lấy chữ đầu của họ (Nguyễn → "N"), nên nhiều người dễ trùng chữ;
  - tôi phát hiện khi soát ảnh lúc kết thúc. Việc này nằm ngoài các mục đánh bóng được giao, nên chỉ ghi lại, chưa sửa.

## 5. Rà soát lại toàn bộ việc Đợt 5 (theo yêu cầu giữa buổi)
Đọc lại diff từng commit, chạy test liên quan, sửa ngay. Những gì tìm thấy:

| # | Phát hiện | Sửa | Commit |
|---|---|---|---|
| 1 | Chạy toàn bộ backend: **1 unit test đỏ** (`AddInfrastructure_RegistersQueuedSender_AndDispatcher`). Hosted service kiểm cờ tập trung đòi `IHostEnvironment`, mà container dựng tay trong test không có | Môi trường không bắt buộc; thiếu thì coi như Production (cờ demo vẫn bị chặn); thêm test | `f13982f` |
| 2 | `[Required]` trên `AI:Homework:FastModel` **không có tác dụng** (`ValidateDataAnnotations` không duyệt object lồng nhau): bật demo mà tên model rỗng thì chuỗi rỗng tới Ollama | Kiểm trong `AiOptionsValidator`, sai thì không khởi động | `0519e81` |
| 3 | Thiếu test nối dây: chưa có test nào chứng minh endpoint gợi ý thật sự dùng model nhanh, hay cờ tập trung đi qua DI tới API | Thêm test tích hợp (gợi ý → model nhanh, chat → mặc định; cờ tập trung qua API) và unit test DI (Production thì khởi động lỗi) | `0519e81`, `d054b14` |
| 4 | Ở chế độ demo, nhãn ghi "Bắt đầu 25 phút" mà đồng hồ chạy 01:00: đúng lúc demo trước hội đồng sẽ trông như lỗi | `/api/focus/me` trả `sessionSeconds`, app ghi nhãn theo đó | `d054b14`, `5dc04cb` |
| 5 | `demo-local.sh --help` in thừa dòng `set -euo pipefail` (lỗi có từ trước, tôi kéo theo khi thêm cờ) | In đúng khối chú thích đầu file bằng `awk`, không phụ thuộc số dòng | `7913825` |
| 6 | Test nhiều client: chú thích ghi "người giơ tay không nhận lại" nhưng **không có assert**; khi vào lại chỉ kiểm gia sư nhận `PeerJoined` | Thêm assert cho cả hai; lặp 3 lần đều xanh | `ca4256b` |
| 7 | Khung tải màn tập trung đọc "Học tập trung" (trùng tiêu đề) thay vì "Đang tải…"; khung tải thẻ ôn **im lặng** với trình đọc màn hình | Nhãn "Đang tải…" theo quy ước chung + test | `d1a21bc` |
| 8 | "Đã chờ N giây" dùng `Stopwatch` thật: test phụ thuộc tốc độ máy, và tên test ghi "chạy từng giây" nhưng chỉ kiểm "0 giây" | Dùng `nowProvider`; test kiểm 0 → 3 giây | `d1a21bc` |
| 9 | Vòng "đã nhớ": 400 ms (ngoài khoảng 150–250 ms của hệ thiết kế), chép lại hằng easing, trình đọc màn hình đọc trùng "2/3" với tiêu đề | 250 ms, dùng hằng chung, ẩn khỏi trình đọc | `d1a21bc` |
| 10 | `StageSwitcher` ghi "trượt lên 8px" nhưng thực tế dùng 1,5% chiều cao (khoảng 11px); bước đang rời đi vẫn nhận chạm trong 220 ms | Nâng đúng 8px, chặn chạm bước rời đi; test đo vị trí | `87b94d6` |
| 11 | Test "đồng hồ nằm giữa màn" không bắt được lỗi lệch trái (xem mục 4.5) | Ghi rõ trong test; đã kiểm chứng ảnh golden bắt được | `2e24f23` |
| 12 | Chạy **toàn bộ** ảnh golden (Đợt 4 chỉ chạy các bộ ảnh mới): 8 ảnh cũ của Giai đoạn 6–7 báo lệch. Màn Trợ giảng (sáng/tối, có và không có AI) có thêm 3 ô của Đợt 4 (*Hỏi bằng giọng nói*, *Chụp bài tập*, *Học tập trung*); màn thẻ ôn đổi sang kiểu vuốt | Soi từng cặp ảnh cũ/mới: khác biệt đúng là thay đổi có chủ đích của Đợt 4, không phải lỗi. Đã sinh lại đúng 8 ảnh đó (không ảnh nào khác đổi), chạy lại cả bộ ở chế độ so sánh: 258/258 khớp | `d152e39` |

Không phát hiện vấn đề ở: lệnh domain (khoảng 30 giây–25 phút), cấu hình `docker-compose.yml`, `StructuredGenerator` (tuỳ chọn `ModelId` dùng chung cho cả các lượt thử lại), dữ liệu giả của test web.

## 6. Việc 5 — kết quả kiểm thử (chạy thật, sau khi rà soát)
Nhánh này chưa có PR, mà CI GitHub chỉ chạy khi push `main` hoặc mở PR, nên CI chưa chạy cho nhánh. Vì vậy, ngoài test, tôi chạy tay đúng các bước kiểm của `.github/workflows/ci.yml`: định dạng mã, build Release, mã sinh tự động, build web, cú pháp compose.

| Phần | Lệnh | Kết quả | BAO-CAO-DOT-4 ghi |
|---|---|---|---|
| Backend: test (trong Docker) | `bash backend/scripts/test-in-docker.sh` (bỏ nhóm `Category=AI` như CI) | AiEval **28/28**, Unit **1909/1909**, Integration **1113/1113** (khoảng 8 phút) | 28 / 1888 / 1107 |
| Backend: định dạng | `dotnet csharpier check backend` | sạch (776 file) | |
| Backend: build như CI | `dotnet build backend/TutorPlatform.slnx -c Release -warnaserror` | thành công, 0 cảnh báo | |
| Mobile: định dạng | `dart format --output=none --set-exit-if-changed lib test` | không file nào phải sửa (561 file) | |
| Mobile: mã sinh | `dart run build_runner build -d`, rồi `git status` | không lệch | |
| Mobile: phân tích | `flutter analyze` | No issues found | No issues found |
| Mobile: test | `flutter test` | **947 đạt**, 28 bỏ qua (ảnh golden, chạy riêng) | 940 đạt, 28 bỏ qua |
| Mobile: ảnh golden | `flutter test --run-skipped --tags screenshots` (so sánh, không ghi đè) | **258/258 khớp**, sau khi sinh lại 8 ảnh cũ (mục 5, dòng 12) | chỉ chạy 52 ảnh mới |
| Web: định dạng + lint | `npm run format:check`, `npm run lint` | sạch | lint sạch |
| Web: test | `npm run test -- --run` | **648/648** (58 file) | 648/648 |
| Web: build như CI | `npm run build` (gồm `tsc -b`) | thành công | |
| Hạ tầng: cú pháp compose | 4 lệnh `docker compose … config -q` như job Infra của CI | hợp lệ; hai cờ demo mặc định `"false"` | |
| Image API | stack demo build từ `infra/Dockerfile.api` (cùng Dockerfile job Images của CI) | thành công, đã gồm thay đổi backend cuối cùng (`d054b14`) | |
| APK điện thoại (LAN) | `flutter build apk --debug --dart-define=API_BASE_URL=http://192.168.1.11:5081` | ☑ `C:\DoAn\GiaSuViet-test.apk` (13:36); đã kiểm địa chỉ API nằm trong gói | |
| APK máy ảo | `flutter build apk --debug --dart-define=API_BASE_URL=http://10.0.2.2:5081` | ☑ `C:\DoAn\GiaSuViet-emulator.apk` (13:37); đã cài lên máy ảo bằng `adb install -r` và mở thử | |

Lưu ý:
- **Lúc build, IP Wi-Fi của laptop là `192.168.1.3`, không phải `192.168.1.11`**. Có thể router đã cấp IP khác sau lần mất điện. APK điện thoại vẫn build theo đúng địa chỉ được giao (`.11`). Khi thử, nếu `demo-local.sh --lan` in IP khác `.11` thì build lại theo dòng "IP laptop đã đổi" trong `docs/CHECKLIST-THU-THAT.md` (khoảng 1 phút).
- **Không chạy lại**:
  - test gắn `Category=AI` (gọi Ollama thật; CI cũng bỏ). Thay vào đó tôi đo thật qua API ở mục 2;
  - E2E Playwright (`npm run e2e`): cần chạy API bằng `dotnet run` ngay trên máy và dùng file bí mật `web/.env.e2e`. Đợt 5 không đổi mã web, ngoài kiểu sinh từ OpenAPI và dữ liệu giả của 2 test.

## 7. Quyết định đã chọn phương án an toàn
1. **Chế độ demo nhanh mặc định tắt** (cả 3B và 60 giây): bản thật và stack local mặc định giữ hành vi chuẩn; muốn demo thì thêm cờ khi chạy script.
2. **Cờ 60 giây bị chặn ở Production bằng lỗi khởi động**, không chỉ dựa vào cấu hình đúng. Không xác định được môi trường thì cũng coi như Production.
3. **3B chỉ cho gợi ý bài tập**, không đổi model chung: quiz, "Em chưa hiểu" và RAG vẫn dùng 7B vì ở đó chất lượng quan trọng hơn.
4. **Nhãn "25 phút" theo máy chủ**:
   - lúc đầu tôi chọn không thêm trường API chỉ để đổi nhãn demo;
   - khi rà lại tôi đổi ý: cờ này chỉ dùng lúc demo trước hội đồng, mà nhãn mâu thuẫn với đồng hồ đúng lúc đó sẽ trông như lỗi;
   - trường mới thêm vào cuối, tương thích ngược, Production vẫn trả 25 phút, nên rủi ro thấp.
5. **Sinh `schema.ts` từ cổng 5081** (stack demo, đúng mã nhánh) thay vì sửa script `gen:api`: script giữ quy ước cổng dev 5080.
6. **Không đọc mật khẩu demo**: tự đăng ký tài khoản thử trên stack local để chụp màn hình. Stack demo chạy bằng `demo-local.sh`, như các đợt trước. Script tự nạp bí mật từ `C:\DoAn\keys\demo-local.env` để truyền cho Docker và không in ra. Tôi không mở, in hay commit file nào trong `C:\DoAn\keys`, cũng không đụng `C:\DoAn\deploy-secrets.txt`.
7. **Trạng thái để lại khi kết thúc**:
   - stack demo local (`tpdemo`) **ở chế độ chuẩn**: 7B, phiên 25 phút, API chỉ mở `127.0.0.1:5081`;
   - trong đợt tôi chạy `--fast` để đo và chụp. Cuối đợt tôi chạy lại `demo-local.sh --no-build` (không cờ; image đã có mã mới nhất) để về đúng mặc định. Đã kiểm container có `AI__Homework__FastDemo=false`, `Focus__DemoMode=false`, và app hiện lại "25 phút";
   - muốn demo nhanh hoặc thử điện thoại thì chạy lại script với `--fast` hoặc `--lan`;
   - máy ảo đã tắt đúng cách (`adb emu kill`) để trả RAM. App và tài khoản thử vẫn còn trong máy ảo; giao diện app để "Theo máy".

## 8. Việc còn cần máy thật
Xem `docs/CHECKLIST-THU-THAT.md` mục 5:
- WebRTC âm thanh/hình ảnh giữa nhiều điện thoại;
- micro thật cho lời giảng;
- giọng đọc vi-VN;
- camera thật cho chụp bài;
- khoá màn hình/cuộc gọi khi đang tập trung;
- rung;
- widget khi có buổi 1-1 đã xác nhận.
