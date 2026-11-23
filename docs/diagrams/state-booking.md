# Sơ đồ trạng thái: lịch đặt, buổi học, tiền buổi học

Nguồn: `Domain/Bookings/Booking.cs` (`MarkPaid`, `Confirm`, `Reject`, `Cancel`, `Expire`, `CompleteIfFinished`), `BookingStatus.cs`, `SessionStatus.cs`, `PayoutStatus.cs`.

## 1. Lịch đặt (`bookings.status`)

```mermaid
stateDiagram-v2
    [*] --> AwaitingPayment : Booking.Create, giữ chỗ 15 phút
    AwaitingPayment --> Pending : MarkPaid, IPN thành công
    AwaitingPayment --> Cancelled : học viên hoặc gia sư huỷ
    AwaitingPayment --> Expired : quá hạn thanh toán hoặc buổi đầu đã tới
    Pending --> Confirmed : gia sư Confirm
    Pending --> Rejected : gia sư Reject, hoàn 100%
    Pending --> Cancelled : huỷ, hoàn 100%
    Pending --> Expired : gia sư không phản hồi sau 48 giờ, hoặc buổi đầu đã tới
    Confirmed --> Cancelled : học viên huỷ khi còn đủ 24 giờ, gia sư huỷ có lý do
    Confirmed --> Completed : mọi buổi đã được chốt
    Rejected --> [*]
    Cancelled --> [*]
    Expired --> [*]
    Completed --> [*]
```

Lịch `Cancelled` vẫn giữ các buổi đã tới giờ mà chưa chốt ở trạng thái `Scheduled`, để gia sư còn đánh dấu hoàn thành hoặc vắng mặt được. Mốc 15 phút, 48 giờ, 24 giờ lấy từ `Payments:PaymentTimeoutMinutes`, `Booking:PendingTtlHours`, `Booking:FreeCancellationHours` (có thể đổi).

## 2. Buổi học (`booking_sessions.status`)

```mermaid
stateDiagram-v2
    [*] --> Scheduled : sinh cùng lịch, 1 đến 12 buổi
    Scheduled --> Completed : gia sư complete sau giờ kết thúc, hoặc hệ thống tự hoàn thành sau 48 giờ
    Scheduled --> NoShow : gia sư báo học viên vắng
    Scheduled --> Cancelled : buổi sắp tới bị huỷ cùng lịch
    Completed --> [*]
    NoShow --> [*]
    Cancelled --> [*]
```

## 3. Tiền của buổi học (`booking_sessions.payout_status`)

```mermaid
stateDiagram-v2
    [*] --> Unpaid : buổi mới tạo
    Unpaid --> Held : MarkPaid, tiền vào Escrow
    Held --> Refunded : từ chối, huỷ hợp lệ, hết hạn: hoàn 100% vào ví
    Held --> ReleasePending : buổi Completed hoặc NoShow, releaseAfter +24 giờ
    ReleasePending --> Released : job giải ngân, gia sư nhận trừ phí nền tảng
    ReleasePending --> Disputed : học viên khiếu nại trong cửa sổ 24 giờ
    Disputed --> Released : admin chọn release
    Disputed --> Refunded : admin chọn refund
    Released --> [*]
    Refunded --> [*]
```

Buổi bị huỷ khi chưa trả (`Unpaid`) giữ nguyên `Unpaid` vì không có tiền để hoàn. Quy tắc ghi sổ kép và các bút toán `Deposit`, `Refund`, `Release`: [ADR 0006](../adr/0006-vi-escrow-so-cai-ghi-so-kep.md). Khiếu nại có trạng thái riêng `Open`, `Released`, `Refunded` ở `session_disputes`.

## 4. Ảnh hưởng của mã giảm giá lên các trạng thái trên

Mã giảm giá **không thêm trạng thái** cho lịch, buổi hay tiền buổi học. Chỉ khác số tiền: `Held` giữ `amount - discount_amount`; `Refunded` hoàn đúng số học viên đã trả; `Released` ghi thêm dòng `PromotionExpense` ([seq-ma-giam-gia.md](seq-ma-giam-gia.md), [ADR 0016](../adr/0016-ngu-nghia-tien-cua-coupon.md)). Lượt dùng mã có vòng đời riêng: `redeemed_count` tăng khi tạo lịch, giảm (và `coupon_redemptions.released_at` được đặt) khi lịch `AwaitingPayment` bị huỷ hoặc hết hạn; lịch đã thanh toán giữ lượt.

## 5. Bài tập (`assignments.status`)

```mermaid
stateDiagram-v2
    [*] --> Open : gia sư giao bài
    Open --> Submitted : học viên nộp
    Submitted --> Submitted : nộp lại, hoặc gọi AI chấm sơ bộ (chỉ ghi ai_score)
    Submitted --> Graded : gia sư chấm điểm cuối
    Graded --> [*]
```

## 6. Trận Quiz Battle (`quiz_battle_matches.status`)

```mermaid
stateDiagram-v2
    [*] --> Waiting : tạo phòng riêng hoặc phòng ghép nhanh
    Waiting --> InProgress : đủ hai người và cả hai Ready
    Waiting --> Abandoned : quá 15 phút (Expired)
    InProgress --> Finished : hết các câu, lưu kết quả và XP
    InProgress --> Abandoned : một bên mất kết nối quá 30 giây, hoặc API khởi động lại giữa trận
    Finished --> [*]
    Abandoned --> [*]
```
