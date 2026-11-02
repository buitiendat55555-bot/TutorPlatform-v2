---
name: vnpay-payment
description: Tích hợp thanh toán VNPay sandbox và ví escrow cho TutorPlatform (tạo URL thanh toán, IPN, return URL, hoàn tiền, đối soát). Dùng khi làm tính năng thanh toán, ví, rút tiền.
---
# VNPay + ví escrow

- Cấu hình (user-secrets): `VnPay:TmnCode`, `VnPay:HashSecret`, `VnPay:BaseUrl=https://sandbox.vnpayment.vn/paymentv2/vpcpay.html`, `VnPay:ReturnUrl`, `VnPay:IpnUrl`.
- Tạo URL: sắp xếp tham số `vnp_*` theo khóa, ký `HMAC-SHA512(HashSecret, query)`, `vnp_Amount = số tiền VND × 100`, `vnp_TxnRef` = mã giao dịch duy nhất của hệ thống.
- **IPN là nguồn sự thật**, Return URL chỉ để hiển thị. IPN phải: xác minh chữ ký → tìm giao dịch → kiểm tra số tiền → idempotent (đã xử lý thì trả `00` / "Order already confirmed") → cập nhật trong 1 transaction → trả JSON `{RspCode, Message}` đúng tài liệu VNPay.
- Local dev: IPN cần URL công khai → dùng `ngrok`/`cloudflared` hoặc test IPN bằng integration test gọi endpoint với chữ ký tự tạo.
- Ví escrow: bảng `wallets`, `wallet_transactions` (bất biến, ghi sổ kép: mỗi giao dịch có bút toán đối ứng). Trạng thái tiền: `Held` khi học viên thanh toán → `Released` cho gia sư khi buổi học hoàn thành (hoặc tự động sau 24h không khiếu nại) → `Refunded` khi huỷ hợp lệ. Phí nền tảng cấu hình theo %.
- Cập nhật số dư dùng khóa lạc quan (`xmin` concurrency token của Npgsql) để chống trừ tiền hai lần.
- Mobile: mở URL thanh toán trong WebView, bắt redirect về ReturnUrl để đóng WebView và gọi API lấy trạng thái.
