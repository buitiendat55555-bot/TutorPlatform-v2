# Chương 5. Kết luận và kiến nghị

## 5.1. Kết luận

Đồ án đã xây lại từ đầu nền tảng kết nối gia sư trực tuyến, trọng tâm là **ứng dụng di động Flutter** và **trợ giảng AI chạy cục bộ trong lớp học** theo định hướng của giảng viên hướng dẫn. Toàn bộ chức năng nhóm *Must* trong yêu cầu đã chạy được (tài khoản ba vai trò, tìm và đặt gia sư có chống trùng ở tầng CSDL, thanh toán VNPay sandbox với ví escrow ghi sổ kép, chat và thông báo thời gian thực, đánh giá, quản trị); nhóm *Should* làm đủ và nhóm *Could* có Quiz Battle, blog công khai.

Lớp học trực tuyến có video 1-1 và lớp nhóm tối đa 5 người (WebRTC mesh), đồng hồ giải lao đồng bộ, thả cảm xúc và mức hiểu bài, lời giảng chép bằng Whisper, nút "Em chưa hiểu", kiểm tra nhanh do AI soạn có xếp hạng thời gian thực, tóm tắt và bài ôn tự động, cùng lớp mở cho khách bằng mã QR với hỏi đáp ẩn danh, bình chọn và màn trình chiếu (Đợt 16–17) và cảnh báo học viên treo máy theo yêu cầu của giảng viên. Giao diện "Vở ô li" có đủ chế độ sáng và tối, kiểm bằng 350 ảnh golden; video giới thiệu gần 11 phút thể hiện đủ 24/24 tính năng chính.

Đóng góp đáng chú ý nhất là cơ chế **"máy tính kiểm, mô hình không tự tính"**: mô hình chỉ lập phương trình và viết phép thế số, bộ giải C# giải và chấm. Trên 15 bài lời văn, không có trường hợp nào đáp án sai mà vẫn mang nhãn "đã kiểm", cả với 7B lẫn 3B (ADR 0024, 0025); áp cùng cách cho kiểm tra nhanh, câu lỗi của 3B giảm từ 14/54 xuống 0/57 (ADR 0029). RAG trên pgvector đạt mọi ngưỡng với mô hình 7B (Recall@5 0,97; trích dẫn hợp lệ 1,00; không bịa nguồn 1,00; chống chèn lệnh 1,00).

Về chất lượng phần mềm: kiến trúc Clean Architecture với 30 ADR; 5381 test tự động ở lần chạy cuối Đợt 21 (Unit 2247, Integration 1151, AiEval 49, mobile 1238, web 696) cộng kịch bản demo tự động 12 bước trên máy ảo; rà soát bảo mật không còn lỗ hổng mức cao hoặc trung bình; API có p95 ≤ 38,4 ms; toàn bộ chạy được bằng Docker Compose, không cần tài khoản đám mây. Kết quả cho thấy một mô hình ngôn ngữ cỡ nhỏ chạy trên máy cá nhân đủ để hỗ trợ có ích trong lớp học, nếu giới hạn ngữ cảnh vào lời giảng và tài liệu của buổi học, yêu cầu trích dẫn, để máy tính kiểm phần tính toán và trung thực khi chưa kiểm được; dữ liệu học tập ở lại trên máy chủ của lớp.

## 5.2. Hạn chế

1. **Độ trễ và độ chính xác AI.** TTFT với 7B là 4,6 s trên GPU 4 GB, chưa đạt mục tiêu < 3 s. Mô hình 3B nhanh hơn (1,8 s) nhưng không đạt ngưỡng RAG, "Em chưa hiểu" chỉ đạt 0,78 (7B: 0,89) và gợi ý bài lời văn chỉ đúng 9–10/15, dù nhãn "đã kiểm" vẫn luôn đúng.
2. **Thiết bị thật.** Mới thử một buổi trên điện thoại thật (11/12, 5 lỗi đã sửa), chưa thử lại; chưa tắt Wi-Fi thật để kiểm chế độ offline; cảnh báo treo máy chưa thử bằng camera của điện thoại thật.
3. **Mở rộng.** Lớp nhóm mesh giới hạn 5 người; trạng thái kiểm tra nhanh, hỏi đáp, bình chọn, hàng đợi bài ôn nằm trong bộ nhớ nên chỉ đúng với một instance API.
4. **Nhận dạng giọng nói.** Whisper large-v3-turbo giảm WER từ 58,8% xuống 7,1% trên 20 câu giọng thật nhưng mất ~15 s cho mỗi khúc 15 s, chưa đo trên lời giảng toán thật.
5. **Triển khai.** Bản cloud đã cập nhật tới Đợt 21 nhưng chưa có cảnh báo treo máy; bản này dùng Gemini qua cờ tường minh vì chưa có Cloudflare Tunnel; chưa khai IPN VNPay thật; GitHub Actions hết phút miễn phí tới 1/1/2027 (mục 4.6); chưa có bản iOS.

## 5.3. Kiến nghị và hướng phát triển

1. Chuyển lớp nhóm sang SFU (LiveKit hoặc mediasoup) để vượt 5 người; đưa trạng thái lớp vào CSDL hoặc Redis kèm SignalR backplane để chạy nhiều instance.
2. Thử GPU 8 GB để chạy trọn 7B (kỳ vọng TTFT < 3 s, cần đo), mô hình tiếng Việt chuyên biệt; mở rộng bộ giải sang bất phương trình, hệ phương trình, hình học toạ độ và bảng chuẩn hoá thuật ngữ sang Vật lý, Hoá học.
3. Học thích ứng: dùng dữ liệu Leitner, kết quả kiểm tra nhanh và mức hiểu bài để đề xuất lộ trình ôn tập cá nhân.
4. Hoàn tất triển khai (Cloudflare Tunnel cho Ollama, IPN VNPay thật, Firebase Cloud Messaging (FCM), TURN, phát hành APK arm64 khoảng 20 MB) và thử nghiệm với nhóm học sinh thật; khi có máy Mac thì làm bản iOS.
