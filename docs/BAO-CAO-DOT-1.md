# Báo cáo Đợt 0 + Đợt 1 (+ Đợt 2) — Lớp học tương tác

Ngày 2026-11-28 · nhánh `feat/lop-hoc-tuong-tac` (đã push, **chưa** merge `main`, không chạy Deploy, không đụng Neon, không đọc/in secret).

## 1. Tóm tắt nhanh
| Việc | Trạng thái | Commit |
|---|---|---|
| Đợt 0 — phân tích phòng học + sửa lỗi 2 thiết bị giành video + hướng dẫn thử 3 thiết bị | ☑ | `71b4ee3` |
| (1) Đồng hồ giải lao đồng bộ cả lớp | ☑ | `8ffda6e` (+ sửa sau review `a9ece7e`) |
| (2) Thả cảm xúc + thanh mức hiểu bài | ☑ | `8ffda6e` (+ `a9ece7e`) |
| (3) Làm đẹp app: chuyển màn, skeleton, rung, chế độ tối, AI chạy chữ, công thức toán | ☑ | `99da2cf` (+ `a9ece7e`) |
| Review code (subagent `code-reviewer`) + sửa 6 mục "nên sửa" | ☑ | `a9ece7e` |
| APK debug | ☑ `mobile/build/app/outputs/flutter-apk/app-debug.apk` (trỏ `http://10.0.2.2:5081` = stack demo trên máy ảo) | — |
| Kế hoạch Đợt 2 | ☑ `docs/plans/dot-2-loi-giang-whisper.md` | `9e0638c` |
| **Đợt 2 (làm tiếp theo kế hoạch)** — ghi lời giảng Whisper, "Em chưa hiểu", tóm tắt tự động | ☑ code + test (T1–T6); ☐ T0 thử máy thật | `0fd91ba` `232e655` `4973564` `cdeaf03` — xem mục 8 |

(1) và (2) nằm chung một commit vì dùng chung hub, `WhiteboardStore`, `ClassroomRoomController` và `RoomView` — tách ra sẽ có commit trung gian không build được.

## 2. Đợt 0 — Phòng học video hiện tại
Chi tiết + hướng dẫn thử: **`docs/HUONG-DAN-THU-LOP-HOC.md`**.
- **Kiến trúc:** WebRTC **P2P 1-1** (không SFU/MCU), signaling qua SignalR `/hubs/classroom` theo mẫu *perfect negotiation*; STUN Google mặc định; **TURN tuỳ chọn, đang tắt** (hỗ trợ coturn REST hoặc credential tĩnh của Metered…); mất hình > 20 s ⇒ gợi ý link Jitsi dự phòng.
- **Tối đa:** mỗi buổi đúng **2 người** (booking 1 gia sư – 1 học viên); mỗi người ≤ 3 thiết bị; video chỉ 1 cặp. Người thứ 3 khác tài khoản không vào được.
- **Lỗi đã sửa:** một người mở 2 thiết bị (đúng kịch bản "2 điện thoại + laptop" khi chỉ có 2 tài khoản) ⇒ server gửi tín hiệu WebRTC tới cả hai máy, hai máy giành nhau một phiên của gia sư ⇒ video giật qua lại/đen. Nay mỗi người chỉ một "thiết bị giữ video" (vào sau cùng); thiết bị cũ chỉ còn bảng trắng; thiết bị giữ video rời thì video tự trả về thiết bị còn lại. Sửa ở backend + web (`peerEpoch`), mobile không phải đổi giao thức.

## 3. Đợt 1 — Đã làm gì
### (1) Đồng hồ giải lao
- Gia sư bấm biểu tượng đồng hồ trên thanh tiêu đề phòng học → chọn **25/5** (mặc định), **50/10** hoặc **1/1 thử nhanh**, chỉnh từng phút → *Bắt đầu*. Có *Đặt lại từ đầu* và *Dừng đồng hồ*.
- **Đồng hồ nhỏ nổi** ở góc trên phải, **kéo được**, hiện `mm:ss` + "Đang học"/"Giải lao"; chạm để xem chu kỳ.
- **Đồng bộ qua SignalR:** hub `SetBreakTimer`/`StopBreakTimer` (chỉ gia sư, 1–120 phút học, 1–60 phút nghỉ), sự kiện `BreakTimerChanged` tới mọi thiết bị; người vào sau nhận trạng thái trong `JoinSession`. Server gửi `serverNow` để bù lệch đồng hồ máy, `revision` để bỏ gói tới trễ.
- **Đến giờ:** reo (thông báo có chuông), **rung 2 nhịp**, hiện **màn giải lao** với đếm ngược và 4 bài tập mắt (nhìn xa 20 giây, chớp mắt chậm, dõi theo chấm tròn chạy hình số 8, ủ ấm mắt), tự chuyển bài mỗi 20 giây; "Quay lại lớp" để đóng sớm.
- **Chạy cả khi app ở nền:** xuống nền ⇒ hẹn **thông báo cục bộ** cho các mốc kế tiếp (tới hết cửa sổ lớp); lên lại ⇒ huỷ hẹn, app tự reo. Dùng `flutter_local_notifications` **22.0.0** (bản 23 đòi compileSdk 37, vượt mức AGP 9.1 hỗ trợ).

### (2) Thả cảm xúc nhanh
- Học viên: thanh 3 nút **Đã hiểu / Chậm lại / Giơ tay** (nút Giơ tay đổi thành *Hạ tay*), rung nhẹ khi bấm. Hub `SendReaction` (≤ 3 lần/giây).
- Gia sư: biểu tượng **bay lên** trên khung video, dải "*Tên* đang giơ tay" (chạm để hạ tay — gia sư chỉ được gửi `lower_hand`), **thanh Mức hiểu bài**: trung bình có trọng số giảm nửa sau 90 giây, cửa sổ 5 phút, làm trơn để 1 tín hiệu không đẩy thanh lên 0/100 %; màu đỏ < 40 %, vàng < 65 %, xanh còn lại.

### (3) Làm đẹp app (giữ đúng hệ thống thiết kế)
- **Chế độ tối:** Tài khoản → *Giao diện*: Theo máy / Sáng / Tối, lưu bền, đổi ngay (bảng màu tối có sẵn theo token).
- **AI chạy chữ:** câu trả lời nhả chữ đều ≥ 90 ký tự/giây, tự tăng tốc khi luồng tới dồn; lịch sử hiện ngay; tôn trọng "giảm chuyển động".
- **Công thức toán:** `$…$`, `\(…\)` trong dòng; `$$…$$`, `\[…\]` thành khối; render offline bằng `flutter_math_fork` (font KaTeX đóng gói kèm). Sai cú pháp ⇒ hiện nguyên văn; "giá $5 và $10" không bị hiểu nhầm.
- **Chuyển màn:** trang con đã có hiệu ứng mềm; thêm **mờ dần 200 ms khi đổi tab dưới**.
- **Skeleton:** đổi 2 chỗ còn dùng vòng quay cho *nội dung* (chờ câu hỏi Quiz Battle, tải thêm hỏi-đáp AI) sang khung xương đúng hình. Các vòng quay còn lại là chờ *thao tác* (thanh toán đang xử lý, nút gửi) nên giữ.
- **Rung phản hồi:** đổi tab, gửi tin nhắn, hỏi AI, thả cảm xúc, đặt đồng hồ (đặt lịch/thanh toán đã có từ trước).

Ảnh chụp sáng/tối: `docs/screenshots/lop-hoc-tuong-tac/` (12 ảnh golden 390×844). Đã tự soi theo skill `ui-design-system`: dùng token màu (cam `accent` chỉ ở điểm nhấn: giải lao, giơ tay), serif Lora cho tiêu đề, icon Phosphor, vùng chạm ≥ 48 dp, không tràn ở chữ 1.3×. Đã sửa 2 lỗi phát hiện khi soi ảnh: bong bóng cảm xúc đè nút điều khiển; đồng hồ nổi tràn chữ ở cỡ chữ lớn.

## 4. Kết quả kiểm thử (chạy thật)
| Phần | Lệnh | Kết quả |
|---|---|---|
| Backend unit | `dotnet test tests/TutorPlatform.UnitTests` (host) | **1810/1810** đạt |
| Backend toàn bộ (unit + integration, Docker vì Smart App Control chặn DLL integration trên host) | `bash backend/scripts/test-in-docker.sh` | Sau Đợt 1: **1810 unit + 1073 integration + 26 AiEval (không gọi model)** đạt, 0 lỗi. Sau Đợt 2: **1823 unit + 1077 integration + 26 AiEval** đạt, 0 lỗi (lần chạy trước đó bắt được 2 lỗi thật do Đợt 2 — thiếu đăng ký DI khi dựng riêng tầng Infrastructure, endpoint mới chưa khai vào danh sách OpenAPI đã rà soát — đã sửa ở `82983d9`) |
| Backend format | `dotnet csharpier check backend` | sạch |
| Mobile | `flutter analyze` · `flutter test` · `dart format --set-exit-if-changed` | 0 issue · sau Đợt 1 **826 đạt**, sau Đợt 2 **838 đạt** (22 test ảnh bỏ qua theo tag; 1 lần chạy có test chat chập chờn do máy tải nặng, chạy lại đạt) · sạch |
| Web (chỉ sửa lỗi phòng học) | `vitest run` · `eslint` · `tsc -b` | **636 đạt** · sạch · sạch |
| APK | `flutter build apk --debug` | build được |

Test mới: backend `ClassroomInteractiveTests` (quyền, kiểm hợp lệ, tần suất, số hiệu), `WhiteboardStoreTests` (định tuyến video, handoff nguyên tử), integration 2 thiết bị / đồng hồ / cảm xúc qua hub thật; mobile `break_timer_and_reactions_test`, `classroom_interactive_test` (widget), `theme_mode_test`, `typewriter_and_math_test`, `markdown_lite_test`; web `usePeerConnection` epoch.
**Test cũ đã sửa theo đặc tả mới** (không phải để né lỗi): `SendSignal_RecipientsAreOnlyCounterpartConnections` và `MultipleConnections_…` trước đây khẳng định tín hiệu tới *mọi* thiết bị của đối phương — chính là hành vi gây lỗi; nay khẳng định chỉ tới thiết bị giữ video.

## 5. Cách thử
1. **Máy ảo (nhanh nhất):** `bash infra/scripts/demo-local.sh --reset` (tạo buổi Toán bắt đầu sau ~60 phút giữa `minhanh.nguyen@demo…` và `huy.bui@demo…`; phòng mở trước 15 phút) → `adb install -r mobile/build/app/outputs/flutter-apk/app-debug.apk`. Một máy ảo đăng nhập gia sư, web `http://localhost:5174` đăng nhập học viên (hoặc 2 máy ảo).
2. **Điện thoại thật / 3 thiết bị:** build lại APK với IP LAN, làm theo `docs/HUONG-DAN-THU-LOP-HOC.md` mục 3 (có kết quả mong đợi từng bước).
3. Thử đồng hồ nhanh: gia sư chọn **1 / 1 · thử nhanh** → sau 1 phút cả hai máy reo + rung + màn giải lao; bấm Home trên máy học viên trước mốc để thấy thông báo nền.
4. Thử công thức: hỏi trợ giảng "Giải phương trình bậc hai, viết công thức bằng LaTeX".

## 6. Việc cần anh/chị quyết
1. **Merge vào `main`?** Nhánh đã push, chưa mở PR (theo yêu cầu không merge). CI chỉ chạy khi mở PR/merge.
2. **System prompt AI có nên yêu cầu viết công thức bằng LaTeX (`$…$`)?** Tôi **chưa sửa** `ai/prompts/system-tutor.md` vì sẽ làm bộ eval RAG (đã đạt ngưỡng) phải chạy lại 18 phút trên 7B. Hiện app chỉ render khi model tự dùng LaTeX (Qwen thường dùng với Toán). Đề xuất: đổi 1 dòng prompt rồi chạy `backend/scripts/eval-in-docker.sh`.
3. **Web có cần đồng hồ giải lao + cảm xúc không?** Đợt 1 chỉ làm trên app (theo định hướng "web cơ bản"). Nếu gia sư dạy bằng laptop sẽ không đặt được đồng hồ / không thấy cảm xúc. Đề xuất: thêm bản tối giản trên web (~nửa ngày) hoặc khuyến nghị gia sư dùng app.
4. **Báo thức chính xác (Android 12+):** app chỉ khai báo `SCHEDULE_EXACT_ALARM` và dùng nếu người dùng cho phép; nếu không, hẹn "không chính xác" (Android có thể trễ vài phút khi máy ngủ sâu). Chưa thêm màn hướng dẫn bật quyền — cần không?
5. **TURN cho demo thật** (2 mạng khác nhau / 4G): chưa bật. Metered.ca có gói miễn phí; cần anh/chị tạo tài khoản và đặt biến môi trường `Classroom__Turn__*` (tôi không đụng secret).
6. **Thiết bị bị thay video** (máy cũ khi mở thêm máy mới) hiện chỉ thấy "Đang kết nối video…" — có cần dòng giải thích "Video đang mở ở thiết bị khác" không (review mục 14, chưa làm)?

## 7. Còn lại / giới hạn trung thực
- **Chưa thử trên emulator/điện thoại thật** (máy ảo Pixel 8 không lên được trong phiên này vì RAM, như ghi chú cũ). Mọi kiểm tra UI là widget test + ảnh golden; video WebRTC thật, chuông/rung, thông báo nền cần anh/chị thử theo mục 5.
- Review còn các mục "nhỏ" chưa làm: cache `Math.tex` khi chạy chữ (tốn CPU nếu câu trả lời có rất nhiều công thức), giao diện chớp sáng→tối ở khung đầu khi mở app nếu đã chọn Tối mà máy đang Sáng, đồng bộ trạng thái giơ tay giữa 2 thiết bị của cùng học viên, regex nhận nhầm hiếm gặp kiểu "Mua $5 rồi bán $6$".
- Đồng hồ giải lao và cảm xúc chỉ lưu trong bộ nhớ phòng (không đổi schema): khởi động lại API thì mất trạng thái đồng hồ (gia sư đặt lại).
- Đợt 2: đã lập kế hoạch; phần đo thật Whisper (T0) cần anh/chị — lệnh tạo mẫu âm thanh bằng PowerShell trong phiên này bị chặn quyền nên tôi không tự đo.

## 8. Đợt 2 — đã làm tiếp theo kế hoạch (`docs/plans/dot-2-loi-giang-whisper.md`, ADR 0022)
| Việc | Kết quả |
|---|---|
| T1 | Bảng `lecture_segments` + migration `AddLectureSegments` (chỉ thêm bảng/index). **Chưa áp dụng lên CSDL nào; không chạy lên Neon.** Sinh migration trong container SDK vì máy chặn DLL của `dotnet ef`. |
| T2 | Hub `SetLectureRecording` (chỉ gia sư) + `LectureRecordingChanged`; REST tải khúc WAV (≤ 30 s, ≤ 1 khúc/3 s) và đọc lời giảng; hàng đợi trong bộ nhớ + worker chép bằng Whisper, phát `LectureSegmentAdded`. Âm thanh không lưu. |
| T3 | App gia sư: nút micro trên thanh tiêu đề phòng học; ghi PCM 16 kHz, cắt khúc 15 s, tải tuần tự, thử lại khi mạng chập chờn; dải "Đang ghi lời giảng" cho cả hai bên. |
| T4 | Học viên: nút **"Em chưa hiểu — nhờ trợ giảng giảng lại"** ⇒ gia sư thấy "Chậm lại" (không thấy nội dung), ngăn trợ giảng mở và tự hỏi ở chế độ Giải thích; server thêm 3 phút lời giảng gần nhất (thẻ `<loi_giang>` đã escape, prompt `ai/prompts/lecture-explain.md`). |
| T5 | Tóm tắt tự động khi phòng đóng (`endsAt + 30 phút`): lời giảng (lấy mẫu đều ≤ 3 000 ký tự) + tài liệu + bảng trắng ⇒ thẻ ôn tập "Tóm tắt", thông báo "Đã có tóm tắt buổi học". |
| T6 | Lời giảng tự xoá sau 30 ngày; ADR 0022; hợp đồng realtime/AI cập nhật. |

**Chênh lệch so với kế hoạch** (ghi trong ADR 0022): hàng đợi khúc nằm trong bộ nhớ thay vì bảng (không lưu âm thanh xuống CSDL; mất ≤ ~5 phút lời giảng chưa chép nếu API khởi động lại); tóm tắt dùng lấy mẫu đều thay vì map-reduce (tiết kiệm 6–8 phút GPU mỗi buổi); phụ đề trực tiếp mới có sự kiện server, chưa có giao diện.

**Đợt 2 cần anh/chị:**
1. **T0 trên 2 điện thoại thật** (quan trọng nhất): gia sư bấm micro trong lúc đang gọi video ⇒ xem `GET /api/classroom/sessions/{id}/lecture` (hoặc bấm "Em chưa hiểu" ở máy học viên) có chữ không. Nếu máy báo "không mở được micro" hoặc chữ rỗng, Android trên máy đó không cho thu song song ⇒ cần chuyển phương án B (ADR 0022). Model Whisper: `C:\DoAn\TutorPlatform\ai\models\ggml-base.bin` đã có trên máy; chạy API local với `AI__Speech__ModelPath` trỏ tới tệp đó.
2. Đo độ trễ thật (Whisper base cho khúc 15 s; "Em chưa hiểu" với 3B và 7B) để thay số ước tính trong kế hoạch mục 6 — tôi không tự đo được vì lệnh tạo mẫu âm thanh bị chặn quyền.
3. Quyết định chính sách: ghi lời giảng có cần học viên đồng ý trước không (hiện: gia sư bật, học viên thấy dải thông báo); thời hạn giữ 30 ngày có phù hợp không.
4. Thêm bộ eval cho prompt `lecture-explain` (10 đoạn lời giảng mẫu + câu chèn lệnh) rồi chạy `backend/scripts/eval-in-docker.sh` với 7B và 3B trước khi dùng thật.
5. Thanh tiêu đề phòng học của gia sư giờ có 3 nút (micro, đồng hồ, trợ giảng) nên tên môn/học viên bị rút gọn nhiều; nếu thấy chật, đề xuất gom micro + đồng hồ vào một menu "Công cụ lớp".
