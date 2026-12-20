# Chương 5. Kết luận và hướng phát triển

## 5.1. Kết quả đạt được

Đồ án xây lại từ đầu nền tảng kết nối gia sư trực tuyến. Theo định hướng của giảng viên hướng dẫn, trọng tâm là **ứng dụng di động Flutter** và **trợ giảng AI chạy cục bộ trong lớp học**. Có thể tóm tắt kết quả theo năm nhóm.

**Về chức năng.**

- Toàn bộ chức năng nhóm *Must* trong `docs/YEU-CAU.md` đã chạy được: tài khoản ba vai trò, hồ sơ và tìm gia sư, đặt lịch đơn lẻ và định kỳ có chống trùng ở tầng CSDL, thanh toán VNPay sandbox và cổng giả lập, ví escrow ghi sổ kép, chat và thông báo thời gian thực, đánh giá, trang quản trị.
- Nhóm *Should* làm đủ: phòng học video và bảng trắng, bài tập có AI chấm sơ bộ, mã giảm giá, gamification.
- Nhóm *Could* có Quiz Battle và blog công khai.

**Về lớp học trực tuyến.** Ngoài video 1-1, hệ thống có:

- lớp nhóm 1 gia sư + tối đa 4 học viên (WebRTC mesh);
- đồng hồ giải lao đồng bộ cả lớp, reo chuông theo luồng báo thức;
- thả cảm xúc và thanh mức hiểu bài;
- lời giảng chép bằng Whisper ngay trong lúc dạy;
- nút "Em chưa hiểu": trợ giảng giải thích lại dựa trên chính lời gia sư vừa nói;
- kiểm tra nhanh do AI soạn từ lời giảng, tài liệu hoặc chữ trên bảng trắng, có bảng xếp hạng thời gian thực;
- tóm tắt và bài ôn tự động sau buổi học;
- lớp mở cho khách: người xem quét mã QR để vào lớp trên trình duyệt, không cần tài khoản, chơi kiểm tra nhanh kiểu Kahoot, gửi câu hỏi ẩn danh kiểu Slido, bình chọn nhanh; màn trình chiếu cho máy chiếu hiện mã QR, bảng xếp hạng hoặc kết quả bình chọn và câu hỏi nổi bật (Đợt 16–17);
- hoàn thiện giao diện: hướng dẫn lần đầu mở app, hiệu ứng mở khoá huy hiệu và chuỗi ngày học, ký hiệu toán trên bảng trắng, biểu đồ dòng tiền trang quản trị, hiệu ứng chuyển trang web (Đợt 17);
- video giới thiệu gần 11 phút quay tự động trên máy ảo, có lời đọc và phụ đề tiếng Việt, đủ 24/24 tính năng chính (Đợt 19, 21); chọn sẵn bài chụp ra "đã kiểm" nhanh nhất cho buổi bảo vệ (Đợt 20).

**Về trợ giảng AI cục bộ.**

- Hỏi đáp streaming ba chế độ.
- RAG trên pgvector, mọi ngưỡng chất lượng đều đạt với mô hình 7B: Recall@5 0,97, trích dẫn hợp lệ 1,00, không bịa nguồn 1,00, chống chèn lệnh 1,00.
- Gợi ý gia sư bằng embedding.
- Chụp bài tập kèm gợi ý từng bước. Đây là đóng góp đáng chú ý nhất: cơ chế **"máy tính kiểm, mô hình không tự tính"**. Mô hình chỉ lập phương trình và viết phép thế số; bộ giải C# giải và chấm. Trên 15 bài lời văn, không có trường hợp nào đáp án sai mà vẫn mang nhãn "đã kiểm", cả với 7B lẫn 3B (ADR 0024, 0025). Kiểm tra nhanh trong lớp áp cùng cách: máy kiểm từng câu mô hình soạn và tự tính Δ để đối chiếu đáp án. Câu lỗi của 3B giảm từ 14/54 xuống 0/57 (ADR 0029, Đợt 20).

**Về giao diện.** Nhận diện "Vở ô li" (ADR 0026) cho ứng dụng một bản sắc gần gũi với học sinh Việt Nam, có đủ chế độ sáng và tối, kiểm bằng 332 ảnh golden.

**Về chất lượng phần mềm.**

- Kiến trúc Clean Architecture, có 29 ADR ghi lại quyết định kiến trúc.
- 5381 test tự động và 350 ảnh golden ở lần chạy cuối Đợt 21: Unit 2247, Integration 1151, AiEval 49, mobile 1238, web 696. Thêm một kịch bản demo chạy tự động trên máy ảo bằng một lệnh, đi qua 12 bước; kịch bản này đã tìm ra 4 lỗi mà widget test bỏ sót.
- Rà soát bảo mật không còn lỗ hổng mức cao hoặc trung bình.
- API có p95 ≤ 38,4 ms.
- Toàn bộ chạy được bằng Docker Compose, không cần tài khoản đám mây.

## 5.2. Hạn chế

1. **Độ trễ AI.** TTFT với 7B là 4,6 s trên GPU 4 GB, chưa đạt mục tiêu < 3 s. Mô hình 3B nhanh hơn (1,8 s) nhưng không đạt ngưỡng RAG, và "Em chưa hiểu" chỉ đạt 0,78 (7B đạt 0,89).
2. **Độ chính xác giải bài ở chế độ nhanh.** Với 3B chỉ đúng 9–10/15. Nhãn "đã kiểm" vẫn luôn đúng, nhưng học viên nhận ít lời giải được kiểm hơn.
3. **Kiểm thử trên thiết bị thật còn ít.** Mới có một buổi thử (11/12), phát hiện 5 lỗi, đã sửa nhưng chưa thử lại trên máy thật. Đợt 13 bù một phần bằng kịch bản tự động và bản release chạy trên máy ảo x86_64; bản arm64 cho điện thoại mới được build, chưa chạy thử. Lớp (c) của tiêu chí offline, tắt Wi-Fi thật, chưa làm.
4. **Khả năng mở rộng.**
   - Lớp nhóm dùng mesh nên giới hạn 5 người.
   - Trạng thái kiểm tra nhanh, hỏi đáp ẩn danh, bình chọn, hàng đợi bài ôn và Quiz Battle nằm trong bộ nhớ, nên chỉ chạy đúng với một instance API. Lời mời khách đã lưu CSDL từ Đợt 17.
   - Hàng đợi sinh AI từ chối bớt khi nhiều người hỏi cùng lúc.
5. **Nhận dạng giọng nói.** Whisper large-v3-turbo với câu mồi theo môn đã giảm WER từ 58,8% xuống 7,1% trên 20 câu giọng thật, nhưng chậm (~15 s cho mỗi khúc 15 s trên GPU 4 GB) và chưa đo trên lời giảng toán thật. Bảng chuẩn hoá mới phủ môn Toán.
6. **Triển khai.**
   - Nhánh Đợt 1–20 chưa triển khai lên cloud; migration `AddFocusSessions`, `AddMessageClientId`, `AddGuestInvites` chưa áp lên Neon.
   - Bản cloud dùng Gemini (cờ tường minh) thay cho Ollama, vì chưa có Cloudflare Tunnel.
   - Chưa khai IPN VNPay ở merchant thật.
   - CI trên GitHub tạm dừng vì đã hết phút GitHub Actions của gói Free, có lại từ 1/1/2027; trong thời gian đó test chạy trên máy (mục 4.6).
7. **Nền tảng.** Chưa có bản iOS, vì không có máy Mac.

## 5.3. Hướng phát triển

1. **Phòng học SFU** (LiveKit hoặc mediasoup) để vượt 5 người và giảm tải upload cho máy học viên.
2. **Phần cứng và mô hình.**
   - Thử GPU 8 GB để chạy 7B trọn GPU. Kỳ vọng TTFT < 3 s; đây mới là dự đoán, cần đo.
   - Thử mô hình tiếng Việt chuyên biệt và Whisper `small`/`medium` khi có GPU mạnh hơn.
3. **Mở rộng bộ giải và chuẩn hoá thuật ngữ.** Thêm bất phương trình, hệ phương trình bậc cao, hình học toạ độ. Đưa bảng chuẩn hoá sang Vật lý và Hoá học.
4. **Trạng thái bền vững.** Đưa hàng đợi, tiến trình và trạng thái lớp vào CSDL hoặc Redis, kèm SignalR backplane, để chạy nhiều instance.
5. **Học thích ứng.** Dùng dữ liệu Leitner, kết quả kiểm tra nhanh và mức hiểu bài trong lớp để đề xuất bài ôn và lộ trình cá nhân.
6. **Hoàn tất triển khai.**
   - Cloudflare Tunnel cho Ollama.
   - IPN VNPay thật.
   - FCM và TURN thử trên thiết bị thật.
   - Phát hành APK qua GitHub Releases; bản tách ABI cho arm64 khoảng 20 MB (Đợt 13).
   - Thử nghiệm với nhóm học sinh thật để lấy phản hồi.
7. **iOS và đưa lên cửa hàng ứng dụng.** Cần máy Mac, tài khoản nhà phát triển và trang chính sách quyền riêng tư.

## 5.4. Lời kết

Đề tài cho thấy một mô hình ngôn ngữ cỡ nhỏ chạy trên máy tính cá nhân đã đủ để hỗ trợ có ích trong lớp học trực tuyến, với điều kiện thiết kế đúng chỗ:

- giới hạn ngữ cảnh vào chính lời giảng và tài liệu của buổi học;
- yêu cầu trích dẫn;
- để máy tính kiểm phần tính toán thay vì tin mô hình;
- trung thực với người học khi chưa kiểm được.

Dữ liệu học tập của học sinh ở lại trên máy chủ của lớp. Đây là điểm khác biệt chính so với cách dùng AI đám mây của phiên bản cũ.

> **[Nhóm bổ sung]** Lời cảm ơn, tên giảng viên hướng dẫn, thông tin nhóm, ngày hoàn thành.
