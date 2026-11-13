# Sequence: IPN thanh toán (nguồn sự thật)

Mã nguồn: `Application/Payments/Callbacks/HandlePaymentIpnCommand.cs` (mã trả về `IpnResponse`). Quyết định: [ADR 0007](../adr/0007-thanh-toan-truoc-va-cong-gia-lap.md) (IPN là nguồn sự thật, return URL chỉ hiển thị), [ADR 0006](../adr/0006-vi-escrow-so-cai-ghi-so-kep.md).

```mermaid
sequenceDiagram
    autonumber
    participant VN as VNPay sandbox
    participant EP as Endpoint /api/payments/vnpay/ipn
    participant H as HandlePaymentIpnCommandHandler
    participant G as IPaymentGateway
    participant DB as PostgreSQL
    participant L as ILedgerService

    VN->>EP: GET ipn?vnp_...&vnp_SecureHash=...
    Note over EP: rate limit PaymentCallback theo IP
    EP->>H: Send HandlePaymentIpnCommand(tham số)
    H->>G: VerifyCallback(tham số)
    alt sai chữ ký
        H-->>VN: RspCode 97 Invalid signature
    else chữ ký đúng nhưng không phải kết quả giao dịch
        Note over H: sai tmnCode, thiếu tham số kết quả, hoặc có tham số của request
        H-->>VN: RspCode 97
    else callback hợp lệ
        H->>DB: BEGIN
        H->>DB: SELECT payment theo txnRef FOR UPDATE
        alt không có payment hoặc khác Provider
            H-->>VN: RspCode 01 Order not found
        else số tiền lệch
            H-->>VN: RspCode 04 invalid amount
        else payment không còn Pending
            H-->>VN: RspCode 02 Order already confirmed
        else giao dịch thất bại
            H->>DB: payment.MarkFailed, COMMIT
            H-->>VN: RspCode 00
        else giao dịch thành công
            H->>DB: payment.MarkSucceeded
            H->>H: booking.MarkPaid (nếu còn nhận tiền)
            H->>DB: SaveChanges payment và booking trước khi ghi sổ
            H->>L: PostAsync Deposit (vào Escrow) hoặc DepositToWallet (vào Available)
            L->>DB: journal cân bằng, khoá tài khoản theo thứ tự id
            H->>DB: COMMIT, thông báo cho gia sư sau commit
            H-->>VN: RspCode 00 Confirm Success
        end
    end
    Note over H,VN: lỗi bất ngờ trả RspCode 99, VNPay gọi lại nên xử lý phải idempotent
```

Return URL (`GET /api/payments/vnpay/return`) chỉ kiểm chữ ký rồi chuyển về trang kết quả của web; không ghi CSDL. Web và mobile poll `GET /api/payments/{txnRef}` để biết trạng thái thật. Cổng giả lập (`Payments:Provider=Simulated`) tự ký tham số rồi gọi cùng handler này.

Hợp đồng `GET /api/payments/{txnRef}` (`PaymentDto`): ngoài các trường cũ (`txnRef`, `bookingId`, `amount`, `provider`, `status`, `responseCode`, `createdAt`, `expiresAt`, `processedAt`) có thêm hai trường, thêm mới, tương thích ngược:
- `outcome`: `"BookingPaid"` (tiền vào escrow của lịch) hoặc `"CreditedToWallet"` (lịch đã hết hạn/huỷ/đã trả, tiền nạp vào ví `Available`); `null` khi `status` khác `Succeeded`. Suy ra từ journal `DepositToWallet` theo `payment_id`.
- `bookingStatus`: trạng thái hiện tại của lịch (`AwaitingPayment`, `Pending`, `Expired`, ...).
Client hiển thị theo `outcome`, không theo `status` kỹ thuật: `Succeeded` + `CreditedToWallet` nghĩa là "lịch đã hết hạn trước khi thanh toán xong, tiền đã được nạp vào ví".
