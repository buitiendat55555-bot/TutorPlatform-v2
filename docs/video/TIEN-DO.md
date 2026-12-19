# Đợt 19 — Tiến độ quay video giới thiệu (tạm dừng 2026-12-20, ~06:15)

Tạm dừng theo yêu cầu (tắt máy). **Chưa có video thành phẩm**: `C:\DoAn\video-gioi-thieu\` chưa được tạo.
Video, ảnh và tệp tạm nằm trong `tools/video/out/` (đã gitignore, không commit).

## 1. Cảnh đã có gì

| Cảnh | Trạng thái | Tệp |
|---|---|---|
| 00 Mở đầu (thẻ giới thiệu, nhóm, GVHD) | Đã dựng (chỉ ảnh + lời) | `tools/video/out/edit/00-mo-dau.mp4`, `-khong-tieng.mp4` |
| 01 Giao diện | Có bản tập, đã dựng thử (bộ quay cũ) | `out/rec/01-giao-dien/`, `out/edit/01-giao-dien.mp4` — **quay lại** ở lượt cuối |
| 02 Tìm → đặt → thanh toán | Chỉ tập; lần cuối hỏng vì "quá nhiều lịch chờ" (dữ liệu tập dồn lại) | quay lại sau `--reset` |
| 03 Phòng học 1-1 | **Đã quay thật** (12/12 nhịp, bộ quay gRPC, 05:31) — **chưa dựng** bản này | `out/rec/03-phong-hoc-1-1/{A,B}/*.mp4` + `out/timeline/03-phong-hoc-1-1.json`. `out/edit/03-…mp4` là bản dựng của lần TẬP cũ, bỏ |
| 04 Lời giảng Whisper, "Em chưa hiểu", kiểm tra nhanh | Chưa xong: nhịp 0–8 chạy được, hỏng ở kiểm tra nhanh (mục 3) | quay lại |
| 05 Bài ôn | Đã thử tay từng bước; chưa quay thật | — |
| 06 Lớp nhóm, 07 Khách QR | **Chưa tập lần nào** | — |
| 08 Trợ giảng AI | Tập chạy hết; câu đáp án tự chọn lời theo màn ("đã kiểm"/"chưa chắc") | quay lại |
| 09 Tập trung, thẻ ôn | Quay + dựng bằng bộ quay gRPC (54 s), hình tốt | `out/rec/09-…`, `out/edit/09-tap-trung-the-on.mp4`; quay lại nếu cần widget (máy ảo khởi động lại mất widget đã ghim) |
| 10 Kiểm thử + kết | Thẻ đã có; số test mobile cần cập nhật sau khi chạy đủ bộ | — |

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

## 4. Làm tiếp theo thứ tự

1. Bật máy ảo (lệnh mục 2), `demo-local.sh --reset --fast-review --short-focus --whisper-volume --no-build`, `demo-preflight.sh`, đăng nhập A = Minh Anh, B = thầy Huy (không quay màn đăng nhập).
2. Vào lớp 1-1 (setup `toLobby` + bấm Vào lớp), quay **04** một lần.
3. Đổi B = cô Lan, A = Gia Bảo: tập rồi quay **06**, **07** (lớp nhóm cùng lượt reset).
4. Reset, quay **05**, rồi **01, 02, 08, 09** (Minh Anh); ghim widget trước 09.
5. `node tools/video/edit.mjs` (cả bộ) → `review.mjs` từng cảnh: không lộ mật khẩu/khoá trình chiếu, phụ đề khớp, mỗi tệp < 300 MB.
6. Chạy đủ `bash mobile/scripts/test.sh` + `flutter analyze`, cập nhật `TESTS` trong `scenes.mjs`, đọc lại lời cảnh 10, viết `docs/BAO-CAO-DOT-19.md`, ghi chú ROADMAP.

## 5. Lỗi thật đã sửa trong đợt (có test)

- Seed `--reset` qua nửa đêm vẫn có buổi 1-1 + lớp nhóm sau 5 phút (be57f62); vé máy chiếu cần khoá riêng (631c503); 1-1 đối phương tắt camera hiện chân dung (ad15b5b).
- Thông báo "Bài ôn đã sẵn sàng · Xem" không tự ẩn, che nút "Gợi ý tiếp" → `persist: false` + 5 s (`notification_snack_test.dart`: đỏ 1/3 trên mã cũ, xanh 3/3).
- Widget "Buổi học tới" cao 1 ô bị cắt dòng giờ → 2 ô, 110dp.
- **Chưa chạy lại đủ bộ test mobile** sau các sửa này.
