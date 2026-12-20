# Đợt 19 — Tiến độ quay video giới thiệu (cập nhật 2026-12-20, ~09:30)

**Lượt quay thứ hai đang dừng giữa chừng**: từ 09:14 Android Studio (người dùng mở lúc 08:43) chạy AVD `GiaSuViet` ở chế độ nhúng; máy ảo riêng `-memory 2048` của bộ quay không khởi động được ("Another emulator instance is running"), cảnh 02 đứt ở nhịp 5 khi máy ảo của Studio khởi động lại (09:20). Không tắt máy ảo/Studio của người dùng.
Video, ảnh và tệp tạm nằm trong `tools/video/out/` (đã gitignore, không commit).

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
