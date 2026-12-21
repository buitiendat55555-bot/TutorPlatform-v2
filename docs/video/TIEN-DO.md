# Đợt 21 — Sửa video giới thiệu (XONG, 2026-12-20)

| Việc | Trạng thái |
|---|---|
| Phụ đề một lớp (đốt vào hình, ≤ 2 dòng, nền mờ, nằm ngoài khung điện thoại; `.srt` đổi tên sang `phu-de-rieng/`) | Xong trong `edit.mjs` |
| Giọng thử `C:\DoAn\video-gioi-thieu\giong-thu\` (edge-tts ×5, Piper ×3, viXTTS ×2, `DOC-TRUOC.md`) | Xong, chờ người dùng chọn |
| Bỏ tô vàng → chấm chạm + gợn sóng, viền mảnh; phóng 115% **đã bỏ** theo góp ý (`VIDEO_ZOOM` mặc định 1) | Xong, dựng lại cả bộ 21/12 (giọng cũ, không quay lại) |
| Đối chiếu tính năng `docs/video/DOI-CHIEU.md` | Xong bảng; cập nhật kết quả cuối |
| Cảnh mới 03b (Chậm lại/Giơ tay, ký hiệu toán) | Đã quay 6/6 |
| Cảnh mới 09b (quản trị web) | Đã quay 3/3 |
| Cảnh 04 quay lại (quiz 7B, không câu cụt) | Đã quay 12/12, câu "…có nghiệm khi nào?" đủ ý; bản 3B cất ở `out/bak-04-3b/` |
| Cảnh 08 quay lại (chụp bài hình chữ nhật) | **Đã quay 11/11** (23:38): lần 1 dở vì máy tắt, máy không nhận SSD D: một lần khởi động; tắt/bật lại thì nhận. Bài hình chữ nhật, 3B 26 s, nhãn "Máy đã giải lại", đáp án 54 cm² |
| Test backend (Docker) | Xanh: Unit 2247, Integration 1151, AiEval 49; commit `2644561` |
| Bộ lọc khung hỏng | Sửa `clean-rec.mjs`: biểu thức select quá dài (04-B bỏ 623 khung) → chia nhiều select nối nhau |
| Dựng lại + soát 5 giây + `BAO-CAO-DOT-21.md` | Xong: 10,84 phút (sau khi thay cảnh 08); soát 131 khung; sửa phóng (chỉ trong màn máy), chấm chạm nửa trong suốt, ngưỡng khung hỏng 12/8, `review.mjs` trích từng khung |

**Còn lại:** chọn giọng xong thì sửa `tts.mjs` và đọc lại cả bộ. Nếu máy không nhận ổ D: (SSD thứ hai): tắt hẳn rồi bật lại, không chuyển dữ liệu sang C: (`docs/BAO-CAO-DOT-21.md` mục 4.3).

---

# Đợt 19 — Tiến độ quay video giới thiệu

## XONG (2026-12-20)
- Dựng xong: `C:\DoAn\video-gioi-thieu\GiaSuViet-gioi-thieu.mp4` (10,01 phút, 22,8 MB), `GiaSuViet-khong-tieng.mp4` (13,7 MB), `.srt`.
- Cảnh 09 quay lại có widget; bộ lọc khung hỏng 6 cột + luật khung gần đen, chỉ áp cho máy gia sư.
- Soát ảnh mỗi 5 giây toàn video + quét khung hỏng: sạch. Báo cáo: `docs/BAO-CAO-DOT-19.md`.
- Dựng lại: `node tools/video/edit.mjs` (cả video) hoặc `node tools/video/edit.mjs <id-cảnh>` (một cảnh rồi ghép).

---
(Ghi chép cũ khi tạm dừng bên dưới.)


Tạm dừng theo yêu cầu (tắt máy). Video, ảnh, tệp tạm nằm trong `tools/video/out/` (gitignore, không commit).

## 0. Tóm tắt lượt ba (20/12, sau khi đóng Android Studio)

- **Đã quay đủ 12 cảnh.** Cảnh 02 quay lại thành công (16/16 nhịp, stack **không** `--lan`).
- **Đã có một bản thành phẩm** ở `C:\DoAn\video-gioi-thieu\`: `GiaSuViet-gioi-thieu.mp4` 23,3 MB, `GiaSuViet-khong-tieng.mp4` 14,1 MB, `.srt`; dài **10,01 phút**.
  Bản này **chưa phải bản cuối**: soát từng 5 giây thấy 2 lỗi (mục dưới). Không giao bản này.
- **Rút độ dài 11,9 → 10,0 phút**: lời đọc TTS `+6%` (`NARRATOR.rate`, đọc lại toàn bộ, ~8:26) + khi dựng phát nhanh thêm `VIDEO_TEMPO=1.07` (atempo, giữ cao độ); khoảng lặng > 1,2 s chỉ giữ 0,25 s hai đầu + 0,3/0,7 s quanh lúc bấm; chờ AI dài > 8 s hiện chữ "AI đang xử lý… · thời gian thật N giây". Đồng thời sửa phụ đề: trước đây lấy độ dài lời đọc lúc quay (dài hơn), nay theo tệp mp3 hiện tại.
- **Lỗi bộ quay đã sửa**: `webTap` (cổng thanh toán) gọi adb đồng bộ làm vòng ghi khung bị chặn, dồn hàng trăm khung vào ffmpeg → vỡ ống ghi, đạo diễn sập ở nhịp 13 cảnh 02. Nay adb bất đồng bộ, ống ghi giới hạn 64 MB.

### Lỗi còn lại trong bản 10,01 phút → đang sửa khi tạm dừng

1. **Khung hỏng (sọc chéo) còn lọt** ở máy gia sư (vd. 3:45). Bộ lọc mới (`clean-rec.mjs`: chia 3 cột, ảnh xám 90×400, ≥ 24 lần chuyển đen/không đen) bắt đủ 8/8 khung mẫu, 0 khung nhầm trên mọi bản quay máy học viên (gồm giao diện tối). Đang dựng lại cả bộ bằng bộ lọc mới thì tạm dừng: **đã xong 00–07**, còn 08–11 và ghép. Bản sạch lưu cạnh bản quay (`*.clean.mp4`, tự dùng lại).
2. **Cảnh 09, câu widget** không có widget trên hình (ghi đè lên màn Thành tích). Đã ghim widget của app học viên lên màn hình chính (kiểm bằng `dumpsys appwidget`: provider `vn.edu.tutorplatform.va/...NextSessionWidgetProvider`), `showWidget` đổi sang adb bất đồng bộ. **Chưa quay lại 09.**

### Làm tiếp (theo thứ tự)

1. Bật máy ảo (lệnh mục 2), `demo-local.sh --reset --fast-review --fast-quiz --short-focus --whisper-volume --no-build` (không `--lan`), `emulator-up.sh --no-boot`, đạo diễn, đăng nhập A = Minh Anh (`minhanh.nguyen@…`), B = cô Lan.
2. **Ghim lại widget bằng tay** (máy ảo chạy `-read-only` nên mỗi lần bật lại là mất): trên màn 0 giữ nền màn hình chính → *Widgets* → *Browse* → cuộn tới các mục "Gia Sư Việt" (có 3: app chính, va, vb) → chạm mục đầu để mở → kéo hình xem trước lên màn hình chính (`adb shell input draganddrop 540 1000 540 650 3000`). Kiểm tra bằng `adb shell dumpsys appwidget | grep provider=` phải thấy `vn.edu.tutorplatform.va`; nếu là gói khác thì gỡ, thử mục kế.
3. `node tools/video/ctl.mjs scene 09-tap-trung-the-on`.
4. `node tools/video/edit.mjs` (cả bộ, ~20 phút; 00–07 đã có bản sạch nên nhanh hơn) → `node tools/video/review.mjs` → soát 8 tờ ảnh: không sọc, không lộ khoá trình chiếu (cảnh 07 đã kiểm từng 0,5 s), phụ đề khớp, câu widget có widget.
5. Viết `docs/BAO-CAO-DOT-19.md`, ghi chú ROADMAP. Sau đó làm **Đợt 20** (5 việc người dùng giao ngày 20/12: kiểm câu quiz 3B, chọn bài chụp "đã kiểm" nhanh nhất, 12 ảnh cho slide, cập nhật báo cáo v2, chạy lại test + diễn tập 2 lần, `BAO-CAO-DOT-20.md`).

## 1. Cảnh đã có gì

| Cảnh | Trạng thái | Tệp |
|---|---|---|
| 00 Mở đầu | Đã dựng (ảnh + lời) | `out/edit/00-mo-dau.mp4` |
| 01 Giao diện | **Đã quay** (7/7, 09:0x, sau reset) | `out/rec/01-giao-dien/` |
| 02 Tìm → đặt → thanh toán | **Chưa xong**: lần 1 hỏng vì API ở chế độ `--lan` trả URL cổng giả lập theo IP LAN, app chặn ("Đường dẫn thanh toán không an toàn"); lần 2 "quá nhiều lịch chờ"; lần 3 máy ảo bị Studio khởi động lại giữa cảnh | quay lại: `demo-local.sh --reset` **không** `--lan` |
| 03 Phòng học 1-1 | Đã quay (12/12) | `out/rec/03-phong-hoc-1-1/` |
| 04 Lời giảng, "Em chưa hiểu", kiểm tra nhanh | **Đã quay** (12/12). Kiểm tra nhanh bằng 3B (`--fast-quiz`): đổi model 12,8 s + soạn 20 s, lần đầu đạt | `out/rec/04-loi-giang-whisper/` |
| 05 Bài ôn | **Đã quay** (7/7) | `out/rec/05-bai-on/` |
| 06 Lớp nhóm | **Đã quay** (6/6, cô Lan + Gia Bảo) | `out/rec/06-lop-nhom/` |
| 07 Khách QR | **Đã quay** (15/15) — khi dựng phải che khoá trình chiếu | `out/rec/07-khach-qr/` |
| 08 Trợ giảng AI | **Đã quay** (11/11); chụp bài 7B mất 135 s (tua nhanh khi dựng), đáp án "chưa chắc" | `out/rec/08-tro-giang-ai/` |
| 09 Tập trung, thẻ ôn | Bản gRPC (54 s), đã dựng lại theo bố cục mới; chưa có widget | `out/edit/09-…` |
| 10 Kiểm thử, 11 Kết | Đã dựng; số test: Unit 2190, Integration 1151, AiEval 49, mobile 1235 (đủ bộ 20/12, `flutter analyze` sạch), web 694 | `out/edit/10-…`, `11-…` |

**Đã dựng mọi cảnh trừ 02** (`out/edit/*.mp4`, tự soát bằng `review.mjs`: khoá trình chiếu được che suốt lúc hộp thoại mở, khung hỏng đã bỏ). `edit.mjs` chỉ ghép thành phẩm khi đủ cảnh → còn thiếu 02. Độ dài hiện có ≈ 12,3 phút (chưa có 02), dài hơn mục tiêu 8 phút vì các đoạn chờ AI chỉ tua nhanh chứ không cắt hẳn.

Lời thoại: `docs/video/loi-thoai.md` (~9:19), mp3 trong `out/tts/` (băm theo câu, sửa câu nào đọc lại câu đó).

## 2. Đổi cách quay (quan trọng khi làm tiếp)

- `screenrecord` trong máy ảo **không quay được màn ảo của gia sư** ("Invalid physical display ID"), còn màn 0 ngừng nhận khung từ lúc hiện màn giải lao và hỏng luôn tới khi khởi động lại (máy ảo thiếu RAM, swap ~1 GB).
- Bộ quay console của máy ảo (`adb emu screenrecord`) chạy được nhưng **chỉ một màn mỗi lúc**; ở 1080×2400 làm cả hệ thống chậm (gõ 12 ký tự mất 300 s).
- Đang dùng: **gRPC của máy ảo** (`tools/video/emu-grpc.mjs`, `streamScreenshot` 720×1600) → ffmpeg x264 30 fps trên máy tính, cả hai màn cùng lúc, không giới hạn 3 phút. Máy ảo phải chạy với `-grpc 8554`:

```bash
export ANDROID_AVD_HOME='D:\Android\avd'; export MSYS_NO_PATHCONV=1
"$LOCALAPPDATA/Android/Sdk/emulator/emulator.exe" -avd GiaSuViet -read-only -no-snapshot-load -port 5554 -grpc 8554 \
  -memory 2048 -gpu swiftshader_indirect -no-audio -no-boot-anim -no-window -camera-front emulated -camera-back none
bash tools/video/emulator-up.sh --no-boot      # chờ boot xong rồi mới chạy; sau đó mở lại 2 app bằng am start nếu tác tử không trả lời
cd tools/video && npm install                  # @grpc/grpc-js, @grpc/proto-loader (lần đầu)
FFMPEG="$LOCALAPPDATA\Microsoft\WinGet\Links\ffmpeg.exe" nohup node tools/video/director.mjs > tools/video/out/director.log 2>&1 &
```

## 3. Lỗi đang gặp và cách định xử lý

1. **Kiểm tra nhanh (7B) quá chậm** — cảnh 04. Lần đầu soạn câu hỏi 98 s (máy học viên chỉ chờ 60 s → đã nâng lên 400 s); lần sau 150 s thì app gia sư bỏ (HTTP 499). Nguyên nhân khả dĩ: mỗi lần quay lại cảnh 04 trong **cùng một buổi** lại thêm một bản lời giảng, prompt dài dần. Có một lần AI ra câu hỏi méo ("…có nghiệm khi Δ ≥ không?", đáp án 0–3).
   Cách xử lý: quay 04 **ngay sau `--reset`, một lần duy nhất trên buổi mới**; trước khi mở kiểm tra nhanh để GPU rảnh (lời giảng Whisper và "Em chưa hiểu" đã xong). Nếu vẫn > 150 s: ghi trung thực trong video/báo cáo là máy GPU 4 GB chậm (đã biết, ADR 0014). Không đổi timeout app chỉ để quay.
2. **Chờ câu trả lời AI có công thức**: `find.textContaining` không tìm trong RichText → đã đổi sang chờ nút "Sao chép" (chỉ hiện khi trả lời xong).
3. **Hộp đồng ý nghe lời giảng chỉ hiện lần đầu** → thêm macro `tapIf`.
4. **Đồng hồ giải lao 1/1 cứ lặp** sau cảnh 03 → macro `stopBreak` trong phần chuẩn bị cảnh 04.
5. **"Mất hình khá lâu"** trên máy học viên: logic app đúng (kết nối WebRTC thật sự rớt > 20 s, không phải do tắt camera); xảy ra sau khi dừng ngang một lần quay. Xử lý: rời lớp rồi vào lại trước khi quay.
6. Tác tử: sau khi khởi động lại máy ảo, hai app có lúc không mở → `am start` lại. Sau `--reset` phải đăng nhập lại (rời lớp trước nếu đang ở phòng học).

## 3b. Thêm trong lượt hai

- **`--fast-quiz`** (commit 25dfe28): kiểm tra nhanh trong lớp dùng 3B khi bật cờ; mặc định vẫn 7B. Cảnh 04 thêm bước nạp sẵn 3B (`warmModel`) vì GPU 4 GB không giữ cả 7B lẫn 3B: không nạp trước thì 3B trả JSON hỏng hai lần + đổi model, app hết 150 s.
- **Đạo diễn treo giữa nhịp**: phản hồi long-poll tới tác tử bị rớt khi máy thiếu RAM → lệnh mất, đạo diễn chờ mãi. Sửa: lệnh đã gửi mà quá 3 s chưa có `/done` thì gửi lại ở lần hỏi kế tiếp (đã xảy ra 1 lần ở cảnh 07, cảnh vẫn chạy tiếp).
- **Máy ảo của Android Studio** đòi JWT: `emu-grpc.mjs` ghi khoá dạng JWK set, chờ máy ảo nạp vào `active.jwk`, header không có `typ`.
- **Không dùng `--lan` khi quay cảnh thanh toán** (xem cảnh 02).

## 4. Làm tiếp theo thứ tự

1. Đóng máy ảo trong Android Studio (hoặc đóng Studio), bật máy ảo riêng (lệnh mục 2), `demo-local.sh --reset --fast-review --fast-quiz --short-focus --whisper-volume --no-build` (không `--lan`), đăng nhập A = Minh Anh, B = cô Lan.
2. Quay **02**; ghim widget rồi quay lại **09** nếu muốn có widget.
3. `node tools/video/edit.mjs` (cả bộ) → `review.mjs` từng cảnh: không lộ mật khẩu/khoá trình chiếu, phụ đề khớp, mỗi tệp < 300 MB.
4. Chạy đủ `bash mobile/scripts/test.sh` + `flutter analyze`, cập nhật `TESTS` trong `scenes.mjs`, đọc lại lời cảnh 10, viết `docs/BAO-CAO-DOT-19.md`, ghi chú ROADMAP.

## 5. Lỗi thật đã sửa trong đợt (có test)

- Seed `--reset` qua nửa đêm vẫn có buổi 1-1 + lớp nhóm sau 5 phút (be57f62); vé máy chiếu cần khoá riêng (631c503); 1-1 đối phương tắt camera hiện chân dung (ad15b5b).
- Thông báo "Bài ôn đã sẵn sàng · Xem" không tự ẩn, che nút "Gợi ý tiếp" → `persist: false` + 5 s (`notification_snack_test.dart`: đỏ 1/3 trên mã cũ, xanh 3/3).
- Widget "Buổi học tới" cao 1 ô bị cắt dòng giờ → 2 ô, 110dp.
- **Chưa chạy lại đủ bộ test mobile** sau các sửa này.
