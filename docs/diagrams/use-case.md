# Sơ đồ use case

Mermaid không có loại sơ đồ use case riêng nên dùng `flowchart`: hình tròn bo là tác nhân, hình chữ nhật bo là use case, khung là ranh giới hệ thống. Tác nhân và chức năng lấy từ [YEU-CAU.md](../YEU-CAU.md); tên route lấy từ các nhóm endpoint trong `backend/src/TutorPlatform.Api/Endpoints/`.

## Tổng quan theo tác nhân

```mermaid
flowchart LR
    Khach(["Khách"])
    HV(["Học viên"])
    GS(["Gia sư"])
    QT(["Quản trị"])
    AI(["Trợ giảng AI<br/>Ollama cục bộ"])
    VNP(["VNPay sandbox"])

    subgraph HT["Hệ thống TutorPlatform"]
        direction TB
        subgraph CK["Công khai"]
            UC1("Xem trang chủ")
            UC2("Tìm và lọc gia sư")
            UC3("Xem hồ sơ, đánh giá, lịch bận")
            UC4("Đăng ký, đăng nhập, quên mật khẩu")
        end
        subgraph HOC["Học tập"]
            UC5("Đặt lịch đơn lẻ hoặc định kỳ")
            UC6("Thanh toán bằng cổng hoặc ví")
            UC7("Huỷ lịch, khiếu nại buổi học")
            UC8("Đánh giá sau buổi học")
            UC9("Chat 1-1 và nhận thông báo realtime")
            UC10("Vào phòng học: video và bảng trắng")
        end
        subgraph DAY["Giảng dạy"]
            UC11("Quản lý hồ sơ, môn dạy, bằng cấp")
            UC12("Khai báo lịch rảnh hằng tuần")
            UC13("Xác nhận hoặc từ chối lịch")
            UC14("Chốt buổi: hoàn thành hoặc vắng mặt")
            UC15("Xem ví và yêu cầu rút tiền")
        end
        subgraph QTR["Quản trị"]
            UC16("Duyệt hoặc từ chối hồ sơ gia sư")
            UC17("Quản lý người dùng: khoá, mở khoá")
            UC18("Xử lý khiếu nại: giải ngân hoặc hoàn tiền")
            UC19("Duyệt rút tiền")
            UC20("Đối soát và kiểm toàn vẹn sổ cái")
            UC21("Xem tổng quan trợ giảng AI")
        end
        subgraph TG["Trợ giảng AI"]
            UC22("Hỏi đáp streaming, chế độ Gợi ý, Giải thích, Trả lời")
            UC23("Tải tài liệu buổi học và hỏi theo RAG có trích dẫn")
            UC24("Sinh quiz, flashcard, tóm tắt, kế hoạch học tập")
            UC25("Gợi ý gia sư bằng mô tả tự nhiên")
            UC26("Hỏi bằng giọng nói - Whisper")
        end
    end

    Khach --- UC1
    Khach --- UC2
    Khach --- UC3
    Khach --- UC4

    HV --- UC2
    HV --- UC5
    HV --- UC6
    HV --- UC7
    HV --- UC8
    HV --- UC9
    HV --- UC10
    HV --- UC22
    HV --- UC23
    HV --- UC24
    HV --- UC25
    HV --- UC26

    GS --- UC11
    GS --- UC12
    GS --- UC13
    GS --- UC14
    GS --- UC15
    GS --- UC9
    GS --- UC10
    GS --- UC22
    GS --- UC23

    QT --- UC16
    QT --- UC17
    QT --- UC18
    QT --- UC19
    QT --- UC20
    QT --- UC21

    UC6 -. "IPN, return URL" .- VNP
    AI --- UC22
    AI --- UC23
    AI --- UC24
    AI --- UC25
    AI --- UC26
```

## Quan hệ include và extend của luồng chính

```mermaid
flowchart LR
    Dat("Đặt lịch") -->|include| Tra("Thanh toán")
    Tra -->|include| Escrow("Giữ tiền trong ví escrow")
    Xn("Gia sư xác nhận") -->|extend| Dat
    Huy("Huỷ lịch") -->|extend| Dat
    Hoan("Hoàn thành buổi học") -->|include| Gn("Giải ngân sau cửa sổ khiếu nại")
    Kn("Khiếu nại buổi học") -->|extend| Hoan
    Dg("Đánh giá") -->|extend| Hoan
    Rag("Hỏi theo tài liệu - RAG") -->|include| Tv("Truy xuất pgvector lọc theo quyền")
    Rag -->|include| Dc("Kiểm duyệt đầu vào và đầu ra")
```

Ghi chú phạm vi: đăng nhập Google có endpoint backend (`POST /api/auth/google`) nhưng web chưa có nút Google (xem [PROGRESS.md](../PROGRESS.md)); thông báo đẩy FCM chưa có (hiện dùng `NoOpPushSender`). Admin trên mobile chỉ có màn "dùng web".
