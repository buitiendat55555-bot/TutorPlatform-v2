# Báo cáo Đợt 10 — Sửa 5 lỗi demo, rà mã cũ, ổn định và đánh bóng trước bảo vệ

Nhánh `feat/lop-hoc-tuong-tac` (2026-12-11 → 2026-12-12). Không merge/push `main`, không deploy, không đụng
Neon/Render/Cloudflare, không đọc `C:\DoAn\keys` và deploy-secrets. Mỗi lần thử model Ollama chỉ chạy một model.

## 1. Tóm tắt
- **5 lỗi người dùng tìm ra khi tự test tối 11/12 đều đã sửa**, mỗi lỗi có test tự động (mục 2). Lỗi chụp bài chậm đã đo lại
  bằng bộ eval 15 bài.
- Tự rà thêm các lỗi cùng kiểu và sửa 3 lỗi:
  - Hai model chat 7B/3B nằm cùng lúc trong VRAM.
  - Bài ôn chế độ nhanh báo sai thời gian chờ.
  - Phiên tập trung rung yếu khi máy để im lặng.
- **Rà từng dòng phần mã chỉ có trên `main`**: không có lỗi nghiêm trọng. Sửa 1 lỗi trung bình (chat gửi lại tạo tin trùng,
  **cần migration mới**) và 1 lỗi nhỏ (mã giảm giá chặn nhầm). Ghi lại 2 lỗi nhỏ (`docs/KIEM-TRA-TOAN-BO.md` mục 3.6).
- 7 lỗi nhỏ còn lại từ Đợt 9: sửa #16, giảm tác động #17, kiểm chứng #13 không phải lỗi. #12, #14, #15, #18 ghi lý do
  không sửa.
- **Ổn định khi demo**: app tự nối lại và báo rõ khi rớt mạng (SignalR và WebRTC); trợ giảng chậm thì báo, không để màn
  hình im lặng.
- **Đánh bóng các màn đầu tiên**: màn khởi động, trang chủ học viên, trang chủ gia sư. Có ảnh trước/sau.
- Nâng 2 gói NuGet có lỗ hổng, dựng lại image demo, sinh lại `schema.ts`, build 2 APK theo IP LAN mới.

## 2. Trạng thái 5 lỗi người dùng test ra tối 11/12

| # | Lỗi | Trạng thái | Commit | Nguyên nhân |
|---|---|---|---|---|
| 1 | Màn đỏ khi bấm thông báo | **Đã sửa** | `58d9418` | Mở ví, tin nhắn, tài khoản hoặc lịch học từ thông báo/push nền bằng `push()` lên route của khung tab, trong khi khung đã có trong ngăn xếp ⇒ hai trang khung trùng `navigatorKey` ⇒ assert `keyReservation` |
| 2 | Ghi lời giảng / "Em chưa hiểu" | **Đã sửa** | `46498c9` | Micro máy ảo gửi âm thanh im lặng ⇒ Whisper bịa câu ("subscribe cho kênh…") ⇒ trợ giảng giải thích câu rác; chưa có lời giảng mà vẫn gọi model; dừng ghi làm mất khúc cuối |
| 3 | Rung/chuông giải lao | **Đã sửa** | `bcb1a97` (và `91e39f7` cho phiên tập trung, cùng nguyên nhân) | Thông báo dùng kênh mặc định nên máy để im lặng thì không kêu, không rung |
| 4 | Công thức LaTeX hiện thô | **Đã sửa** | `2c4b2ea` | Bộ tách chỉ nhận `$$…$$` đứng riêng dòng; nhiều màn (quiz, thẻ ôn, bài ôn, bước gợi ý, Quiz Battle) in chữ thô không qua bộ vẽ công thức |
| 5 | Chụp bài tập chậm (~108 s) | **Đã sửa** | `ccc1140` (và `ebea752`) | Model thị giác `qwen2.5vl:3b` vẫn nằm trong VRAM 4 GB sau khi đọc ảnh (`keep_alive` 30 phút) ⇒ model 3B soạn gợi ý chỉ còn 6 tok/s (một mình 50–65 tok/s) |

### Cách đã sửa
1. **Màn đỏ**:
   - Thêm `openLocation`: đích là tab thì dùng `go`; trùng màn đang mở thì bỏ qua; còn lại mới dùng `push`.
   - Áp cho danh sách thông báo, push nền và nút "Xem" trên snackbar.
   - Bản release, nếu vẫn gặp lỗi dựng widget, hiện lời nhắn tiếng Việt thay vì ô xám.
2. **Lời giảng / "Em chưa hiểu"**:
   - Máy chủ bỏ khúc gần im lặng (RMS < −50 dBFS) trước khi chạy Whisper, và bỏ các câu ảo đã biết của Whisper
     (`SpeechGuards`, dùng chung cho mọi chỗ gọi Whisper).
   - "Em chưa hiểu" khi 3 phút gần nhất chưa có lời giảng ⇒ 409 `classroom.lecture_empty`, không gọi model. App nói rõ lý do
     và vẫn có nút tự hỏi.
   - App gia sư không gửi khúc im lặng. Sau 5 giây không có tiếng, app hướng dẫn bật micro máy ảo.
   - Dừng ghi thì chờ khúc cuối tải xong rồi mới tắt.
3. **Giải lao**:
   - Kênh thông báo mức báo thức (toàn màn hình, lặp tới khi chạm).
   - MethodChannel Kotlin rung và reo theo luồng ALARM, nên vẫn kêu khi máy để im lặng.
   - Thiếu quyền (thông báo Android 13+, báo thức chính xác, toàn màn hình) thì hiện thẻ "Cho phép".
   - Nháy màn hình khi đổi pha.
4. **LaTeX**:
   - Viết lại bộ tách: nhận `$…$`, `$$…$$` (kể cả giữa câu), `\(…\)` và `\[…\]`; `\$` là dấu đô la; dấu chưa đóng khi đang
     stream giữ nguyên là chữ; "giá $5 và $10" không bị hiểu nhầm.
   - Widget `MathText` dùng chung cho mọi nơi hiện nội dung AI.
5. **Chụp bài chậm**:
   - Dỡ model thị giác ngay sau khi đọc ảnh (`AI:Vision:KeepAlive = "0"`).
   - Chỉ giữ một model chat trong Ollama: đổi 7B ↔ 3B thì dỡ model cũ trước.
   - API trả tiến trình thật (`GET /api/ai/homework/hints/progress/{id}`). App hiện từng bước: chờ lượt → lập phương trình →
     đối chiếu đề → viết gợi ý. Thời gian ước lượng theo chế độ (3B 10–30 s, 7B 60–120 s); quá lâu thì báo máy đang bận.

### Cách tôi test lại các lỗi 1–5

| # | Test tự động (chạy lại sau sửa, đều xanh) | Đo / kiểm tra thêm | Chưa kiểm được |
|---|---|---|---|
| 1 | `mobile/test/app/navigation_duplicate_key_repro_test.dart` tái hiện đúng assert `keyReservation` ở mã cũ, mã mới thì qua. `navigation_test.dart`: mở tab từ màn thông báo không crash, mở trùng màn không chồng bản sao, `isShellLocation`. `release_error_widget_test.dart` | — | Chưa bấm thử trên máy ảo/điện thoại sau khi sửa |
| 2 | Backend: `SpeechGuardsTests` (im lặng tuyệt đối của micro máy ảo, tiếng xì phòng, giọng nói thật; lọc câu ảo đã biết, giữ lời giảng thật). `ClassroomLectureTests.EmChuaHieu_WithoutLecture_Returns409WithReason_AndDoesNotCallModel`. Mobile: `lecture_recorder_test.dart` (không gửi khúc im lặng, dừng ghi chờ khúc cuối), `lecture_widgets_test.dart` (đang ghi chưa có đoạn, 5 giây im lặng ⇒ hướng dẫn bật micro, nút "Dùng lời giảng mẫu") | — | **Chưa chạy đầu-cuối với giọng thật.** Máy ảo cần bật micro: `adb emu avd hostmicon` hoặc Extended controls › Microphone › "Virtual microphone uses host audio input". Nút "Dùng lời giảng mẫu" chỉ hiện khi bản build có `mobile/assets/demo/loi-giang-mau.wav`. File này **bạn cần tự thu** (giọng thật, 30–60 s); tôi không tạo giọng tổng hợp |
| 3 | `native_alarm_test.dart` (gọi đúng kênh `classroom_break_alarm`, đúng mẫu rung; lỗi kênh thì dùng rung dự phòng). `break_timer_and_reactions_test.dart`, `classroom_interactive_test.dart` (thẻ thiếu quyền, nháy màn hình khi đổi pha). `test/features/focus/focus_haptic_test.dart` cho phiên tập trung | — | Rung/chuông thật theo luồng ALARM chỉ kiểm được trên **điện thoại thật** để chế độ im lặng; chưa làm |
| 4 | `markdown_lite_test.dart` nhóm "công thức giữa dòng" (`$…$`, `$$…$$` giữa câu, `\(…\)`, `\[…\]`, `\$`, dấu chưa đóng, "giá $5 và $10"). `typewriter_and_math_test.dart` nhóm `MathText`. `homework_test.dart` với đề có `$$x_1 + x_2$$` | Golden `docs/screenshots/dot-10/cong-thuc-giua-dong-{sang,toi}.png`; cập nhật golden `dot-4-chup-bai-tap` | Chưa xem trên máy ảo với câu trả lời thật của model |
| 5 | Unit: `HomeworkProgressStoreTests`, các bước của `HomeworkHintsGenerator`, `OllamaDefaultsChatClientTests` (giữ `keep_alive` người gọi đặt; dỡ model cũ khi đổi 7B ↔ 3B; không rõ model nào đang nạp thì hỏi `api/ps`). Tích hợp: `Hints_WithProgressId_ReportsDone_OnlyToOwner` (người khác đọc tiến trình ⇒ 404). Mobile: controller hỏi tiến trình mỗi 1,5 s, dừng khi xong/lỗi/rời màn; widget các bước | **Eval 15 bài lời văn, chế độ nhanh 3B, chỉ một model trong VRAM**: mỗi bài 5–18,5 s, trung vị ~13,7 s (trước sửa ~108 s); đúng 9/15; 6 bài gắn nhãn "đã kiểm" đều đúng. Kết quả: `ai/eval/results/2026-12-11-qwen2.5-3b-instruct-nomic-embed-text-dot10-homework-3b.json`. Ảnh `chup-bai-tien-trinh-{truoc,sau}-*` | Thời gian trên chỉ tính lượt soạn gợi ý từ đề chữ. Lượt đọc ảnh bằng model thị giác cộng thêm, chưa đo lại trọn vòng chụp → gợi ý trên máy ảo. Theo yêu cầu "không chạy 2 model cùng lúc", không đo kịch bản hai model cùng nằm trong VRAM |

## 3. Việc khác trong Đợt 10

| Commit | Nội dung |
|---|---|
| `1cd3f17` | Nâng gói Microsoft 10.0.14 → 10.0.16, ghim `Microsoft.Bcl.Cryptography` 10.0.16 (2 cảnh báo NuGet audit làm build image demo fail). Không tắt audit |
| `ebea752` | Ollama chỉ giữ một model chat (`AI:SingleChatModel`, mặc định bật) |
| `569ae49` | Bài ôn chế độ nhanh báo "10–40 giây" (trước báo "1–3 phút"); API trả `fastMode` |
| `91e39f7` | Phiên tập trung: hết phiên và cây héo rung theo luồng báo thức |
| `8d7a143` | `docs/TONG-KET-DO-AN.md` |
| `98f33d4` | Lỗi nhỏ Đợt 9: #17 app gặp 404 `ai.review_job_not_found` thì báo "máy chủ vừa khởi động lại", không thử lại vô ích; #16 `demo-local.sh --lan` in cảnh báo; #13 không phải lỗi |
| `0256ace` | Ổn định khi demo:<br>• WebRTC ở `disconnected` quá 4 s thì khởi động lại ICE (Android cần ~30 s mới báo `failed`).<br>• Phòng học có biểu ngữ "Mạng chập chờn — đang tự kết nối lại" và "Mất kết nối… Thử lại".<br>• "Hình và tiếng đang gián đoạn" trước khi thành "mất hình".<br>• "Đã kết nối lại lớp học." khi vào lại được.<br>• Trợ giảng 15 s chưa có chữ nào thì báo chậm, gợi ý bấm Dừng |
| `fa75e07` | Rà mã chỉ có trên `main`:<br>• M1 chat gửi lại không tạo tin trùng: **migration `20261211165026_AddMessageClientId`**, server trả đúng tin cũ khi trùng mã, app bỏ bong bóng lỗi của tin đã tới.<br>• M2 mã giảm giá không tính lịch đã quá hạn giữ chỗ |
| `78e4b0d` | Đánh bóng màn đầu:<br>• Màn khởi động có tên app, lời giới thiệu, thanh tiến trình.<br>• Trang chủ học viên "Hôm nay học gì?" vừa một dòng.<br>• Thẻ lịch "Học viên …", bỏ "0 buổi".<br>Ảnh `docs/screenshots/dot-10/mobile-{khoi-dong,dang-nhap,kham-pha,gia-su-cua-toi,phong-hoc}-{sang,toi}-{truoc,sau}.png`. Màn đăng nhập và phòng học: ảnh trước/sau giống nhau vì không đổi giao diện tĩnh; biểu ngữ nối lại của phòng học có widget test |
| `3a3c2a3` | `web/src/api/generated/schema.ts` sinh lại từ OpenAPI (chỉ thêm mới) |
| `30fc162`, `bc28f1a` | Sửa CI backend: định dạng migration mới theo CSharpier; test "Whisper model hỏng" gửi âm thanh có tiếng (bộ lọc im lặng của `46498c9` trả rỗng trước khi chạm model, CI báo `NullReferenceException`) |

**Migration mới cần áp khi gộp `main`**: `20261211165026_AddMessageClientId` (cột nullable + unique một phần, không ảnh hưởng tin
cũ). Đã ghi vào `docs/KE-HOACH-GOP-MAIN.md`. **Chưa áp lên Neon.**

## 4. Kiểm thử sau Đợt 10

| Phần | Kết quả |
|---|---|
| Backend Unit | 2080/2080 (Đợt 9: 2050) |
| Backend Integration (Testcontainers, Docker) | 1135/1135 (Đợt 9: 1130); AiEvalTests không gọi model 37/37 |
| Mobile (`scripts/test.sh`) | 1021 qua, 31 bỏ qua (là các test ảnh golden, chạy riêng) (Đợt 9: 975) |
| Mobile golden (`--tags screenshots`) | 274/274 ảnh (Đợt 9: 268) |
| Web (`npm run lint`, `tsc -b`, `npm run test`) | lint sạch, tsc sạch, 648/648 |
| CI PR #43 (nháp, không merge) | **Xanh cả 6 job** trên `bc28f1a` (Backend, Web, Mobile, E2E Playwright, Docker images, Infra). Ba lượt trước hỏng ở backend: định dạng migration, rồi test Whisper (đã sửa, mục 3) |

## 5. Bản build để demo
- Image `tpdemo-api` và `tpdemo-web` dựng lại ngày 12/12 (`docker compose -p tpdemo … build --pull api web`). Stack demo
  khởi động lại sẽ áp migration `AddMessageClientId` vào CSDL demo **local**.
- APK debug (đã kiểm chuỗi địa chỉ trong gói):
  - `C:\DoAn\GiaSuViet-test.apk` → `http://10.12.95.67:5081`. Đây là IP Wi-Fi hiện tại; **khác `192.168.1.5` của các đợt
    trước**. Đổi mạng thì build lại.
  - `C:\DoAn\GiaSuViet-emulator.apk` → `http://10.0.2.2:5081`.
- Đã chạy `infra/scripts/demo-local.sh --down` cuối đợt: gỡ container app, giữ dữ liệu.

## 6. Chưa làm / cần người dùng
- Thử lại 5 lỗi trên **máy ảo và điện thoại thật** theo cột "Chưa kiểm được" ở mục 2. Riêng rung/chuông giải lao phải thử
  trên điện thoại thật để chế độ im lặng.
- Thu file `mobile/assets/demo/loi-giang-mau.wav` (giọng thật) nếu muốn có nút "Dùng lời giảng mẫu" khi demo không có micro.
- Áp migration `AddMessageClientId` (cùng 3 migration trước của nhánh) khi gộp `main`: làm theo `docs/KE-HOACH-GOP-MAIN.md`.
- Ghi lại, chưa sửa:
  - M3: quên mật khẩu lộ email qua thời gian phản hồi; cần hàng đợi gửi mail nền.
  - M4: "đã đọc" thông báo lúc mất mạng.
  - Nghi vấn WebView VNPay chặn trang OTP ngân hàng khác miền.
- Còn từ trước: `--lan` chỉ dùng ở mạng tin cậy; hàng đợi bài ôn vẫn nằm trong bộ nhớ (API khởi động lại thì mất việc đang
  soạn, app đã báo rõ); TTFT < 3 s chưa đạt với 7B trên GPU 4 GB.
