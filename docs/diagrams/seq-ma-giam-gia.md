# Sequence: mã giảm giá, thanh toán, giải ngân với sổ cái PromotionExpense

Mã nguồn: `Application/Coupons/ValidateCouponQuery.cs`, `Application/Bookings/Create/CreateBookingCommand.cs`, `Domain/Bookings/Booking.cs` (`ApplyCoupon`), `Application/Payouts/ReleaseDuePayoutsCommand.cs`. Quyết định và các phương án đã loại: [ADR 0016](../adr/0016-ngu-nghia-tien-cua-coupon.md); sổ cái: [ADR 0006](../adr/0006-vi-escrow-so-cai-ghi-so-kep.md).

Nguyên tắc: học viên trả `gross - discount`, gia sư nhận như không có mã, **nền tảng chịu phần giảm**. Học viên luôn trả tối thiểu 10.000 đồng; mỗi lịch một mã.

## 1. Kiểm mã và áp mã khi đặt lịch

```mermaid
sequenceDiagram
    autonumber
    actor HV as Học viên
    participant API as /api/coupons, /api/bookings
    participant V as ValidateCouponQuery
    participant H as CreateBookingCommandHandler
    participant D as Booking (Domain)
    participant DB as PostgreSQL

    HV->>API: POST /api/coupons/validate (code, tổng tiền)
    API->>V: Send ValidateCouponQuery
    V->>DB: đọc mã, kiểm bật, trong hạn, tiền tối thiểu, còn lượt
    V-->>HV: valid, discountAmount, finalAmount (không giữ lượt, 10 lần mỗi phút)
    Note over V,HV: mã không có, đã tắt, chưa tới hạn cùng trả coupon.not_found để chống dò mã

    HV->>API: POST /api/bookings (kèm couponCode)
    API->>H: Send CreateBookingCommand
    H->>DB: BEGIN, khoá lịch gia sư và học viên (advisory lock)
    H->>DB: SELECT coupons FOR NO KEY UPDATE (tuần tự hoá mọi lần giữ lượt của mã)
    H->>H: kiểm lại hiệu lực, per_user_limit, max_redemptions
    H->>D: Booking.ApplyCoupon, discount = min(tính theo gross, gross - 10.000)
    D-->>H: discount của lịch, phân bổ theo tỷ lệ cho từng buổi
    H->>DB: INSERT bookings, booking_sessions, coupon_redemptions, redeemed_count + 1
    H->>DB: COMMIT
    H-->>HV: 201, BookingDto có discountAmount, couponCode, payableAmount
```

## 2. Thanh toán và giải ngân từng buổi

```mermaid
sequenceDiagram
    autonumber
    actor HV as Học viên
    participant API as Thanh toán và IPN
    participant L as EscrowLedger
    participant J as Job giải ngân
    participant DB as PostgreSQL

    HV->>API: tạo thanh toán
    API->>DB: payments.amount = total - discount (số học viên thực trả)
    HV->>API: trả qua cổng, IPN thành công
    API->>L: Deposit, MarkPaid
    L->>DB: journal Deposit: GatewayClearing -(trả), Escrow học viên +(trả)
    Note over DB: Escrow giữ đúng amount - discount của từng buổi
    J->>DB: buổi hoàn thành và hết cửa sổ khiếu nại 24 giờ
    J->>L: Release buổi có mã
    L->>DB: một journal Release, tổng bằng 0
    Note over DB: Escrow học viên: -(amount - discount)<br/>Available gia sư: +(amount - phí)<br/>PlatformRevenue: +phí<br/>PromotionExpense: -discount
```

Lãi gộp thực của nền tảng là `PlatformRevenue + PromotionExpense`, có thể thấp hơn phí danh nghĩa. `GET /api/admin/finance/summary` có thêm `promotionsFunded`. Buổi không có mã: `discount = 0`, dòng PromotionExpense bị bỏ nên journal y hệt trước đây.

## 3. Huỷ, hết hạn, hoàn tiền và trả lượt mã

```mermaid
sequenceDiagram
    autonumber
    participant S as Hệ thống hoặc người dùng
    participant DB as PostgreSQL
    participant L as EscrowLedger

    alt lịch AwaitingPayment bị huỷ hoặc hết hạn giữ chỗ
        S->>DB: coupon_redemptions.released_at, redeemed_count - 1
        Note over DB: mã dùng lại được, bản ghi giữ làm dấu vết
    else lịch đã thanh toán bị từ chối, huỷ, hết hạn, hoặc admin chọn refund khiếu nại
        S->>L: Refund Escrow sang Available, đúng số học viên đã trả
        Note over L,DB: không hoàn phần giảm, không ghi PromotionExpense (nền tảng chưa chi gì), lượt mã vẫn tính đã dùng
    end
```

Kiểm toàn vẹn (`/api/admin/finance/integrity`) so Escrow với tổng `amount - discount_amount` các buổi đang giữ; mọi journal vẫn cân bằng nên các kiểm tra khác giữ nguyên. IPN đến muộn sau khi lịch hết hạn đưa tiền vào ví nhưng không khôi phục lượt mã. Chưa thử với VNPay sandbox thật.
