# Kịch bản demo cho hội đồng (10–15 phút)

Mục tiêu: cho hội đồng thấy **app Flutter + trợ giảng AI chạy cục bộ** trong một buổi học thật, đúng góp ý của thầy hướng dẫn (web chỉ ở mức cơ bản). Mọi số liệu thời gian dưới đây đo trên máy dev (GPU 4 GB, Ollama native) — xem `docs/BAO-CAO-DOT-8.md`.

Giao diện app theo nhận diện **"Vở ô li"** (Đợt 11–12, ADR 0026): giấy kẻ ô + lề đỏ, lời nhắn mực tím viết tay, chế độ tối là "bảng đen". Ảnh từng bước ở mục "Ảnh minh hoạ" cuối tài liệu (chụp máy ảo Đợt 12). Toàn bộ kịch bản đã có **kiểm thử tự động trên máy ảo** (`mobile/scripts/demo-e2e.sh`, `docs/KIEM-THU-DEMO-E2E.md`) — chạy một lần trước giờ bảo vệ để chắc mọi bước còn chạy.

## 0. Chuẩn bị (làm trước giờ bảo vệ ~30 phút)

| Việc | Lệnh / thao tác | Ghi chú |
|---|---|---|
| Bật Docker Desktop, Ollama | mở app | Ollama phải chạy native (không Docker) để dùng GPU |
| Dựng toàn bộ hệ thống, dữ liệu mới | `infra/scripts/demo-local.sh --reset --lan --fast` | `--fast` = gợi ý bài tập 3B + bài ôn 3B + phiên tập trung 60 giây (giọng nói **vẫn** large-v3-turbo; chỉ `--fast-speech` mới về base — Đợt 16). **Đợt 17:** `--reset` mặc định cho **lớp nhóm và buổi 1-1 (thầy Huy – Minh Anh) cùng bắt đầu sau 5 phút** (phòng mở trước 15 phút ⇒ vào được ngay); muốn khác thì `--start-in <phút>`. Gia sư demo có ảnh đại diện (chân dung vẽ tay, giống nhau trên web và app) |
| **Kiểm tra + làm nóng AI** (Đợt 17) | `infra/scripts/demo-preflight.sh --lan` | Kiểm Docker, cổng 5081/5174, tường lửa, IP LAN (so với IP của APK), Ollama + model, Whisper large-v3-turbo; rồi nạp model vào GPU và gọi thử **1 gợi ý bài tập + 1 lần chép lời** để lần bấm đầu trước hội đồng không chậm. In `SẴN SÀNG DEMO` hoặc các mục `[LỖI]` kèm cách sửa |
| Xem mật khẩu demo | `infra/scripts/demo-local.sh --show-passwords` | **Không** ghi mật khẩu vào slide/tài liệu |
| Làm nóng model | `demo-preflight.sh` đã làm (hoặc mở app → Trợ giảng → hỏi 1 câu) | Ollama giữ model 30–60 phút; nếu nghỉ lâu hơn thì chạy lại preflight ngay trước khi vào phòng |
| Cài APK | `GiaSuViet-test.apk` (điện thoại thật, cùng Wi-Fi) hoặc `GiaSuViet-emulator.apk` (máy ảo) | APK trỏ IP LAN in ra khi chạy `--lan`; IP đổi thì build lại APK (xem mục 5) |
| Kiểm tra nhanh | `curl http://localhost:5081/health` → `Healthy` | Web: http://localhost:5174 |
| Chạy thử cả kịch bản (tuỳ chọn, ~10 phút) | `mobile/scripts/demo-e2e.sh` (stack `--lan` thì thêm `--api http://<IP>:5081 --health http://<IP>:5081/health`) | Máy ảo tự đi hết các bước dưới; log `▶ KỊCH BẢN: …`; hỏng thì in chữ trên màn lúc hỏng |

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
**Bấm:** app đăng nhập Minh Anh → trang chủ trên giấy ô li, lời nhắn mực tím **"Hôm nay học gì?"**, thẻ buổi học tới, hàng môn học mỗi môn một màu. Ngoài app có widget Android "Buổi học tới".
**Nói (10 giây):** "Giao diện lấy cảm hứng từ cuốn vở ô li của học sinh — có cả chế độ tối kiểu bảng đen." (cho xem chế độ tối: Tài khoản → Giao diện → Tối).

## 2. Tìm gia sư bằng ngôn ngữ tự nhiên — 1 phút
**Bấm:** trang chủ → **"Mở trợ giảng"** → ô **"Gợi ý gia sư"** trong lưới công cụ → gõ *"em lớp 9 yếu phương trình, học tối, dưới 300 nghìn"*.
**Nói:** "Embedding nomic-embed-text + lọc giá/lịch; không gọi AI cloud."

## 3. Lớp học trực tuyến (1 gia sư + học viên) — 4 phút
1. Máy ảo: cô Lan → Tài khoản → **Lớp học nhóm** → "Vào lớp" → sảnh "Phòng học đã mở" → Vào lớp (phòng mở 15 phút trước giờ). Điện thoại: Gia Bảo (hoặc Khánh Linh) vào lớp → lưới video; ô chưa có hình là trang vở có chân dung vẽ tay.
2. Cô Lan mở nút **"Công cụ lớp"** → **Ghi lời giảng**, nói 30–60 giây về Δ (ví dụ: *"đen ta bằng b bình phương trừ bốn a c, phương trình có nghiệm khi đen ta lớn hơn hoặc bằng không"*). Lời giảng hiện dần trong khung "lời giảng trực tiếp" (thu gọn được) — **chỉ ra "đen ta" đã thành Δ, "bình phương" thành ²** (chuẩn hoá thuật ngữ Đợt 8).
3. Học viên bấm **"Em chưa hiểu"** → trợ giảng giải thích lại 3 phút lời giảng gần nhất.
4. Học viên thả cảm xúc / chọn mức hiểu bài; gia sư thấy tổng hợp. Công cụ lớp → **Đồng hồ giải lao** → chọn `1 / 1 · thử nhanh` (1 phút học, 1 phút nghỉ) → Bắt đầu → đồng hồ vòng đồng bộ trên mọi máy, hết giờ thì reo chuông/rung kể cả khi máy im lặng.
5. Công cụ lớp → **Kiểm tra nhanh** → AI soạn 3 câu từ lời giảng → học viên chọn thẻ A/B/C/D → bảng xếp hạng realtime → người thắng nhận con dấu **"Giỏi lắm!"** + pháo giấy.

**Nói:** "Âm thanh không lưu, chỉ lưu chữ; Whisper chạy trên máy."

## 3b. Mời hội đồng vào lớp bằng mã QR + kiểm tra nhanh kiểu Kahoot — 3 phút (Đợt 16)
Hội đồng **tự cầm điện thoại** tham gia, không cần tài khoản, không cài app (chỉ mở trình duyệt). Cần stack chạy với `--lan` (in ra dòng `Khách (QR): http://<IP LAN>:5174/khach/<mã>`) và Windows Firewall mở cổng web **5174** + API **5081** (mạng Private). Thiết kế, giới hạn và bảo mật: ADR 0028.

1. Máy ảo (cô Lan, đang trong lớp nhóm) → **Công cụ lớp** → **"Mời khách (mã QR)"** → hiện mã QR trên thẻ giấy trắng (quét được cả ở chế độ tối), mã 6 số (ví dụ `482 913`), giờ hết hạn (mặc định 30 phút, không quá giờ đóng phòng), tối đa 10 khách.
2. **Nói:** "Mời thầy cô quét mã." Hội đồng quét QR bằng camera điện thoại → trang `/khach/<mã>` mở sẵn mã → ghi tên (ví dụ *"Thầy Hùng"*) → **Vào lớp**. Không quét được: mở `http://<IP LAN>:5174/khach` rồi gõ 6 số.
3. Bảng mời trên máy ảo tự cập nhật **"n/10 khách đã vào"** kèm tên (mỗi 5 giây).
4. Khách bấm **"Đã hiểu"** / **"Chậm lại"** → máy cô Lan hiện thông báo ngắn *"Thầy Hùng (khách): Chậm lại"*.
5. Công cụ lớp → **Kiểm tra nhanh** → AI soạn câu từ lời giảng (hoặc chờ ~1 phút với 7B; `--fast` không ảnh hưởng bước này):
   - Điện thoại khách: **đếm ngược 5 giây** → câu hỏi + thanh thời gian 20 giây → 4 ô A/B/C/D (mỗi ô một hình ●■▲◆, không chỉ dựa vào màu).
   - **Điểm theo tốc độ**: đúng được 100 + tối đa 50 điểm thưởng, trả lời càng nhanh càng nhiều; sai 0 điểm.
   - Hết giờ: hiện đáp án đúng + giải thích, **bảng xếp hạng trực tiếp** chung học viên và khách (tên khách có đuôi "(khách)").
   - Kết thúc: ai trong **top 3** thấy con dấu **"Top 3!"** + pháo giấy (trên web và trên app). Máy bật "giảm chuyển động" thì không có pháo giấy.
6. **Máy chiếu (Đợt 17):** thẻ mời có dòng **"Màn trình chiếu"** `http://<IP LAN>:5174/trinh-chieu/<mã>#k=<khoá>` (**Đợt 19:** đường dẫn kèm khoá riêng của gia sư, chỉ mã QR công khai thì không mở được màn này; đừng chiếu thẻ mời lên màn hình chung, khoá nằm sau `#` nên không gửi lên máy chủ hay lưu log) → mở trên laptop nối máy chiếu, bấm nút toàn màn hình. Màn hiện QR + mã 6 số cỡ lớn, bảng xếp hạng kiểm tra nhanh và câu hỏi nổi bật, cập nhật trực tiếp. Mở màn này **trước bước 2** để hội đồng quét QR ngay trên màn chiếu.
7. **Hỏi đáp ẩn danh (Đợt 17):** khách gõ câu hỏi ở trang khách (học viên dùng nút 💬 trên app), mọi người thả tim để đẩy câu lên; câu nhiều tim nhất hiện trên máy chiếu. Gia sư mở 💬 trên app → **Đánh dấu đã trả lời** (câu xuống cuối) hoặc **Ẩn**. **Nói:** "Không ai thấy tên người hỏi, kể cả gia sư."
8. **Bình chọn nhanh (Đợt 17):** Công cụ lớp → **Bình chọn nhanh** → gõ câu (ví dụ *"x² + 1 = 0 có mấy nghiệm thực?"*) + 2–4 lựa chọn → **Mở bình chọn**. Khách bấm chọn trên điện thoại (đổi ý được), thanh phần trăm trên máy chiếu nhích theo từng phiếu. **Đóng bình chọn** để chốt kết quả.
9. Kết thúc: **"Kết thúc mời"** trên bảng mời → điện thoại khách báo lớp đã kết thúc; mã cũ không dùng lại được.

**Nói:** "Khách chỉ xem thông tin lớp, thả cảm xúc, trả lời kiểm tra nhanh, hỏi ẩn danh và bình chọn — không có camera, micro, chat hay lời giảng; token khách không mở được bất kỳ API nào khác (có test bảo mật)."

| Sự cố | Xử lý |
|---|---|
| Điện thoại khách không mở được trang | Kiểm tra cùng Wi-Fi, Firewall mở 5174 + 5081; mạng hội trường chặn thiết bị nhìn nhau ⇒ bật hotspot điện thoại, chạy lại `demo-local.sh --lan` |
| "Lớp đã đủ khách" | Mặc định 10 khách; bấm **Đổi mã** không tăng giới hạn — nhờ người đã xong bấm Rời lớp, hoặc demo với ít người hơn |
| "Mã đã hết hạn" | Bấm **Đổi mã** để lấy mã mới (QR mới) |

## 4. Sau buổi học: bài ôn từ chính buổi học — 3 phút
**Bấm (điện thoại, đăng xuất rồi đăng nhập Minh Anh):** Lịch học → buổi **Toán với cô Lan (đã hoàn thành)** → "Tạo bài ôn từ buổi này".
- Màn hiện **từng bước thật**: đọc lời giảng ✓ → soạn thẻ (đang làm) → soạn quiz.
- **Nói trong lúc chờ:** "Việc chạy nền — em có thể rời màn, xong sẽ có thông báo." → bấm Back, mở Học tập trung (phiên 60 giây với `--fast`) → thông báo "Bài ôn đã sẵn sàng" đến → bấm thông báo → mở thẳng bài ôn.
- Lật thẻ (thẻ ghi nhớ kẻ dòng, lật 3D, chấm mức nhớ), làm quiz. **Chỉ ra câu "Điều kiện có nghiệm" có đáp án Δ ≥ 0** (luật kiến thức Đợt 8 chặn lỗi Δ > 0).

Thời gian đo (Đợt 8): chế độ nhanh 3B và 7B — xem bảng ở `docs/BAO-CAO-DOT-8.md` mục 2.

## 5. Chụp bài tập + gợi ý từng bước — 2 phút
**Chọn sẵn bài (Đợt 20, đo trên stack demo, xem bảng dưới):** dùng **bài hình chữ nhật** — nhanh nhất mà vẫn ra nhãn **"đã kiểm"**.
- Cách nhanh nhất (stack `--fast`, model 3B): Trợ giảng → **Chụp bài tập** → **"Hoặc gõ đề bài"** → gõ *"Một hình chữ nhật có chu vi 30 cm, chiều dài hơn chiều rộng 3 cm. Tính diện tích hình chữ nhật."* → gợi ý từng bước → "Xem đáp án" (54 cm², **đã kiểm**, ~10–12 s).
- Muốn khoe đọc ảnh: chọn ảnh `ai/samples/homework/hinh-chu-nhat.jpg` (chép sẵn vào điện thoại) → đọc đề ~26 s → gợi ý ~30 s (GPU 4 GB phải đổi model thị giác sang 3B) → "đã kiểm" 3/4 lần.
- **Không dùng** ảnh `phuong-trinh-bac-hai.jpg` trước hội đồng: câu b "tổng hai nghiệm" máy không thế lại kiểm được nên luôn "chưa chắc" (7B mất ~145 s), và 3B còn ra sai (5/2 thay vì 7/2).

| Bài (5 bài của kịch bản + 1 ảnh mới) | 3B `--fast` (thời gian gợi ý, nhãn) | 7B mặc định |
|---|---|---|
| **Gõ đề hình chữ nhật chu vi 30 cm** | **10–12 s, đã kiểm 4/4** (54 cm²) | 74–83 s, đã kiểm 2/2 |
| Ảnh `hinh-chu-nhat.jpg` (mới) | đọc 25–27 s + gợi ý 29–36 s, đã kiểm 3/4 | — |
| Gõ đề chuyển động (50/40 km/h, 9 giờ) | 15–18 s, đã kiểm 1/6 | **56–58 s, đã kiểm 2/2** |
| Gõ đề x² − 5x + 6 = 0 | 12–15 s, chưa chắc 0/6 | 71–80 s, đã kiểm 2/2 |
| Gõ đề gà chó (36 con, 100 chân) | 4 s, **sai** (24/12) | 76 s, đã kiểm 2/2 |
| Ảnh `phuong-trinh-bac-hai.jpg` | đọc ~30 s + 31–33 s, chưa chắc, 3B sai | đọc 25–27 s + 118–122 s, chưa chắc |

Số đo: `node infra/scripts/demo-homework-pick.mjs` (kết quả `docs/demo/chon-bai-chup-*.json`). Mỗi học viên có giới hạn 10 lần gọi AI/phút và hạn mức trong ngày: tập dượt nhiều thì `--reset` lại trước giờ bảo vệ.

**Bấm (cũ, vẫn dùng được):** Trợ giảng → ô **Chụp bài tập** → chọn ảnh → sửa đề nếu cần → gợi ý từng bước → "Xem đáp án".
Không có ảnh: bấm **"Hoặc gõ đề bài"**. Bài lời văn: gõ đề ở bước sửa đề (ví dụ bài chuyển động lớp 8). Nhãn **"đã kiểm"** chỉ hiện khi máy tính thế số kiểm lại khớp đề.
**Nói:** "Model thị giác + model ngôn ngữ cục bộ; đáp số được kiểm bằng bộ giải C#, không tin mù model."

## 6. Hỏi bằng giọng nói, thẻ ôn, học tập trung — 1 phút
Trợ giảng → micro → hỏi *"đạo hàm của x bình phương là gì"* → trả lời + đọc to. Thẻ ôn vuốt (Leitner). Học tập trung: trang vở có **XP hôm nay**, **chuỗi ngày liên tiếp** và khu vườn (cây đã trồng 3 hôm trước + 1 cây héo — dữ liệu seed); hoàn thành phiên thì có con dấu "Xong!".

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
| Video lớp nhóm không lên (camera bị chặn) | ô video đen | Lớp vẫn chạy (lời giảng, Em chưa hiểu, kiểm tra nhanh không phụ thuộc camera); ô chưa có hình hiện trang vở có chân dung vẽ tay. **Đợt 19:** buổi 1-1 cũng vậy — đối phương tắt camera thì hiện chân dung + "Chưa bật camera", không còn khung đen |
| Thông báo "… · Xem" nằm mãi ở đáy màn | che nút dưới cùng (vd. "Gợi ý tiếp") | **Đợt 19 đã sửa:** thông báo tự ẩn sau 5 giây. Bản APK cũ: vuốt thông báo sang bên hoặc bấm "Xem" |
| Whisper chưa có model | "ghi lời giảng chưa sẵn sàng" | Dùng buổi Toán **đã xong** (lời giảng seed sẵn) cho phần 4; bỏ bước 3.2 |
| Hết giờ / quên `--start-in` | phòng chưa mở | `demo-local.sh --reset --start-in 16` (mất ~2 phút), trong lúc chờ demo phần 2, 4, 5 |
| Dữ liệu bị bẩn do thử trước | lịch lạ, thông báo cũ | `demo-local.sh --reset` — buổi Toán đã xong, tóm tắt, bài ôn mẫu, phiên tập trung tự có lại |
| Tập demo buổi tối, sau `--reset` không có buổi 1-1 | log API: "bỏ qua lịch \"sắp diễn ra\"" | **Đợt 19 đã sửa:** `--reset` giờ nào cũng có buổi 1-1 và lớp nhóm sau 5 phút, kể cả buổi vắt qua nửa đêm (kéo sang ngày hôm sau). Còn lỗi thì dùng video dự phòng ở `C:\DoAn\demo-du-phong\` hoặc video giới thiệu `C:\DoAn\video-gioi-thieu\` |

## Ảnh minh hoạ (máy ảo, Đợt 12 — giao diện "Vở ô li")

| Bước | Ảnh |
|---|---|
| 1. Trang chủ học viên | <img src="screenshots/dot-12/may-ao/hs-01-trang-chu-sang-sau.png" width="150"> <img src="screenshots/dot-12/may-ao/hs-01-trang-chu-toi-sau.png" width="150"> |
| 2. Trợ giảng (lưới công cụ) | <img src="screenshots/dot-12/may-ao/hs-14-tro-giang-sang-sau.png" width="150"> |
| Hồ sơ gia sư, đặt lịch | <img src="screenshots/dot-12/may-ao/hs-16-ho-so-gia-su-sang-sau.png" width="150"> <img src="screenshots/dot-12/may-ao/hs-18-dat-lich-sang-sau.png" width="150"> |
| 3. Lớp nhóm: sảnh, trong phòng, công cụ lớp | <img src="screenshots/dot-12/may-ao/gs-09-sanh-phong-hoc-sang-sau.png" width="150"> <img src="screenshots/dot-12/may-ao/gs-10-lop-nhom-trong-phong-sang-sau.png" width="150"> <img src="screenshots/dot-12/may-ao/gs-12-cong-cu-lop-sang-sau.png" width="150"> |
| 3. Giải lao, lời giảng, kiểm tra nhanh (golden 360dp) | <img src="screenshots/dot-12/sau/15b-phong-hoc-giai-lao-sang.png" width="150"> <img src="screenshots/dot-12/sau/16-phong-hoc-loi-giang-sang.png" width="150"> <img src="screenshots/dot-12/sau/17-kiem-tra-nhanh-sang.png" width="150"> |
| 3b. Mời khách (app gia sư, Đợt 16) | <img src="screenshots/dot-16/20-moi-khach-qr-sang.png" width="150"> <img src="screenshots/dot-16/20-moi-khach-qr-toi.png" width="150"> |
| 3b. Khách trên điện thoại: nhập tên, đếm ngược, trả lời, đáp án, top 3 | <img src="screenshots/dot-16/10-khach-nhap-ten-dt-sang.png" width="120"> <img src="screenshots/dot-16/12-khach-dem-nguoc-dt-sang.png" width="120"> <img src="screenshots/dot-16/13-khach-tra-loi-dt-toi.png" width="120"> <img src="screenshots/dot-16/14-khach-xem-dap-an-dt-toi.png" width="120"> <img src="screenshots/dot-16/15-khach-top3-phao-giay-dt-sang.png" width="120"> |
| 3b. Màn trình chiếu, hỏi đáp và bình chọn (Đợt 17) | <img src="screenshots/dot-17/web/trinh-chieu-1920-sang.png" width="260"> <img src="screenshots/dot-17/web/trinh-chieu-binh-chon-1920-toi.png" width="260"> <img src="screenshots/dot-17/web/khach-binh-chon-390-sang.png" width="120"> <img src="screenshots/dot-17/02-hoi-dap-gia-su-sang.png" width="120"> |
| 4. Bài ôn từ buổi học, thẻ ôn, quiz | <img src="screenshots/dot-12/may-ao/hs-07-bai-on-sang-sau.png" width="150"> <img src="screenshots/dot-12/may-ao/hs-10-the-on-sang-sau.png" width="150"> <img src="screenshots/dot-12/may-ao/hs-11-bai-on-quiz-sang-sau.png" width="150"> |
| 5–6. Hội thoại trợ giảng, học tập trung | <img src="screenshots/dot-12/may-ao/hs-15-tro-giang-hoi-thoai-sang-sau.png" width="150"> <img src="screenshots/dot-12/may-ao/hs-13-tap-trung-sang-sau.png" width="150"> |

## Sau buổi demo
`infra/scripts/demo-local.sh --down` (giữ dữ liệu) — không đụng tới bản cloud.
