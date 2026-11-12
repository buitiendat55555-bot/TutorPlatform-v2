# Sequence: đặt lịch, thanh toán, xác nhận, học, giải ngân

Mã nguồn: `Application/Bookings/Create/CreateBookingCommand.cs`, `Application/Payments/Create/CreatePaymentCommand.cs`, `Application/Payments/Callbacks/HandlePaymentIpnCommand.cs`, `Domain/Bookings/Booking.cs`, `Application/Payouts/ReleaseDuePayoutsCommand.cs`. Quyết định: [ADR 0004](../adr/0004-chong-dat-trung-lich-bang-exclusion-constraint.md), [ADR 0006](../adr/0006-vi-escrow-so-cai-ghi-so-kep.md), [ADR 0007](../adr/0007-thanh-toan-truoc-va-cong-gia-lap.md).

## 1. Tạo lịch (giữ chỗ) và lấy URL thanh toán

```mermaid
sequenceDiagram
    autonumber
    actor HV as Học viên
    participant API as Endpoint /api/bookings
    participant H as CreateBookingCommandHandler
    participant D as Booking (Domain)
    participant DB as PostgreSQL

    HV->>API: POST /api/bookings (tutorId, subjectId, mode, startsAt, durationMinutes, weeks)
    API->>H: Send CreateBookingCommand (sau khi validator đạt)
    H->>H: chỉ gia sư công khai (đã duyệt, không bị khoá), sai thì 404
    H->>D: Booking.Create(...) sinh 1..12 buổi
    D-->>H: Booking trạng thái AwaitingPayment, hoặc DomainException
    H->>DB: BEGIN, advisory lock theo gia sư và học viên
    H->>DB: kiểm giới hạn lịch chờ và buổi trùng
    alt vượt giới hạn hoặc trùng giờ
        H-->>API: 409 booking.too_many_pending hoặc booking.slot_taken
    else hợp lệ
        H->>DB: INSERT bookings, booking_sessions
        Note over DB: exclusion constraint là chốt cuối chống trùng giờ
        H->>DB: COMMIT
        H-->>API: BookingDto
        API-->>HV: 201 Created, giữ chỗ 15 phút
    end
    HV->>API: POST /api/bookings/{id}/payments
    API->>DB: kiểm chủ lịch, còn AwaitingPayment, chưa hết hạn
    API->>DB: INSERT payments (Pending, txnRef) hoặc dùng lại bản còn hạn
    API-->>HV: paymentUrl, txnRef, expiresAt
```

## 2. Thanh toán, gia sư xác nhận, học, giải ngân

```mermaid
sequenceDiagram
    autonumber
    actor HV as Học viên
    participant GW as Cổng VNPay hoặc giả lập
    participant IPN as HandlePaymentIpnCommand
    participant L as Sổ cái
    actor GS as Gia sư
    participant B as Booking (Domain)
    participant Job as Job nền giải ngân
    actor AD as Quản trị

    HV->>GW: mở paymentUrl, thanh toán
    GW->>IPN: GET /api/payments/vnpay/ipn
    IPN->>IPN: kiểm chữ ký, đúng tmnCode, đủ tham số kết quả
    IPN->>IPN: khoá dòng payment, kiểm số tiền và trạng thái Pending
    IPN->>B: MarkPaid thành Pending, các buổi thành Held
    IPN->>L: Deposit: GatewayClearing giảm, Escrow của học viên tăng
    IPN-->>GW: RspCode 00
    Note over IPN,L: nếu lịch không còn nhận tiền thì ghi DepositToWallet vào ví Available

    GS->>B: POST /api/bookings/{id}/confirm
    B-->>GS: Confirmed (409 nếu hết hạn chờ)

    GS->>B: sau giờ kết thúc, POST .../sessions/{sid}/complete
    B-->>GS: buổi Completed, tiền ReleasePending, releaseAfter = +24 giờ

    alt học viên khiếu nại trong 24 giờ
        HV->>B: POST .../sessions/{sid}/dispute
        B-->>HV: buổi Disputed, dừng giải ngân
        AD->>L: resolve release hoặc refund
    else hết cửa sổ khiếu nại
        Job->>B: ReleaseSessionPayout
        Job->>L: Release: Escrow giảm, ví gia sư tăng, PlatformRevenue nhận phí
    end
```

Nhánh phụ cùng sổ cái: gia sư từ chối, huỷ hợp lệ, hết hạn chờ ⇒ `Refund` 100% về ví `Available` của học viên; gia sư bỏ quên buổi 48 giờ ⇒ hệ thống tự hoàn thành (`completedAutomatically`) rồi vẫn qua cửa sổ khiếu nại.
