# ADR 0006 — Ví escrow bằng sổ cái ghi sổ kép

- Trạng thái: Chấp nhận
- Ngày: 2026-11-05
- Giai đoạn: 3 (Thanh toán) — quyết định P2, P3, P5, P6, P12 trong `docs/plans/phase-3.md`

## Bối cảnh
Tiêu chí xong giai đoạn 3 là "số dư ví đúng trong mọi kịch bản": tiền học viên trả phải được giữ (escrow) tới khi buổi học hoàn thành, rồi giải ngân cho gia sư sau phí nền tảng, hoặc hoàn lại khi huỷ hợp lệ, và người dùng rút được về ngân hàng. Nhiều thao tác chạy song song (IPN VNPay gọi lại, job giải ngân, gia sư huỷ, admin chốt khiếu nại). Chỉ một cột `balance` trên bảng ví thì khi lệch không biết lệch từ đâu và không có gì để đối chiếu.

## Quyết định
1. **Ghi sổ kép (P2).** Bảng `ledger_accounts`: mỗi người dùng có tối đa ba tài khoản `Available`, `Escrow`, `WithdrawalHold` (unique `(owner_user_id, type)`); hệ thống có `PlatformRevenue`, `GatewayClearing` (đối ứng tiền vào từ cổng, mang số âm) và `PayoutClearing` (tiền đã chuyển ra ngân hàng). Mỗi biến động là một `ledger_journals` gồm ≥ 2 `ledger_entries` bất biến, tổng bằng 0, mỗi bút toán lưu `balance_after`. "Ví" chỉ là view logic của ba tài khoản người dùng. `Journal.Create` (Domain) từ chối journal không cân bằng, tiền lẻ, trùng tài khoản hoặc làm tài khoản người dùng âm **trước** khi đổi số dư.
2. **Giữ tiền theo từng buổi (P3).** Mỗi `booking_sessions` có `payout_status` (`Unpaid → Held → ReleasePending → Released`, hoặc `Refunded`/`Disputed`) và `release_after`. Thanh toán thành công ⇒ mọi buổi `Held`; buổi hoàn thành/vắng mặt ⇒ `ReleasePending`, `release_after = now + Payments:DisputeWindowHours`. Job `ReleaseDuePayoutsCommand` (chạy trong `BookingMaintenanceWorker`) ghi journal `Release`: Escrow học viên −amount, Available gia sư +(amount − phí), PlatformRevenue +phí. Lịch định kỳ vì vậy giải ngân và hoàn tiền được từng phần.
3. **Hoàn tiền vào ví nội bộ (P5).** Từ chối, lịch chờ hết hạn, học viên huỷ hợp lệ (≥ 24 giờ), gia sư huỷ ⇒ journal `Refund` Escrow → Available của học viên cho các buổi còn `Held`. Không gọi API hoàn tiền của VNPay.
4. **Trả bằng ví chỉ ghi journal (P6).** `POST /api/bookings/{id}/pay-with-wallet` chuyển Available → Escrow bằng journal `WalletPayment` (tham chiếu booking) trong cùng giao dịch với `Booking.MarkPaid`, **không** tạo dòng `payments`. Bảng `payments` là nhật ký giao dịch với cổng bên ngoài (`txn_ref` gửi VNPay, mã phản hồi, tham số gốc để đối soát); thanh toán bằng ví là chuyển khoản nội bộ, không có gì để đối soát với bên thứ ba, nên nguồn sự thật duy nhất là sổ cái. Nhờ đó kiểm tra toàn vẹn "payment `Succeeded` ⇔ có journal nạp tiền" và báo cáo "tiền vào qua cổng" không bị lẫn tiền nội bộ; báo cáo tổng hợp đọc riêng tổng journal `WalletPayment`.
5. **Đồng thời (P12).** Mọi thao tác tiền chạy trong `IUnitOfWork.ExecuteInTransactionAsync`. `ILedgerService.PostAsync` khoá các tài khoản liên quan theo **thứ tự id cố định** (`ORDER BY id FOR NO KEY UPDATE`) nên hai giao dịch không bao giờ chờ vòng; số dư đọc sau khi khoá. `xmin` trên `ledger_accounts` là chốt cuối, và CHECK `ck_ledger_accounts_user_balance_non_negative` chặn số âm ở CSDL. Mọi luồng gọi `SaveChangesAsync` (UPDATE booking/payment kiểm `xmin`, khoá dòng) **trước** `ILedgerService.PostAsync` — kể cả trả bằng ví và IPN (sửa sau review) — nên thứ tự khoá luôn là payment/rút tiền → booking → tài khoản, không có vòng chờ; thao tác song song trên cùng booking bị `xmin` chặn trước khi chạm tài khoản.
6. **Tạo tài khoản lười trên kết nối riêng.** Tài khoản chưa có được tạo lần đầu dùng tới bằng `INSERT … ON CONFLICT DO NOTHING` trên một kết nối **riêng, tự commit** (clone kết nối của DbContext, dùng chung pool), không nằm trong giao dịch nghiệp vụ. Nếu INSERT nằm trong giao dịch, hai giao dịch cùng tạo tài khoản lần đầu sẽ phải chờ dòng chưa commit của nhau trong khi đã giữ khoá dòng khác ⇒ deadlock (lỗi 40P01 từng gặp ở giai đoạn 2). Giao dịch nghiệp vụ rollback chỉ để lại tài khoản số dư 0 — vô hại.
7. **Đối soát.** `GET /api/admin/finance/integrity` kiểm trên dữ liệu thật: tổng số dư mọi tài khoản = 0; số dư = tổng bút toán; mỗi journal cân bằng; payment thành công có journal Deposit/DepositToWallet; không tài khoản người dùng âm; tổng Escrow = tổng tiền các buổi `Held`/`ReleasePending`/`Disputed`. Test kịch bản (`LedgerAssertions`, `Phase3FlowTests`) kiểm các bất biến này sau mỗi bước; seed demo cũng đi qua `ILedgerService` nên đạt kiểm tra ngay sau khi seed.

## Phương án đã loại
- **Một cột `balance` trên bảng `wallets`**: đơn giản nhưng không tự kiểm được; một lần cộng sai là mất dấu vết.
- **Bảng giao dịch đơn (một dòng mỗi biến động, có dấu)**: không bắt buộc đối ứng nên tiền "sinh ra" từ hư không vẫn hợp lệ; không có tài khoản hệ thống để đối chiếu với cổng và ngân hàng.
- **Hoàn tiền qua API `refund` của VNPay**: cần quy trình và quyền merchant thật, sandbox không mô phỏng đủ; hoàn về ví vẫn đúng nghiệp vụ escrow và kiểm thử được toàn bộ. Đưa vào backlog.
- **Tạo payment "giả" cho thanh toán bằng ví**: làm bảng `payments` lẫn hai loại tiền, phải đặt `txn_ref`/provider vô nghĩa và làm phức tạp đối soát với cổng.
- **Khoá lạc quan thuần (`xmin`, thử lại)**: đúng nhưng dưới tải dồn (job giải ngân + IPN) sẽ thử lại nhiều; khoá bi quan theo thứ tự id cho kết quả xác định.

## Hệ quả
- Mọi luồng tiền mới phải đi qua `ILedgerService` (hoặc `EscrowLedger`) trong giao dịch; gọi ngoài giao dịch ném lỗi ngay.
- Số dư người dùng đọc nhanh từ `ledger_accounts.balance`; lịch sử ví là `ledger_entries` của ba tài khoản người dùng.
- Tiền trong ví nội bộ là nghĩa vụ của nền tảng với người dùng: rút tiền do admin chuyển khoản thủ công rồi xác nhận (journal `WithdrawalPaid` vào `PayoutClearing`).
- Tài khoản số dư 0 có thể tồn tại sau giao dịch rollback; không ảnh hưởng bất biến.

## Điều chỉnh sau review (2026-11-05)
- **Tự hoàn thành buổi gia sư không chốt.** Trước đây buổi đã qua giờ mà gia sư không đánh dấu hoàn thành/vắng mặt giữ tiền ở Escrow vô thời hạn. Nay job `AutoCompleteSessionsCommand` (bước trong `BookingMaintenanceWorker`, mỗi buổi một giao dịch) tự chuyển buổi `Scheduled` + `Held` của lịch `Confirmed`/`Cancelled` sang `Completed` (`completed_automatically = true`) khi `ends_at + Payments:AutoCompleteAfterHours` (48) ≤ now ⇒ `ReleasePending` với cửa sổ khiếu nại như thường (học viên vẫn khiếu nại được) ⇒ job giải ngân. Lịch xác nhận hết buổi chờ ⇒ `Completed`. Không ghi sổ ở bước này nên bất biến giữ nguyên; test `AutoCompleteScenarioTests` kiểm số dư sau từng bước. Lịch `Pending` quá giờ vẫn thuộc job hết hạn (hoàn tiền).
- **% phí chốt lúc thanh toán.** `Booking.MarkPaid` ghi `bookings.platform_fee_percent`; giải ngân dùng giá trị đã chốt (dữ liệu cũ `NULL` ⇒ cấu hình hiện tại). Đổi `Payments:PlatformFeePercent` không làm thay đổi tiền gia sư nhận cho lịch đã trả.
- **Đối soát trong một ảnh chụp.** `GET /api/admin/finance/integrity` chạy mọi truy vấn trong giao dịch `REPEATABLE READ READ ONLY` (không báo lệch giả khi giao dịch tiền commit giữa các truy vấn) và đối chiếu bằng `GROUP BY` + `LEFT JOIN` thay cho subquery tương quan.
- **Job nền bền lỗi.** Release/expire/auto-complete xử lý từng phần tử trong try/catch, log và chạy tiếp; phần tử lỗi 3 lần liên tiếp bị tạm bỏ qua 1 giờ (`JobFailureTracker`, trong bộ nhớ — khởi động lại là thử lại, mọi bước idempotent nhờ kiểm trạng thái + `xmin`). Lô hết hạn chỉ đọc Id (không nạp aggregate dở dang).
- **Dữ liệu GD2.** Migration `LockPlatformFeeAndExpireUnpaidPending` chuyển lịch `Pending` chưa từng trả (`paid_at` rỗng) sang `Expired` và huỷ buổi còn chờ.
- Khiếu nại: hành động chốt không hợp lệ trả `dispute.invalid_action` thay vì mặc định hoàn tiền.
