# Checklist thử thật trên điện thoại (Đợt 4–5)

Mục tiêu: chạy stack local trên laptop, hai hoặc ba điện thoại cùng Wi-Fi vào **buổi 1-1** và **lớp nhóm**, thử lời giảng Whisper, "Em chưa hiểu" (7B) và **Kiểm tra nhanh**.
Tài liệu này không ghi mật khẩu. Mật khẩu demo nằm ở `C:\DoAn\keys\demo-local.env`, hoặc chạy script với `--show-passwords` rồi tự xem trên màn hình.

## 0. Chuẩn bị một lần

1. **Mở cổng 5081** cho mạng Private bằng PowerShell **chạy với quyền Administrator**:
   ```powershell
   New-NetFirewallRule -DisplayName "TutorPlatform API 5081" -Direction Inbound -Protocol TCP -LocalPort 5081 -Profile Private -Action Allow
   ```
   Kiểm tra Wi-Fi đang ở chế độ Private: **Settings → Network & internet → Wi-Fi → (tên mạng) → Private network**. Gỡ quy tắc khi không cần nữa:
   `Remove-NetFirewallRule -DisplayName "TutorPlatform API 5081"`.
2. Docker Desktop và Ollama đang chạy, đã có model `qwen2.5:7b-instruct` và `nomic-embed-text` (`ollama list`).
3. Whisper: file `C:\DoAn\TutorPlatform\ai\models\ggml-base.bin` phải có. Script tự gắn thư mục này vào container.
4. Cài APK lên điện thoại: `C:\DoAn\GiaSuViet-test.apk` (trỏ `http://192.168.1.11:5081`, build lại ngày 05/12/2026). **IP Wi-Fi của laptop đổi** thì phải build lại (xem mục 4). Lưu ý: lúc build lần này laptop đang có IP `192.168.1.3` (không phải `.11`); nếu `--lan` vẫn in `192.168.1.3` thì phải build lại. Máy ảo Android dùng `C:\DoAn\GiaSuViet-emulator.apk` (`http://10.0.2.2:5081`).

## 1. Khởi động (Git Bash, tại thư mục repo)

```bash
bash infra/scripts/demo-local.sh --start-in 16 --lan
```

- `--start-in 16` xoá rồi seed lại dữ liệu demo. **Lớp nhóm** bắt đầu đúng 16 phút sau. **Buổi 1-1** bắt đầu ở mốc :00/:30 gần nhất cách ít nhất 16 phút, vì lịch 1-1 bắt buộc theo bước 30 phút. Chạy lúc **:14 hoặc :44** thì hai buổi bắt đầu gần như cùng lúc.
- Phòng mở **15 phút trước giờ học**. Với `--start-in 16`, khoảng 1 phút sau khi seed đã vào được lớp nhóm.
- `--lan` mở API ra `0.0.0.0:5081` và in dòng `Điện thoại: APK trỏ http://<IP>:5081`. **Đối chiếu IP này với IP lúc build APK.**
- **Đợt 5 — chế độ demo nhanh** (chỉ stack local, mặc định tắt): thêm `--fast-hints` (gợi ý *Chụp bài tập* dùng `qwen2.5:3b-instruct`: 4–15 giây thay vì 35–45 giây, nhưng dễ sai bước hơn), `--short-focus` (phiên *Học tập trung* 60 giây thay vì 25 phút; app ghi "Bắt đầu 1 phút" theo máy chủ) hoặc `--fast` (cả hai). Ví dụ: `bash infra/scripts/demo-local.sh --start-in 16 --lan --fast`. Script in ra chế độ đang bật.
- Kiểm tra từ điện thoại: mở trình duyệt vào `http://<IP>:5081/health`, phải thấy `Healthy`.

## 2. Thiết bị và tài khoản

**Buổi 1-1** (Toán THCS)

| Thiết bị | Tài khoản | Việc cần thử |
|---|---|---|
| Điện thoại A | gia sư `huy.bui@demo.tutorplatform.local` | ghi lời giảng, Kiểm tra nhanh, đồng hồ giải lao |
| Điện thoại B | học viên `minhanh.nguyen@demo.tutorplatform.local` | video, "Em chưa hiểu", trả lời quiz |

**Lớp nhóm** ("Ôn tập phương trình bậc hai")

| Thiết bị | Tài khoản | Việc cần thử |
|---|---|---|
| Điện thoại A (đăng xuất, đăng nhập lại) | gia sư `lan.nguyen@demo.tutorplatform.local` | dạy, ghi lời giảng, **Kiểm tra nhanh** |
| Điện thoại B | học viên `giabao.tran@demo.tutorplatform.local` | học viên 1 |
| Điện thoại C hoặc máy ảo | học viên `khanhlinh.le@demo.tutorplatform.local` | học viên 2 |

## 3. Kịch bản và kết quả mong đợi

1. **Vào lớp:** vào Tài khoản → Lớp học nhóm → Lớp của tôi → **Vào lớp**.
   - Mong đợi: lưới video hiện đủ người; trạng thái "Đã kết nối".
2. **Ghi lời giảng (gia sư):** vào Công cụ lớp → Ghi lời giảng → đồng ý → giảng khoảng 2–3 phút về phương trình bậc hai.
   - Mong đợi: mỗi đoạn khoảng 30 giây hiện chữ tiếng Việt (Whisper base có thể sai dấu ở vài từ).
3. **Em chưa hiểu (học viên):** bấm nút → AI giải thích lại đoạn vừa giảng (7B).
   - Mong đợi: có chữ sau khoảng 10–30 giây trên máy GPU 4 GB.
4. **Kiểm tra nhanh (gia sư):** vào Công cụ lớp → **Kiểm tra nhanh**.
   - Gia sư thấy "Trợ giảng đang soạn 3 câu hỏi…" (thường 20–60 giây với 7B).
   - Sau đó cả lớp thấy đếm ngược 5 giây. Mỗi câu có 20 giây để trả lời, rồi 6 giây xem đáp án và giải thích.
   - Học viên chạm A–D thì máy rung. Gia sư thấy đáp án đúng và dòng "x/2 bạn đã trả lời". Bảng xếp hạng cập nhật ngay.
   - Hết 3 câu: người đứng đầu thấy **"Bạn đứng đầu lớp!"** kèm pháo hoa; người khác thấy tên người đứng đầu.
   - Thử thêm: gia sư bấm **Dừng** giữa chừng thì mọi máy chuyển sang màn kết quả. Một học viên thoát ra rồi vào lại giữa bài thì vẫn thấy đúng câu đang chạy.
   - Chưa ghi lời giảng mà bấm Kiểm tra nhanh: AI soạn từ tài liệu buổi học. Nếu không có cả tài liệu thì hiện lỗi "Chưa có lời giảng 10 phút gần đây…".
5. **Sáng/tối:** đổi giao diện trong Tài khoản; lớp phủ quiz phải đọc rõ ở cả hai chế độ.

## 4. Khi có sự cố

| Triệu chứng | Cách xử lý |
|---|---|
| Điện thoại báo không kết nối được máy chủ | Kiểm tra lại quy tắc tường lửa, mạng Private, cùng Wi-Fi và đúng IP; mở thử `/health` trên trình duyệt điện thoại |
| IP laptop đã đổi | `cd mobile && flutter build apk --debug --dart-define=API_BASE_URL=http://<IP-mới>:5081`, rồi chép `build/app/outputs/flutter-apk/app-debug.apk` sang `C:\DoAn\GiaSuViet-test.apk` |
| Không có nút "Vào lớp" | Chưa tới cửa sổ 15 phút trước giờ học, hoặc đã quá giờ: chạy lại lệnh ở mục 1 |
| Kiểm tra nhanh báo AI bận hoặc ngoại tuyến | Kiểm tra Ollama (`ollama ps`); 7B tải lần đầu mất khoảng 30 giây |
| Video không nối giữa 2 điện thoại | Chờ 20 giây để hiện link Jitsi dự phòng (xem `docs/HUONG-DAN-THU-LOP-HOC.md`) |

## 5. Đợt 5 — đã tự kiểm thay máy thật, còn lại phải thử tay

Đã kiểm tự động hoặc trên máy ảo (không cần làm lại):

| Nội dung | Cách kiểm | Kết quả |
|---|---|---|
| Lớp nhóm 3, 4, 5 người: vào lần lượt, mesh WebRTC đủ mọi cặp (tín hiệu tới đúng người), cảm xúc, rời/vào lại, rớt mạng | Test tích hợp SignalR, mỗi người một client thật (`GroupClassMultiClientTests`) | ☑ đạt |
| Kiểm tra nhanh với 4 học viên trả lời cùng lúc, bảng xếp hạng, rớt mạng giữa bài vào lại, gia sư dừng | Như trên | ☑ đạt |
| Học tập trung đủ phiên + XP (nhãn theo máy chủ: "1 phút" khi bật `--short-focus`, "25 phút" khi tắt), Chụp bài tập (gõ đề → gợi ý 3B), giao diện tối, widget màn hình chính, lớp nhóm trên một máy (sảnh chờ, lưới 4 ô, bảng trắng) | Máy ảo Android, ảnh ở `docs/screenshots/dot-5/` | ☑ đạt |

Vẫn phải thử trên điện thoại thật (máy ảo và test không thay được):

- [ ] **Âm thanh/hình ảnh WebRTC** giữa 2–5 điện thoại thật cùng Wi-Fi (test chỉ kiểm đường tín hiệu, không kiểm media).
- [ ] **Ghi lời giảng bằng micro thật** (chất lượng Whisper base với giọng thật, tiếng ồn lớp học).
- [ ] **Hỏi bằng giọng nói**: giọng đọc tiếng Việt của điện thoại (máy ảo không có sẵn giọng vi-VN).
- [ ] **Chụp bài tập bằng camera thật** (ảnh nghiêng, thiếu sáng) với `qwen2.5vl:3b`.
- [ ] **Học tập trung**: khoá màn hình/nhận cuộc gọi trong phiên trên máy thật (hành vi `paused` khác nhau giữa các hãng).
- [ ] **Rung phản hồi** (máy ảo không rung).
- [ ] **Widget** khi có buổi 1-1 đã xác nhận (máy ảo mới chụp trạng thái "Chưa có buổi nào sắp tới").
