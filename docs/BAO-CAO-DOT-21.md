# Báo cáo Đợt 21: sửa video giới thiệu

Ngày 2026-12-20, nhánh `feat/lop-hoc-tuong-tac`. Không đụng `main`, Deploy, Neon, Render, Cloudflare. Không đọc `C:\DoAn\keys`: mật khẩu admin/demo chỉ đi qua các script đọc `demo-local.env`, không in ra. Video không vào git. Máy ảo `-memory 2048`, không mở Android Studio.

## Tóm tắt

| # | Việc | Kết quả |
|---|---|---|
| 1 | Phụ đề hiện 2 lớp chồng nhau | ☑ Nguyên nhân: trình phát tự nạp tệp `.srt` **cùng tên** cạnh mp4, chồng lên phụ đề đã đốt vào hình. Nay chỉ còn **một lớp đốt vào hình**; mp4 không có luồng phụ đề (`-sn`); `.srt` đổi tên và để riêng ở `phu-de-rieng\GiaSuViet-loi-doc.srt` |
| 2 | Giọng đọc thử | ☑ 10 tệp ở `C:\DoAn\video-gioi-thieu\giong-thu\` (edge-tts HoaiMy/NamMinh × 2–3 thông số, Piper × 3, viXTTS × 2) + `DOC-TRUOC.md` ghi giấy phép. **Video chưa đổi giọng**, chờ chọn |
| 3 | Bỏ tô vàng che nút | ☑ Chấm chạm + gợn sóng đúng chỗ chạm, viền mảnh bo góc không tô nền, phóng nhẹ 115% vào vùng đang nói rồi trả lại |
| 4 | Đối chiếu tính năng | ☑ `docs/video/DOI-CHIEU.md` (24 mục). Quay thêm 03b (Chậm lại, Giơ tay, ký hiệu toán), 09b (web quản trị); quay lại 04 (quiz không cụt). **Cảnh 08 chưa quay lại được** (mục 4.3) |
| 5 | Dựng lại + soát | ☑ `GiaSuViet-gioi-thieu.mp4` **10,75 phút** (645 s, 28,8 MB) + bản không lời, giọng cũ. Soát 130 khung (mỗi 5 s): một lớp phụ đề, không che nút, không lộ bí mật. Khi soát tìm và sửa 3 lỗi của bộ dựng (mục 5) |

Có sửa backend (gốc lỗi câu quiz cụt, mục 4.2; commit `2644561`). Không có migration mới.

## 1. Phụ đề một lớp

- File mp4 Đợt 19 vốn **không** có luồng phụ đề. Hai lớp là do trình phát (VLC, Phim & TV) tự nạp `GiaSuViet-gioi-thieu.srt` nằm cạnh, chồng lên chữ đã đốt vào hình, lệch nhau vì bản đốt chia dòng khác.
- `edit.mjs`:
  - khi ghép chỉ lấy `-map 0:v -map 0:a -sn`;
  - xoá `.srt` cùng tên cũ;
  - ghi `.srt` sang `phu-de-rieng\GiaSuViet-loi-doc.srt`, khác tên nên trình phát không tự nạp.
- Kiểu phụ đề đốt vào hình: một kiểu duy nhất, chữ 31 px, nền `rgba(20,32,27,.72)`, **tối đa 2 dòng**. Câu dài hơn được chia ở dấu chấm/phẩy và chia thời gian theo số ký tự.
- Phụ đề nằm ở dải dưới, **dưới khung điện thoại**: hạ chiều cao điện thoại 800 → 760 px để hai dòng không chạm khung. Thẻ chú thích vàng chuyển sang cột phải cạnh điện thoại.

## 2. Giọng đọc thử

Xem `C:\DoAn\video-gioi-thieu\giong-thu\DOC-TRUOC.md`. Tóm tắt:

- **edge-tts** (dịch vụ Microsoft, cần Internet):
  - HoaiMy thường; HoaiMy +8% / −3 Hz;
  - NamMinh thường; NamMinh +6% (giọng video hiện tại); NamMinh +3% / +4 Hz.
- **Piper** (mã nguồn mở MIT, chạy CPU trên máy, ~2 s/đoạn): `vais1000-medium` (dữ liệu CC BY 4.0, nên chọn nếu muốn mở), `25hours-low` (giấy phép dữ liệu chưa rõ, không nên dùng), `vivos-x_low` (CC BY-NC-SA).
- **viXTTS** (`capleaf/viXTTS`, Coqui Public Model License, chỉ phi thương mại): giọng nam và nữ mẫu, CPU trong Docker (~55 s/đoạn) vì Smart App Control chặn DLL torch trên Windows; phải vá bước tiền xử lý tiếng Việt.
- F5-TTS: không thử (hết 45 phút).
- Claude không nghe được tệp; chỉ kiểm độ dài 20–30 s. Cần người nghe chọn.

## 3. Hiệu ứng chỉ chỗ

Trong `tools/video/edit.mjs`, thay `drawbox` tô vàng bằng:

- **Chấm chạm + gợn sóng**: chuỗi 24 ảnh PNG (Playwright vẽ), chấm tím `#5B3FC4` và vòng loang, đặt đúng toạ độ chạm.
- **Viền mảnh**: viền 3 px bo góc 14 px, quầng trắng mỏng cho dễ thấy trên nền tối, **không tô nền**.
- **Phóng nhẹ**:
  - `zoompan` theo từng khung, phóng 1,15 lần (biến `VIDEO_ZOOM`) vào vùng đang nói, chuyển mượt 0,45 s rồi trả về;
  - hai vùng gần nhau thì lia thay vì thu ra rồi phóng vào;
  - chỉ phóng **bên trong màn hình của máy chứa vùng đó**; viền máy, nền, logo, tiêu đề, chú thích và phụ đề đứng yên (mục 5.1).

## 4. Đối chiếu tính năng và quay bổ sung

Bảng đầy đủ: `docs/video/DOI-CHIEU.md`.

### 4.1. Cảnh mới

- **03b Chậm lại · Giơ tay · ký hiệu toán** (6/6 nhịp): học viên bấm Chậm lại → gia sư thấy "chậm lại (5 phút…)"; Giơ tay → gia sư thấy "đang giơ tay"; gia sư chèn Δ, ≥ từ bảng ký hiệu, viết "Δ ≥ 0 thì có nghiệm", học viên thấy bảng trắng.
- **09b Web quản trị** (3/3 nhịp, Playwright 1600×900): tổng quan + dòng tiền 30 ngày, duyệt gia sư, tài chính.
  - Đăng nhập làm riêng ngoài khung quay (`tools/video/admin-login.mjs`), lưu phiên vào thư mục tạm rồi xoá sau khi quay. Video không có màn đăng nhập.
  - Image web demo được build trỏ API `:5080` (API dev). Lúc quay, bộ quay chuyển hướng yêu cầu sang `:5081` (`VIDEO_API_REWRITE`), không build lại image.
  - Refresh token xoay vòng: bộ quay lưu lại phiên sau mỗi lần quay, và dừng ngay nếu trang rơi về `/dang-nhap` (lần quay thử đầu rơi vào màn đăng nhập trống: đã xoá, không có bí mật).

### 4.2. Cảnh 04: quiz không còn câu cụt

- Lần quay lại đầu (3B, sau Đợt 20) vẫn ra câu **"…x² + 2x + 1 = 0 có nghiệm khi Δ ≥ không?"**.
- **Gốc lỗi**: Whisper chép "lớn hơn hoặc bằng không" thành "Δ ≥ không"; model chép nguyên vào câu hỏi. Bộ kiểm Đợt 20 không bắt vì câu có dấu "?".
- Sửa (có test):
  - `MathTerms`: "≥/≤/</>/= không" → "… 0" khi chuẩn hoá lời giảng (gốc lỗi);
  - `QuizQuality.IsTruncated`: dấu so sánh theo sau là "không/thì/khi/và/hoặc/hay" là câu cụt;
  - `QuizQuality.FixDanglingComparison` (sửa nhẹ trong `StudyRepair.Quiz`): "khi Δ ≥ không?" → "khi nào?" khi các lựa chọn đều là điều kiện so sánh;
  - thêm ca thật `lq-whisper-dot21` vào `ai/eval/live-quiz.jsonl`.
- Eval 3B (nhiệt độ 0,3):

| Lần đo | Đạt | Câu lỗi |
|---|---|---|
| Bản Đợt 20 (HEAD), 12 lần | 9/12 | — (lỗi đều ở ca `lq-video-dot19`) |
| Thêm bộ kiểm, 12 lần | 7/12 | 0/21 |
| Thêm sửa nhẹ, 12 lần | 11/12 | 0/33 |
| Thêm MathTerms + ca thứ 4, 16 lần | 9/16 | 0/27 |

  Không hồi quy. 3B vẫn hỏng 25–35% số lần soạn (lỗi cũ: thiếu đáp án đúng, "= ?"); con số 19/20 của Đợt 20 là lạc quan. Có lần câu đạt bộ kiểm nhưng lựa chọn kém (1/0/−1/2).
- Bộ quay thêm macro `waitQuiz`: nếu app gia sư báo lỗi soạn thì bấm "Thử lại" (tối đa 4 lần) và ghi log.
- **Bản dùng trong video quay bằng 7B mặc định** (stack không `--fast-quiz`): soạn đạt lần đầu, 64 s (được tua, ghi thời gian thật). Câu hỏi: "Phương trình x² − 6x + 9 = 0 có nghiệm khi nào?", 4 lựa chọn đủ ý. Bản 3B quay trước đó (câu kèm lời giải trong đề) cất ở `out/bak-04-3b/`, không dùng.

### 4.3. Cảnh 08: chưa quay lại

- Lần quay lại đầu dừng ở nhịp 2/11 vì máy tắt giữa chừng.
- Sau khi máy bật lại, **ổ D: không còn** (chỉ còn SSD 256 GB). Ổ D: chứa model Ollama (`OLLAMA_MODELS=D:\ollama\models`) và máy ảo GiaSuViet (`D:\Android\avd`), nên không chạy được AI hay máy ảo.
- Video dùng lại **bản quay cảnh 08 của Đợt 19** (ảnh phương trình bậc hai, 7B, nhãn "Máy chưa chắc"; lời đọc giữ câu cũ). Mục "đã kiểm" trong bảng đối chiếu **vẫn thiếu**.
- Làm tiếp khi cắm lại ổ D: `demo-local.sh --reset --fast-review --fast-hints --short-focus --whisper-volume --no-build`, bật máy ảo, đăng nhập, đổi câu đọc cảnh 08 sang "bài toán hình chữ nhật lớp 8", `node tools/video/tts.mjs`, `node tools/video/ctl.mjs scene 08-tro-giang-ai`, `node tools/video/edit.mjs 08-tro-giang-ai`.

## 5. Dựng lại và soát

Tệp ở `C:\DoAn\video-gioi-thieu\`:
- `GiaSuViet-gioi-thieu.mp4`: 1920×1080, **chỉ 2 luồng** (h264 + aac, không có luồng phụ đề), 645,5 s = **10,75 phút**;
- `GiaSuViet-khong-tieng.mp4`;
- `phu-de-rieng\GiaSuViet-loi-doc.srt`.

| Cảnh | Dài (s) | Cảnh | Dài (s) |
|---|---|---|---|
| 00 Mở đầu | 40,4 | 06 Lớp nhóm | 31,5 |
| 01 Giao diện | 37,3 | 07 Khách QR | 79,9 |
| 02 Tìm → đặt → thanh toán | 86,4 | 08 Trợ giảng AI | 57,1 |
| 03 Phòng học 1-1 | 66,0 | 09 Tập trung, thẻ ôn | 35,9 |
| 03b Chậm lại, Giơ tay, ký hiệu | 26,8 | 09b Quản trị web | 16,6 |
| 04 Lời giảng, quiz | 87,3 | 10 Kiểm thử | 23,6 |
| 05 Bài ôn | 43,6 | 11 Kết | 12,5 |

### 5.1. Lỗi tìm được khi soát và đã sửa

1. **Phóng cả khung hình** (bản dựng đầu): logo, tiêu đề, số bước bị phóng lệch ra mép; đáy khung máy tràn xuống dải phụ đề. Thử phóng cả dải nội dung thì nền giấy kẻ ô lệch thành vệt ở mép dải. **Cách sửa cuối:** chỉ phóng **bên trong màn hình của máy đang được nói tới**, như kính lúp; viền máy, nền, tiêu đề và phụ đề đứng yên.
2. **Chấm chạm đặc che chữ trên nút** ("Tìm ● sư"): đổi thành chấm 22 px nửa trong suốt, vẫn đọc được chữ.
3. **Khung hỏng còn lọt** (sọc ngang mảnh trên máy gia sư, ví dụ 3:46).
   - Bộ lọc cũ cần ≥ 40 lần chuyển đen/không đen. Đã đo mọi bản quay máy gia sư: mọi khung có 12–39 lần chuyển đều là khung hỏng (xem tận mắt 12 khung ở 5 cảnh). Hạ ngưỡng xuống 12 lần chuyển và 8 hàng đen tuyền.
   - Cũng ở bộ lọc này: biểu thức `select` quá dài (cảnh 04 bỏ 640 khung) làm ffmpeg lỗi "Cannot allocate memory". Đã chia thành nhiều `select` nối nhau, đánh số khung vào `pts` và trả lại thời gian gốc, nên tiếng vẫn khớp (290,57 s trước và sau).
   - Số khung bỏ: 03-B 265, 03b-B 106, 04-B 640, 06-B 135, 07-B 341.
4. **Công cụ soát bỏ sót** 9:20–10:05 (cảnh 09, 09b): `review.mjs` dùng `fps=1/5,tile` một lượt nên tờ cuối mất ô. Nay trích từng khung bằng tua chính xác: 130 khung, 9 tờ.

### 5.2. Kết quả soát (130 khung, mỗi 5 s)
- **Phụ đề:**
  - một lớp, tối đa 2 dòng, luôn dưới khung máy;
  - trình phát không còn tự nạp `.srt` vì đã đổi tên.
- **Không che:**
  - không còn ô vàng;
  - chấm chạm và viền chỉ hiện quanh chỗ chạm/vùng nói;
  - thẻ chú thích vàng nằm ở cột bên cạnh máy.
- **Không lộ bí mật:**
  - không có màn đăng nhập (cả web quản trị);
  - khoá máy chiếu ở cảnh 07 luôn bị làm mờ, kể cả lúc phóng, vì làm mờ trước bước phóng;
  - trang quản trị chỉ có số liệu demo.
- **Quiz cảnh 04:** câu đủ ý ("…có nghiệm khi nào?").
- **Chỗ chưa đẹp, giữ nguyên:**
  - cảnh 07 bố cục 3 máy: nhãn "Gia sư · cô Nguyễn Thị Lan" nằm sát dưới logo;
  - khi phóng, mép nội dung bị cắt theo khung màn máy (chủ ý).

## 6. Test

- **Backend** (Docker, `backend/scripts/test-in-docker.sh`, toàn bộ trừ `Category=AI`):
  - Unit **2247/2247**;
  - Integration **1151/1151**;
  - AiEval **49/49**;
  - 0 lỗi.
- **Mobile, web:** không sửa nên không chạy lại (Đợt 20: 1235, 694).
- **Eval quiz 3B** (cần Ollama): số liệu ở mục 4.2. Không chạy lại sau khi mất ổ D:.
- **Công cụ video** (`tools/video/`, không có test tự động): kiểm bằng dựng thật và soát ảnh, như trên.

## 7. Còn lại

- Chọn giọng đọc (mục 2). Video chưa đổi giọng.
- Quay lại cảnh 08 với bài hình chữ nhật khi có ổ D: (mục 4.3).
- Chưa thử trên điện thoại thật.
