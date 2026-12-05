# Kịch bản demo cho hội đồng (10–15 phút)

Mục tiêu: cho hội đồng thấy **app Flutter + trợ giảng AI chạy cục bộ** trong một buổi học thật, đúng góp ý của thầy hướng dẫn (web chỉ ở mức cơ bản). Mọi số liệu thời gian dưới đây đo trên máy dev (GPU 4 GB, Ollama native) — xem `docs/BAO-CAO-DOT-8.md`.

## 0. Chuẩn bị (làm trước giờ bảo vệ ~30 phút)

| Việc | Lệnh / thao tác | Ghi chú |
|---|---|---|
| Bật Docker Desktop, Ollama | mở app | Ollama phải chạy native (không Docker) để dùng GPU |
| Dựng toàn bộ hệ thống, dữ liệu mới | `infra/scripts/demo-local.sh --reset --lan --fast --start-in 16` | `--fast` = gợi ý bài tập 3B + bài ôn 3B + phiên tập trung 60 giây; `--start-in 16`: lớp nhóm bắt đầu đúng 16 phút nữa, buổi 1-1 ở mốc :00/:30 đầu tiên sau ≥ 16 phút (phòng mở trước 15 phút) |
| Xem mật khẩu demo | `infra/scripts/demo-local.sh --show-passwords` | **Không** ghi mật khẩu vào slide/tài liệu |
| Làm nóng model | mở app → Trợ giảng → hỏi 1 câu | Lần gọi đầu nạp model vào GPU (7B ~20–40 s) |
| Cài APK | `GiaSuViet-test.apk` (điện thoại thật, cùng Wi-Fi) hoặc `GiaSuViet-emulator.apk` (máy ảo) | APK trỏ IP LAN in ra khi chạy `--lan`; IP đổi thì build lại APK (xem mục 5) |
| Kiểm tra nhanh | `curl http://localhost:5081/health` → `Healthy` | Web: http://localhost:5174 |

Thiết bị: **Máy ảo Android trên laptop** (app, đăng nhập **gia sư cô Lan** — "Ghi lời giảng" và "Kiểm tra nhanh" chỉ có trên app) + **Điện thoại thật** (app, đăng nhập **học viên**). Web (laptop, http://localhost:5174) chỉ dùng để cho xem trang công khai/quản trị nếu được hỏi. Có thêm máy thì dùng cho học viên thứ hai ở lớp nhóm.

### Tài khoản (đuôi `@demo.tutorplatform.local`, mật khẩu demo chung)

| Vai | Email | Dùng cho |
|---|---|---|
| Học viên chính | `minhanh.nguyen@…` | App: buổi Toán đã xong có lời giảng + tóm tắt, bài ôn, buổi 1-1 sắp tới với thầy Huy, học tập trung, thẻ ôn |
| Học viên lớp nhóm | `giabao.tran@…`, `khanhlinh.le@…` | Lớp nhóm "Ôn tập phương trình bậc hai" của cô Lan |
| Gia sư | `lan.nguyen@…` (cô Lan, lớp nhóm), `huy.bui@…` (thầy Huy, buổi 1-1) | Web hoặc app |
| Quản trị | `admin@tutorplatform.local` | Web, chỉ nếu hội đồng hỏi |

## 1. Mở đầu — 1 phút
**Nói:** "Nền tảng kết nối gia sư; điểm khác biệt là trợ giảng AI chạy hoàn toàn trên máy của lớp (Ollama, Whisper), không gửi dữ liệu học sinh ra ngoài."
**Bấm:** app đăng nhập Minh Anh → trang chủ có widget "Buổi học tới".

## 2. Tìm gia sư bằng ngôn ngữ tự nhiên — 1 phút
**Bấm:** Khám phá → "Gợi ý gia sư" → gõ *"em lớp 9 yếu phương trình, học tối, dưới 300 nghìn"*.
**Nói:** "Embedding nomic-embed-text + lọc giá/lịch; không gọi AI cloud."

## 3. Lớp học trực tuyến (1 gia sư + học viên) — 4 phút
1. Máy ảo: cô Lan vào lớp nhóm (phòng mở 15 phút trước giờ). Điện thoại: Gia Bảo (hoặc Khánh Linh) vào lớp → lưới video.
2. Cô Lan bật **Ghi lời giảng**, nói 30–60 giây về Δ (ví dụ: *"đen ta bằng b bình phương trừ bốn a c, phương trình có nghiệm khi đen ta lớn hơn hoặc bằng không"*). Lời giảng hiện dần trên app — **chỉ ra "đen ta" đã thành Δ, "bình phương" thành ²** (chuẩn hoá thuật ngữ Đợt 8).
3. Học viên bấm **"Em chưa hiểu"** → trợ giảng giải thích lại 3 phút lời giảng gần nhất.
4. Học viên thả cảm xúc / chọn mức hiểu bài; gia sư thấy tổng hợp. Bấm **giải lao** → đồng hồ đồng bộ trên mọi máy.
5. Cô Lan bấm **Kiểm tra nhanh** → AI soạn câu từ lời giảng → học viên trả lời → bảng xếp hạng realtime.

**Nói:** "Âm thanh không lưu, chỉ lưu chữ; Whisper chạy trên máy."

## 4. Sau buổi học: bài ôn từ chính buổi học — 3 phút
**Bấm (điện thoại, đăng xuất rồi đăng nhập Minh Anh):** Lịch học → buổi **Toán với cô Lan (đã hoàn thành)** → "Tạo bài ôn từ buổi này".
- Màn hiện **từng bước thật**: đọc lời giảng ✓ → soạn thẻ (đang làm) → soạn quiz.
- **Nói trong lúc chờ:** "Việc chạy nền — em có thể rời màn, xong sẽ có thông báo." → bấm Back, mở Học tập trung (phiên 60 giây với `--fast`) → thông báo "Bài ôn đã sẵn sàng" đến → bấm thông báo → mở thẳng bài ôn.
- Lật thẻ, làm quiz. **Chỉ ra câu "Điều kiện có nghiệm" có đáp án Δ ≥ 0** (luật kiến thức Đợt 8 chặn lỗi Δ > 0).

Thời gian đo (Đợt 8): chế độ nhanh 3B và 7B — xem bảng ở `docs/BAO-CAO-DOT-8.md` mục 2.

## 5. Chụp bài tập + gợi ý từng bước — 2 phút
**Bấm:** Trợ giảng → Chụp bài tập → chọn ảnh `ai/samples/homework/phuong-trinh-bac-hai.jpg` (chép sẵn vào điện thoại) → sửa đề nếu cần → gợi ý từng bước → "Xem đáp án".
Bài lời văn: gõ đề ở bước sửa đề (ví dụ bài chuyển động lớp 8). Nhãn **"đã kiểm"** chỉ hiện khi máy tính thế số kiểm lại khớp đề.
**Nói:** "Model thị giác + model ngôn ngữ cục bộ; đáp số được kiểm bằng bộ giải C#, không tin mù model."

## 6. Hỏi bằng giọng nói, thẻ ôn, học tập trung — 1 phút
Trợ giảng → micro → hỏi *"đạo hàm của x bình phương là gì"* → trả lời + đọc to. Thẻ ôn vuốt (Leitner). Học tập trung: cây đã trồng 3 hôm trước + 1 cây héo (dữ liệu seed).

## 7. Kết — 30 giây
"Toàn bộ chạy được khi ngắt Internet (đã kiểm bằng Docker mạng cô lập). Bản công khai trên cloud dùng cùng mã."

---

## Phương án dự phòng

| Sự cố | Dấu hiệu | Xử lý ngay |
|---|---|---|
| AI chậm (GPU yếu, model chưa nạp) | "Đang soạn" quá 1 phút | Nói "việc chạy nền", chuyển sang phần khác, quay lại khi có thông báo. Hoặc mở **Nội dung ôn tập → "Thẻ ôn buổi học: Toán (bài ôn mẫu)"** (seed sẵn, cùng buổi). Lần sau chạy với `--fast` |
| Ollama tắt / lỗi | app báo "Trợ giảng chưa sẵn sàng" (503) | `ollama serve` hoặc mở lại app Ollama; kiểm tra `ollama ps`; không cần khởi động lại API |
| Mạng Wi-Fi hội trường chặn thiết bị nhìn nhau | điện thoại không vào được API | Dùng **máy ảo** trên laptop (`GiaSuViet-emulator.apk`, trỏ `10.0.2.2`) — không cần Wi-Fi; hoặc phát hotspot từ điện thoại, chạy lại `demo-local.sh --lan` và build lại APK theo IP mới |
| Mất Internet hoàn toàn | — | Không ảnh hưởng: toàn bộ stack chạy local, AI offline |
| Video lớp nhóm không lên (camera bị chặn) | ô video đen | Lớp vẫn chạy (lời giảng, Em chưa hiểu, kiểm tra nhanh không phụ thuộc camera); ô của mình hiện chữ đầu tên |
| Whisper chưa có model | "ghi lời giảng chưa sẵn sàng" | Dùng buổi Toán **đã xong** (lời giảng seed sẵn) cho phần 4; bỏ bước 3.2 |
| Hết giờ / quên `--start-in` | phòng chưa mở | `demo-local.sh --reset --start-in 16` (mất ~2 phút), trong lúc chờ demo phần 2, 4, 5 |
| Dữ liệu bị bẩn do thử trước | lịch lạ, thông báo cũ | `demo-local.sh --reset` — buổi Toán đã xong, tóm tắt, bài ôn mẫu, phiên tập trung tự có lại |

## Sau buổi demo
`infra/scripts/demo-local.sh --down` (giữ dữ liệu) — không đụng tới bản cloud.
