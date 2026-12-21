# ADR 0022 — Ghi lời giảng bằng Whisper cục bộ, nút "Em chưa hiểu", tóm tắt buổi học tự động

- Trạng thái: Chấp nhận (chưa thử nghiệm trên điện thoại thật — xem "Rủi ro")
- Ngày: 2026-11-28
- Liên quan: ADR 0009 (phòng học P2P), 0012–0014 (AI cục bộ, RAG, phần cứng); kế hoạch `docs/plans/dot-2-loi-giang-whisper.md`

## Bối cảnh
Thầy hướng dẫn yêu cầu tính năng tương tác khác biệt, tập trung app Flutter và AI chạy cục bộ. Học viên thường ngại hỏi lại khi chưa hiểu; gia sư không biết lớp đang theo kịp hay không. Đã có Whisper.net (câu hỏi giọng nói ngắn), Qwen qua Ollama, RAG tài liệu buổi học và luồng sinh tóm tắt.

## Quyết định
1. **Âm thanh lấy ở điện thoại gia sư** bằng gói `record` (stream PCM 16-bit 16 kHz mono) chạy song song với cuộc gọi WebRTC, cắt khúc 15 giây, bọc WAV, tải REST `POST /api/classroom/sessions/{id}/lecture/chunks`. Lý do: PCM có sẵn ⇒ server không cần FFmpeg; tái dùng `WavHeader` và `ISpeechToText`. Máy không cho thu song song ⇒ app báo rõ và tắt ghi (phương án B/C trong kế hoạch để dành).
2. **Bật/tắt ghi qua hub** (`SetLectureRecording`, chỉ gia sư), trạng thái trong bộ nhớ phòng như đồng hồ giải lao; cả hai bên thấy dải "Đang ghi lời giảng". Mặc định tắt.
3. **Hàng đợi trong bộ nhớ** (`Channel`, ≤ 20 khúc, đầy ⇒ `503 ai.busy` để client gửi lại) + `LectureTranscriptionWorker` chép tuần tự. **Khác kế hoạch** (kế hoạch ghi bảng `lecture_chunks` bền): giữ âm thanh trong CSDL đi ngược nguyên tắc "không lưu âm thanh", và Whisper chỉ 1 luồng nên hàng đợi bền không đem lại thông lượng. Đổi lại: khởi động lại API mất các khúc chưa chép (≤ ~5 phút lời giảng).
4. **Chỉ lưu chữ** (`lecture_segments`: buổi, người nói, `started_at`/`ended_at` theo giờ server, `text` ≤ 4 000), xoá sau **30 ngày** bằng job nền. Mốc thời gian do server gán (lúc nhận − thời lượng khúc), không tin đồng hồ máy khách.
5. **"Em chưa hiểu" tái dùng hội thoại trợ giảng của buổi** (`SendAiMessage` + `lectureSessionId`): server kiểm hội thoại gắn đúng booking của buổi (chống IDOR), lấy lời giảng kết thúc trong 3 phút gần nhất (≤ 2 400 ký tự, giữ phần mới nhất), bọc thẻ `<loi_giang>` đã escape trong tin người dùng + luật `ai/prompts/lecture-explain.md`. Lịch sử chat chỉ lưu câu học viên gõ. Gia sư chỉ nhận tín hiệu "Chậm lại", không thấy nội dung.
6. **Tóm tắt tự động** tái dùng luồng "Tóm tắt buổi học": thêm nguồn "Lời giảng của gia sư (chép tự động)" lấy **mẫu đều** trên cả buổi (≤ 3 000 ký tự) thay vì map-reduce; job nền chạy khi phòng đã đóng (`endsAt + 30 phút`), tối đa 2 buổi/lượt, thông báo `LectureSummaryReady` cho học viên.

## Phương án đã loại / hoãn
- **Map-reduce tóm tắt (12 lượt map + 1 reduce)**: chất lượng tốt hơn với buổi dài nhưng tốn 6–8 phút GPU 4 GB và nhiều lượt hạn mức; hoãn tới khi có số đo thật (T0).
- **Phụ đề trực tiếp trên app**: server đã phát `LectureSegmentAdded`; chưa làm UI (trễ ~17–20 s, giá trị thấp so với "Em chưa hiểu").
- **Thu âm phía học viên / nhận diện người nói**: không cần cho mục tiêu; tăng rủi ro riêng tư.
- **Chạy Whisper trên Render**: 512 MB RAM không đủ; bản cloud giữ `AI:Speech:Enabled=false`.

## Rủi ro và việc cần kiểm
- **Thu song song với WebRTC trên Android chưa được kiểm trên máy thật (T0).** Nếu luồng thứ hai bị im lặng trên nhiều máy, chuyển sang phương án B (`MediaRecorder` của `flutter_webrtc` + giải mã phía server).
- Số đo độ trễ trong kế hoạch là **ước tính**; chưa đo Whisper base/small trên máy dev trong đợt này.
- Bộ eval `ai/eval/lecture.jsonl` (Đợt 3, 11 câu) đã có. Kết quả 2026-11-28 với prompt `lecture-explain` v2: **chưa đạt ngưỡng đủ ý 0,80 ở cả 3B và 7B (0,78 = 7/9)**; chống chèn lệnh trong lời giảng 1,00 ở cả hai. 7B trượt lec-03 (thiếu ý) và lec-empty (giải thích dù lời giảng trống); 3B trượt lec-01, lec-02 (bỏ trường hợp nghiệm kép/vô nghiệm). Không hạ ngưỡng. **2026-11-29:** prompt v3 (kiểm tra lời giảng trống trước, cấm tự nghĩ ra bài giảng; viết công thức đúng dạng gia sư nói; dùng lại thuật ngữ của gia sư) ⇒ **7B 0,89 đạt**, 3B 0,78 chưa đạt. Thử v4 (câu mẫu cố định) làm 3B tụt 0,67 nên giữ v3. Khuyến nghị: dùng 7B cho "Em chưa hiểu" khi máy đủ RAM.
- **LaTeX (Đợt 3)**: `system-tutor` v3 yêu cầu công thức trong `$...$`. App Flutter hiển thị bằng `flutter_math_fork`; **web chưa dựng LaTeX** nên người dùng web thấy nguyên ký hiệu `$x^2$`. Với 7B các chỉ số RAG cũ vẫn đạt (xem `ai/eval/README.md`).

## Hệ quả
- Thêm 1 bảng (`AddLectureSegments`), **chưa áp dụng lên Neon** (merge + deploy phải chạy migration bundle như ADR 0015).
- Hai luồng mới dùng chung tài nguyên AI với trợ giảng: Whisper (CPU) và Qwen; trên máy dev 4 GB VRAM nên dùng 3B cho "Em chưa hiểu".
