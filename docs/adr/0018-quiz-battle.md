# ADR 0018 — Quiz Battle: trạng thái sống trong bộ nhớ, server điều khiển, kết quả ghi một lần

- Trạng thái: Chấp nhận
- Ngày: 2026-11-23
- Phạm vi: nhóm *Could* của YEU-CAU ("Quiz Battle realtime"); hợp đồng chi tiết ở `docs/realtime-contract.md` mục 4

## Bối cảnh
Hai học viên đấu trắc nghiệm 1–1 theo thời gian thực (mặc định 5 câu, 20 giây/câu). Cần chống gian lận cơ bản (không lộ đáp án trước, không nộp trễ/nộp hai lần), chịu được mất mạng giữa trận, cộng XP/huy hiệu đúng một lần, và không thêm hạ tầng (Render Free chạy một instance).

## Quyết định
1. **Server điều khiển trận bằng đồng hồ server.** `QuizBattleEngine` (singleton, `Application/QuizBattle`) phát `QuestionStarted` (không kèm đáp án đúng; có `deadline` UTC), nhận `SubmitAnswer(questionIndex, choice)` chỉ lần đầu và chỉ trước hạn, chấm điểm (đúng = 100 + thưởng tốc độ tuyến tính tới 50), đóng câu khi cả hai đã trả lời hoặc hết giờ, phát `QuestionResult` (đáp án đúng + giải thích) rồi câu kế. Mọi hẹn giờ dùng `TimeProvider` nên test tiến đồng hồ giả thay vì ngủ thật.
2. **Trạng thái sống chỉ ở bộ nhớ một instance** (như bảng trắng ADR 0009 và presence ADR 0008). Mỗi phòng một `SemaphoreSlim`: thao tác trên phòng tuần tự, sự kiện gửi trong khoá để đúng thứ tự, ảnh chụp trạng thái trả cho `JoinMatch` và việc thêm vào group SignalR cùng nằm trong khoá nên không hở sự kiện. Chạy nhiều instance cần sticky session hoặc backplane + chuyển trạng thái phòng sang nơi dùng chung (chưa làm).
3. **CSDL chỉ giữ vòng đời và kết quả cuối**, ghi một lần trong một giao dịch (`CompleteQuizBattleMatchCommand`): trận, điểm/hạng/người thắng, đáp án từng câu (đối soát), XP, huy hiệu. `MatchFinished` chỉ phát sau khi commit; lưu lỗi thì thử lại 3 lần rồi báo `ServerError` (không XP). Idempotent: trận đã kết thúc thì trả lại kết quả đã lưu.
4. **Vào phòng không cần khoá**: `quiz_battle_participants` unique `(match_id, seat)` — ghế 2 chiếm bằng INSERT, người thua cuộc đua nhận 409. Phòng riêng (mã 6 ký tự) và phòng ghép nhanh (`is_public`) tách nhau để mã riêng không bị ghép ngẫu nhiên.
5. **Mất kết nối**: hết kết nối > 30 giây giữa trận ⇒ xử thua (`Abandoned`/`OpponentDisconnected`), người còn lại thắng nhưng **không cộng XP và không vào bảng xếp hạng** (tránh farm bằng hai tài khoản cố tình ngắt). Nối lại trong hạn huỷ đếm và trả câu hỏi đang mở. Phòng chờ không bị xử thua. Trận mồ côi sau khi server khởi động lại được đóng lười (`ServerError`); phòng chờ/trận quá 15 phút hết hạn lười khi tạo/vào phòng.
6. **Chống lạm dụng**: chỉ `Student` (REST và hub); không tự đấu chính mình; tối đa 3 trận đang mở/người; hub giới hạn 20 thao tác/10 giây/người (dùng chung các phương thức, không nhân theo kết nối); người không phải người chơi nhận `match_not_found` như trận không tồn tại và không vào group.
7. **Ngân hàng câu hỏi**: bảng `quiz_battle_questions` (4 lựa chọn, đáp án 0–3, giải thích), seed ≥ 40 câu tiếng Việt idempotent theo nội dung (không ghi đè câu admin sửa), admin CRUD tối thiểu; ngừng dùng thay vì xoá vì đáp án các trận cũ trỏ về câu hỏi.

## Phương án đã loại
- **Lưu từng đáp án vào DB ngay khi nộp**: thêm ghi CSDL mỗi câu mà không cần; trận ngắn, kết quả cuối đủ cho đối soát.
- **Client tự chấm/đếm giờ**: dễ gian lận; server giữ đáp án đúng và đồng hồ.
- **Khoá cơ sở dữ liệu cho cuộc đua giành ghế**: unique `(match_id, seat)` đơn giản và đúng khi song song.
- **Cộng XP cho trận bị xử thua**: mở cửa cho farm XP bằng cách ngắt kết nối có chủ đích.

## Hệ quả
- Khởi động lại API giữa trận mất trận đó (đóng `Abandoned`, không XP) — chấp nhận được cho một trò chơi ngắn.
- Chạy nhiều instance cần sticky session/backplane; ghi chú trong hợp đồng realtime và erd.
- Client đếm ngược từ `deadline − serverTime`, không tin đồng hồ máy.
