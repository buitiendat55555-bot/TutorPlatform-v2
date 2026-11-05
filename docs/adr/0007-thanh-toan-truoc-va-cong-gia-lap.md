# ADR 0007 — Trả trước khi gia sư xác nhận, IPN là nguồn sự thật, cổng giả lập cục bộ

- Trạng thái: Chấp nhận
- Ngày: 2026-11-05
- Giai đoạn: 3 (Thanh toán) — quyết định P1, P7, P8, P9 trong `docs/plans/phase-3.md`

## Bối cảnh
Cần tích hợp VNPay sandbox nhưng dự án phải chạy được bằng `docker compose up` khi không có tài khoản dịch vụ nào, và test phải kiểm được luồng IPN mà không gọi ra Internet. Ở giai đoạn 2, học viên đặt lịch mà chưa cam kết gì nên có thể chiếm lịch rảnh của gia sư hàng loạt.

## Quyết định
1. **Trả trước (P1).** Đặt lịch ⇒ `AwaitingPayment`, giữ chỗ `Payments:PaymentTimeoutMinutes` (15) phút; trả thành công ⇒ `Pending` (tiền vào escrow, `paid_at` là mốc tính hạn chờ gia sư) ⇒ gia sư `Confirm`/`Reject`. Hết giờ chưa trả ⇒ `Expired`, nhả chỗ. `Confirm` chỉ chạy từ `Pending`.
2. **IPN là nguồn sự thật (P7).** `GET /api/payments/vnpay/ipn` ẩn danh, làm đúng thứ tự trong tài liệu VNPay: kiểm chữ ký (`97`) → tìm `payments.txn_ref` (`01`) → kiểm số tiền (`04`) → đã xử lý chưa (`02`) → cập nhật trong **một** giao dịch, khoá dòng payment (`FOR NO KEY UPDATE`) để hai IPN song song cùng mã chạy tuần tự — chỉ ghi sổ một lần. Thành công ⇒ journal `Deposit` (GatewayClearing → Escrow học viên) và `Booking.MarkPaid`. IPN đến trễ khi lịch đã hết hạn/mất chỗ ⇒ payment vẫn `Succeeded`, tiền vào Available của học viên (journal `DepositToWallet`), lịch giữ `Expired` — không mất tiền. Lỗi bất ngờ ⇒ `99`, rollback để VNPay gọi lại. Luôn trả JSON `{RspCode, Message}`; không log chữ ký hay toàn bộ query.
3. **Return URL chỉ để hiển thị (P8).** `GET /api/payments/vnpay/return` kiểm chữ ký rồi chuyển hướng về `App:WebBaseUrl/payments/result?txnRef=&status=`, không ghi CSDL; trạng thái thật lấy qua `GET /api/payments/{txnRef}` (chỉ chủ giao dịch).
4. **Cổng giả lập (P9).** `IPaymentGateway` có hai bản cài: `VnPayGateway` và `SimulatedPaymentGateway`, chọn bằng `Payments:Provider` (bỏ trống ⇒ `Simulated` ở Development/Testing, `VnPay` ở nơi khác). Giả lập sinh URL tới `/api/payments/simulator` (chỉ Development/Testing trừ khi bật `Payments:Simulator:AllowInNonDevelopment`, xem cuối ADR): trang HTML (CSP `default-src 'none'`) kiểm chữ ký URL, có nút thành công/thất bại; khi bấm, nó tự ký bộ tham số kiểu VNPay bằng khoá giả lập rồi gọi **cùng handler IPN** và chuyển hướng như return URL. Luồng dữ liệu vì vậy giống hệt cổng thật.
5. **Cách ký VNPay (API 2.1.0).** `VnPaySigner`: lấy các tham số `vnp_*` có giá trị khác rỗng, bỏ `vnp_SecureHash`/`vnp_SecureHashType`; sắp xếp tên khoá theo **ordinal**; nối `UrlEncode(key)=UrlEncode(value)` bằng `&` với `WebUtility.UrlEncode` (UTF-8, dấu cách thành `+`) — chuỗi này đồng thời là query string gửi đi; chữ ký = HMAC-SHA512(HashSecret, chuỗi, UTF-8) dạng hex. Kiểm chữ ký bằng `CryptographicOperations.FixedTimeEquals`, không phân biệt hoa/thường hex. `vnp_Amount = số tiền × 100`; `vnp_TxnRef` = id payment 32 ký tự; `vnp_CreateDate`/`vnp_ExpireDate` theo giờ `Asia/Ho_Chi_Minh`, định dạng `yyyyMMddHHmmss`; `vnp_IpAddr` lấy từ request.
6. **Bí mật.** `VnPay:TmnCode`, `VnPay:HashSecret` chỉ đặt qua user-secrets hoặc biến môi trường; `appsettings.json` để trống; options được validate khi khởi động nếu Provider là `VnPay`. Test dùng khoá giả (`ApiFactory.TestVnPayHashSecret`) và tự ký IPN.

## Nguồn tài liệu
- Tài liệu tích hợp cổng thanh toán VNPay (API 2.1.0): https://sandbox.vnpayment.vn/apis/docs/thanh-toan-pay/pay.html — tham số, cách tạo chữ ký, bảng mã `RspCode` cho IPN, thứ tự kiểm tra.
- Thư viện mẫu .NET của VNPay (`VnPayLibrary` trong bộ code demo tải từ trang tài liệu trên) — đối chiếu cách sắp xếp khoá (`CompareOptions.Ordinal`) và encode giá trị bằng `WebUtility.UrlEncode`.
- Đăng ký merchant sandbox: https://sandbox.vnpayment.vn/devreg/
- `CryptographicOperations.FixedTimeEquals`, `HMACSHA512.HashData`: tài liệu .NET trên Microsoft Learn.

## Phương án đã loại
- **Gia sư xác nhận rồi mới trả**: giữ chỗ lâu mà không cam kết — đúng lỗ hổng chiếm lịch ở giai đoạn 2; trả trước + giữ chỗ ngắn chặn spam tốt hơn.
- **Tin return URL để cập nhật trạng thái**: người dùng đóng trình duyệt là mất kết quả, và return URL đi qua trình duyệt nên dễ bị phát lại.
- **Mock `IPaymentGateway` trong test, không có giả lập ở dev**: test không kiểm được chữ ký và handler IPN thật; dev không demo được khi chưa có tài khoản VNPay.
- **Endpoint "đánh dấu đã trả" chỉ cho dev**: đi vòng qua handler IPN nên luồng dev khác luồng thật.

## Hệ quả
- Không cần tài khoản ngoài để chạy, demo hay test; test IPN tự ký đạt tiêu chí "Test IPN giả lập (chữ ký tự tạo)".
- Thử sandbox thật cần URL công khai cho IPN (cloudflared/ngrok, xem README); thiếu IPN thì lịch không đổi trạng thái dù trang VNPay báo thành công.
- Khoá ký giả lập để trống sẽ sinh ngẫu nhiên mỗi lần chạy: URL giả lập cũ mất hiệu lực sau khi khởi động lại (chấp nhận).
- Backlog: API hoàn tiền `refund` và truy vấn `querydr` định kỳ của VNPay để đối soát giao dịch treo.

## Điều chỉnh sau review bảo mật (2026-11-05)
- **Chữ ký đúng chưa đủ.** URL thanh toán cũng được ký bằng cùng khoá, nên trước đây ai có `paymentUrl` có thể gửi lại query đó vào IPN (thiếu mã kết quả ⇒ bị coi là thất bại) để đánh dấu giao dịch `Failed`. Nay `VerifyCallback` trả `NotACallback` (IPN `97`, return `invalid`, không chạm CSDL) khi thiếu `vnp_ResponseCode`, `vnp_TransactionStatus`, `vnp_TransactionNo` hoặc `vnp_PayDate`, khi có khoá chỉ thuộc request (`vnp_Command`, `vnp_ReturnUrl`, `vnp_CreateDate`, `vnp_IpAddr`, `vnp_ExpireDate`, `vnp_Locale`, `vnp_CurrCode`, `vnp_OrderType`, `vnp_Version`), hoặc `vnp_TmnCode` khác cấu hình. Áp dụng cho cả cổng giả lập (trang giả lập đọc đơn bằng kiểm tra riêng cho request `vnp_Command=pay`). Thiếu `vnp_TxnRef`/`vnp_Amount` hợp lệ vẫn là `99`.
- **Đúng cổng.** IPN cho payment tạo qua cổng khác `Payments:Provider` hiện tại ⇒ `01`.
- **Cổng giả lập theo môi trường.** Chỉ ở Development/Testing; môi trường khác (kể cả demo công khai trên Render) phải bật rõ `Payments:Simulator:AllowInNonDevelopment=true` — khi đó API log cảnh báo lúc khởi động và admin không duyệt được rút tiền (409 `withdrawal.simulated_funds`). Chặn mọi lần duyệt chi thay vì lần vết nguồn tiền từng người dùng vì tiền trong sổ cái hoán đổi được (tiền giả lập của học viên trở thành tiền giải ngân của gia sư; seed demo cũng là tiền giả); từ chối/huỷ rút vẫn chạy để demo luồng.
- **Rate limit.** IPN, return URL và trang giả lập giới hạn theo IP (`RateLimiting:PaymentCallback`, mặc định 300/phút — rộng vì VNPay gọi lại); mở khiếu nại giới hạn theo người dùng (`RateLimiting:DisputeCreate`, 10/phút).
