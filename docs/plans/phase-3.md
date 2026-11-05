# Giai đoạn 3 — Thanh toán: Kế hoạch triển khai

> **Cho agent thực thi:** làm tuần tự từng task (subagent `backend-dotnet`, skill `vnpay-payment`, `ef-core-migration`, `dotnet-api-feature`). Mỗi task: test trước → code → test xanh → `dotnet csharpier check backend` sạch → commit.

**Mục tiêu:** VNPay sandbox (tạo URL, IPN, return), ví escrow ghi sổ kép, giữ tiền khi học viên trả → giải ngân cho gia sư khi buổi học hoàn thành (sau thời gian khiếu nại) → hoàn tiền khi huỷ hợp lệ, rút tiền, đối soát admin.

**Tiêu chí xong (ROADMAP):** Test IPN giả lập (chữ ký tự tạo); số dư ví đúng trong mọi kịch bản — có bộ test kịch bản kiểm **bất biến sổ cái** sau mỗi bước.

**Kế hoạch tự duyệt** (người dùng uỷ quyền 2026-11-04). Không cần tài khoản thật để đạt tiêu chí: test dùng HashSecret giả; dev chạy được với cổng giả lập. Khoá VNPay sandbox thật (`VnPay:TmnCode`, `VnPay:HashSecret`) người dùng tự đặt bằng user-secrets khi muốn thử trên sandbox.

## Quyết định thiết kế (đã tự duyệt)

| # | Vấn đề | Phương án chọn | Lý do / phương án bị loại |
|---|---|---|---|
| P1 | Thời điểm trả tiền | **Trả trước khi gia sư xác nhận.** Đặt lịch → `AwaitingPayment` (giữ chỗ 15 phút, `Payments:PaymentTimeoutMinutes`) → thanh toán thành công → `Pending` (tiền nằm escrow) → gia sư `Confirm`/`Reject`. Hết 15 phút chưa trả → `Expired`, nhả chỗ. | Phương án "gia sư xác nhận rồi mới trả" giữ chỗ lâu mà không cam kết, và chính là lỗ hổng chiếm lịch ở GD2. Trả trước + TTL ngắn chặn spam tốt hơn. |
| P2 | Mô hình sổ cái | **Ghi sổ kép**: bảng `ledger_accounts` (mỗi user có tài khoản `Available` và `Escrow`; hệ thống có `PlatformRevenue`, `GatewayClearing` (tiền vào từ VNPay), `PayoutClearing` (tiền rút ra ngân hàng)); bảng `ledger_entries` bất biến, nhóm theo `journal_id`, **tổng mỗi journal = 0**; `balance` lưu trên account + `xmin`. `wallets` trong ERD = view logic (Available + Escrow của user). | Bất biến "tổng mọi tài khoản = 0" và "balance = tổng entries" kiểm được tự động → đáp ứng "số dư đúng mọi kịch bản". Chỉ một cột balance thì không phát hiện được lệch. |
| P3 | Giữ tiền / giải ngân theo buổi | Mỗi `BookingSession` có `PayoutStatus` (`Unpaid`, `Held`, `ReleasePending`, `Released`, `Refunded`, `Disputed`) và `ReleaseAfter`. Thanh toán → mọi buổi `Held`. Buổi `Completed`/`NoShow` → `ReleasePending`, `ReleaseAfter = now + 24h` (`Payments:DisputeWindowHours`). Job giải ngân: Escrow học viên → Available gia sư (trừ phí) + PlatformRevenue (phí). | Cho phép định kỳ nhiều buổi giải ngân từng phần; có cửa sổ khiếu nại như skill yêu cầu. |
| P4 | Phí nền tảng | `Payments:PlatformFeePercent` (mặc định 10), phí mỗi buổi = `round(amount × % / 100)` VND AwayFromZero, `decimal`. Tính lúc giải ngân. | Đơn giản, minh bạch. |
| P5 | Hoàn tiền | Hoàn vào **ví nội bộ** (Escrow → Available của học viên), 100% cho buổi `Held` khi: gia sư từ chối, lịch `Pending` hết hạn, học viên huỷ hợp lệ (≥ 24h), gia sư huỷ. Học viên dùng số dư để **trả lịch sau bằng ví** hoặc **rút tiền**. | API hoàn tiền VNPay cần quy trình riêng với merchant thật; hoàn về ví đủ đúng nghiệp vụ escrow, kiểm thử được hoàn toàn. Ghi ADR. |
| P6 | Thanh toán bằng ví | `POST /api/bookings/{id}/pay-with-wallet`: đủ số dư Available → chuyển Available → Escrow trong 1 giao dịch. | Tái sử dụng tiền hoàn; giúp demo khi không có VNPay. |
| P7 | IPN | `GET /api/payments/vnpay/ipn` ẩn danh, đúng tài liệu VNPay: kiểm chữ ký HMAC-SHA512 (so sánh thời gian hằng) → tìm `payments.txn_ref` (khoá dòng `FOR UPDATE`) → kiểm số tiền → idempotent → cập nhật trong 1 giao dịch → JSON `{RspCode, Message}` (`00` OK, `01` không thấy, `02` đã xử lý, `04` sai số tiền, `97` sai chữ ký, `99` lỗi khác). IPN thành công mà booking đã hết hạn/mất chỗ → tiền vào **Available** của học viên (không mất tiền), payment `Succeeded`, booking giữ `Expired`. | IPN là nguồn sự thật; xử lý được IPN đến trễ. |
| P8 | Return URL | `GET /api/payments/vnpay/return` chỉ kiểm chữ ký rồi redirect `App:WebBaseUrl/payments/result?txnRef=&status=`; trạng thái thật lấy qua `GET /api/payments/{txnRef}` (chủ payment). Không cập nhật DB. | Theo skill: return chỉ để hiển thị. |
| P9 | Chạy không cần tài khoản | `IPaymentGateway` có `VnPayGateway` và `SimulatedPaymentGateway` (`Payments:Provider = VnPay | Simulated`, mặc định Simulated ở Development). Giả lập sinh URL tới `/api/payments/simulator?...` (chỉ khi Provider=Simulated và môi trường không phải Production) — trang/endpoint đó tự ký tham số bằng khoá giả lập rồi gọi **cùng handler IPN** và redirect như return URL. | Đúng quy tắc "mọi dịch vụ ngoài có bản cục bộ"; luồng IPN giống hệt thật. |
| P10 | Khiếu nại | Học viên mở khiếu nại cho buổi `ReleasePending` trong cửa sổ 24h → `Disputed` (dừng giải ngân). Admin xử lý: `release` (trả gia sư) hoặc `refund` (hoàn học viên), ghi chú bắt buộc. | Đủ cho escrow; quản lý khiếu nại đầy đủ (chat, bằng chứng) để sau. |
| P11 | Rút tiền | Người dùng (gia sư/học viên) yêu cầu rút ≥ 50.000 VND (`Payments:MinWithdrawal`), ≤ Available, tối đa 1 yêu cầu `Requested` cùng lúc: Available → `WithdrawalHold` (tài khoản con). Admin `approve` (đánh dấu đã chuyển khoản thủ công → hold → PayoutClearing, trạng thái `Paid`) hoặc `reject` (hold → Available). Số tài khoản ngân hàng lưu che bớt khi trả về. | VNPay sandbox không có API chi hộ; chuyển tay + ghi sổ là thực tế cho đồ án. |
| P12 | Đồng thời | Mọi thao tác tiền trong `ExecuteInTransactionAsync`; khoá dòng các `ledger_accounts` liên quan theo **thứ tự id cố định** (`FOR UPDATE`) để tránh deadlock; `xmin` làm chốt cuối; số dư không bao giờ âm (CHECK constraint trên tài khoản user). | Bài học deadlock 40P01 ở GD2. |
| P13 | Đối soát | Admin: `GET /api/admin/payments` (lọc trạng thái/ngày), `GET /api/admin/finance/summary?from&to` (tiền vào, giải ngân, phí, hoàn, rút), `GET /api/admin/finance/integrity` (tổng mọi tài khoản = 0, balance = tổng entries, mỗi journal cân bằng, payment Succeeded ↔ có journal Deposit). | Phục vụ "đối soát admin" và kiểm tra bất biến trên dữ liệu thật. |

## Ràng buộc chung
- Như GD2: endpoint mỏng, IDOR (người khác → 404), ProblemDetails, mã lỗi `payment.*`, `wallet.*`, `withdrawal.*`, `dispute.*`, chuỗi trong resx, `decimal`/`numeric(18,2)`, `DateTimeOffset` UTC qua `TimeProvider`.
- Bí mật VNPay chỉ qua user-secrets/biến môi trường; `appsettings.json` để trống; options validate khi Provider=VnPay. Không log HashSecret, không log toàn bộ query có chữ ký.
- `vnp_Amount = amount × 100`, `vnp_TxnRef` duy nhất (≤ 100 ký tự, chữ số/chữ), `vnp_CreateDate`/`vnp_ExpireDate` giờ `Asia/Ho_Chi_Minh` định dạng `yyyyMMddHHmmss`, `vnp_IpAddr` từ request. Tra tài liệu VNPay (web) để đúng thứ tự encode khi ký (encode giá trị theo `WebUtility.UrlEncode`, sắp xếp khoá theo ordinal).
- Rate limit cho endpoint tạo thanh toán; IPN không rate limit chặt (VNPay gọi lại) nhưng giới hạn body/tham số.

---

### Task 1: Domain — sổ cái, thanh toán, rút tiền, khiếu nại, booking trả trước
**Files:** `Domain/Ledger/{LedgerAccount, LedgerAccountType, LedgerEntry, Journal, JournalType}.cs`, `Domain/Payments/{Payment, PaymentStatus, PaymentProvider}.cs`, `Domain/Withdrawals/{Withdrawal, WithdrawalStatus}.cs`, `Domain/Disputes/{SessionDispute, DisputeStatus}.cs`; sửa `Domain/Bookings/*` (`AwaitingPayment`, `MarkPaid(now)`, `PayoutStatus` + `ReleaseAfter` trên session, các method chuyển payout), `docs/erd.md`.
- `Journal.Create(type, entries)` ném lỗi nếu tổng ≠ 0 hoặc < 2 entry; `LedgerAccount.Apply(entry)` cập nhật balance, chặn âm với tài khoản user.
- [ ] Test: journal không cân bằng bị từ chối; booking mới ở `AwaitingPayment`, `Confirm` chỉ từ `Pending` (đã trả); hết hạn thanh toán; payout từng buổi theo P3; dispute chỉ trong cửa sổ.
- [ ] Commit `feat(domain): so cai ghi so kep, thanh toan, rut tien va khieu nai`.

### Task 2: Persistence + dịch vụ sổ cái
**Files:** cấu hình EF + migration `Phase3Payments` (CHECK balance ≥ 0 cho tài khoản user, unique `payments.txn_ref`, unique (owner, type) cho account, index `booking_sessions(payout_status, release_after)`), `Application/Ledger/ILedgerService` + cài đặt (`Transfer(journalType, [(accountRef, amount)], refs)` khoá account theo thứ tự id), `IPaymentRepository`; cập nhật GD2: expire `AwaitingPayment` trong job; giới hạn Pending tính cả `AwaitingPayment`.
- [ ] Test: integration chuyển tiền đồng thời không âm, không deadlock; bất biến sau 100 thao tác ngẫu nhiên (property-style, seed cố định); migration không pending.
- [ ] Commit `feat(infra): migration thanh toan va dich vu so cai`.

### Task 3: Cổng VNPay + giả lập + endpoint thanh toán
**Files:** `Application/Payments/IPaymentGateway`, `Infrastructure/Payments/{VnPayGateway, VnPayOptions, VnPaySigner, SimulatedPaymentGateway}.cs`, `Application/Payments/{CreatePayment, HandleIpn, GetPayment, PayWithWallet}`, `Api/Endpoints/PaymentEndpoints.cs`.
- `POST /api/bookings/{id}/payments` (Student chủ, booking `AwaitingPayment`) → `{paymentUrl, txnRef, expiresAt}`; tạo lại khi payment cũ hết hạn/thất bại.
- `GET /api/payments/vnpay/ipn`, `GET /api/payments/vnpay/return`, `GET /api/payments/{txnRef}` (chủ), `POST /api/bookings/{id}/pay-with-wallet`, giả lập theo P9.
- [ ] Test: unit `VnPaySigner` với vector mẫu (tự tính bằng HMAC chuẩn) và tham số có dấu cách/ký tự Việt; integration IPN: chữ ký sai → `97`, txnRef lạ → `01`, sai số tiền → `04`, thành công → `00` + booking `Pending` + escrow đúng, gọi lại → `02` không cộng tiền lần 2, IPN `vnp_ResponseCode != 00` → payment `Failed`, IPN trễ sau khi booking hết hạn → tiền vào Available; 2 IPN song song cùng txnRef → chỉ 1 lần ghi sổ; return URL redirect đúng; pay-with-wallet thiếu tiền → 400.
- [ ] Commit `feat(payment): tich hop VNPay sandbox, IPN, return URL va cong gia lap`.

### Task 4: Luồng escrow — hoàn tiền, giải ngân, khiếu nại
**Files:** sửa handler reject/cancel/expire/complete/no-show của GD2 để gọi ledger trong cùng giao dịch; `Application/Payouts/ReleaseDuePayoutsCommand` + thêm vào `BookingMaintenanceWorker`; `Application/Disputes/{OpenDispute, ResolveDispute, ListDisputes}`; endpoint `POST /api/bookings/{id}/sessions/{sessionId}/dispute` (Student chủ), `GET /api/admin/disputes`, `POST /api/admin/disputes/{id}/resolve` (`{action: release|refund, note}`).
- [ ] Test kịch bản số dư: từ chối → hoàn 100%; hết hạn Pending → hoàn; học viên huỷ ≥ 24h định kỳ 4 buổi sau khi 1 buổi đã giải ngân → hoàn 3 buổi; gia sư huỷ → hoàn; complete → sau 24h giải ngân (gia sư nhận 90%, nền tảng 10%); khiếu nại → dừng giải ngân → admin refund/release; giải ngân chạy 2 lần không trả đôi.
- [ ] Commit `feat(payment): hoan tien, giai ngan sau buoi hoc va khieu nai`.

### Task 5: Ví + rút tiền
**Endpoints:** `GET /api/wallet` (Available, Escrow, WithdrawalHold), `GET /api/wallet/transactions?page&pageSize` (entries của mình, kèm loại journal + booking), `POST /api/withdrawals` (`{amount, bankName, bankAccount, accountHolder}`), `GET /api/withdrawals` (của mình), `POST /api/withdrawals/{id}/cancel` (chủ, khi `Requested`); admin `GET /api/admin/withdrawals?status`, `POST /api/admin/withdrawals/{id}/approve`, `/reject` (`{reason}`).
- [ ] Test: rút > số dư → 400; < tối thiểu → 400; 2 yêu cầu song song → chỉ 1; approve → số dư đúng, PayoutClearing ghi nhận; reject/cancel → trả lại Available; IDOR; số tài khoản trả về đã che.
- [ ] Commit `feat(wallet): vi, lich su giao dich va rut tien`.

### Task 6: Đối soát admin
**Endpoints:** P13. 
- [ ] Test: summary đúng sau bộ kịch bản; integrity báo `ok` trên dữ liệu đúng và phát hiện lệch khi cố tình sửa balance bằng SQL trong test.
- [ ] Commit `feat(admin): doi soat thanh toan va kiem tra toan ven so cai`.

### Task 7: Kịch bản end-to-end, seed, client, tài liệu
- [ ] `Flows/Phase3FlowTests`: đặt lịch → tạo thanh toán → IPN giả lập (ký bằng khoá test) → gia sư confirm → complete → tiến đồng hồ 24h → job giải ngân → gia sư rút tiền → admin duyệt → integrity ok; thêm biến thể huỷ + trả lại bằng ví.
- [ ] Seed demo: cập nhật booking mẫu GD2 cho có thanh toán/escrow/giải ngân nhất quán (qua ledger service), integrity ok sau seed.
- [ ] `npm run gen:api`; ADR `0006-vi-escrow-so-cai-ghi-so-kep.md`, `0007-thanh-toan-truoc-va-cong-gia-lap.md`; README mục thanh toán (user-secrets VNPay, Provider, giả lập, ngrok/cloudflared cho IPN sandbox thật).
- [ ] Commit theo từng phần.

### Sau các task
`qa-tester`, `code-reviewer`, `security-auditor` (chữ ký, replay IPN, so sánh thời gian hằng, làm tròn tiền, race số dư, IDOR ví/rút tiền, lộ số tài khoản); sửa Nghiêm trọng/Cao; `/check`; ☑ ROADMAP; `docs/PROGRESS.md`; PR → CI xanh → merge.

## Điều chỉnh khi thực thi (sau review code + bảo mật, 2026-11-05)
- **P3 — tiền kẹt khi gia sư không chốt buổi:** thêm job tự hoàn thành buổi `Scheduled` + `Held` (lịch `Confirmed`/`Cancelled`) sau `Payments:AutoCompleteAfterHours` (48) giờ kể từ giờ kết thúc ⇒ `Completed` (`completed_automatically`) ⇒ `ReleasePending`, cửa sổ khiếu nại 24h như thường. Migration `AutoCompleteSessions`.
- **P4 — phí:** % phí chốt lên `bookings.platform_fee_percent` lúc `MarkPaid`, giải ngân dùng % đã chốt (thay cho "tính lúc giải ngân"). Migration `LockPlatformFeeAndExpireUnpaidPending` (kèm chuyển lịch `Pending` chưa trả của GD2 sang `Expired`).
- **P7 — IPN:** chữ ký đúng nhưng không phải kết quả giao dịch (thiếu tham số kết quả, có tham số của request, sai `vnp_TmnCode`) ⇒ `97`, payment giữ `Pending`; payment của cổng khác ⇒ `01`.
- **P9 — giả lập:** chỉ Development/Testing trừ khi bật `Payments:Simulator:AllowInNonDevelopment` (cảnh báo khởi động + chặn duyệt rút tiền `withdrawal.simulated_funds`).
- **P12 — thứ tự khoá:** trả bằng ví và IPN lưu booking trước khi ghi sổ (booking → tài khoản).
- **P13 — đối soát:** integrity chạy trong giao dịch `REPEATABLE READ READ ONLY`, truy vấn `GROUP BY` + `LEFT JOIN`.
- **Job nền:** từng phần tử try/catch + `JobFailureTracker` (bỏ qua tạm phần tử lỗi 3 lần liên tiếp); lô hết hạn chỉ đọc Id.
- **Rate limit:** IPN/return/giả lập theo IP (`RateLimiting:PaymentCallback`), mở khiếu nại theo người dùng (`RateLimiting:DisputeCreate`).

## Backlog
API hoàn tiền VNPay thật (`refund`), truy vấn giao dịch `querydr` định kỳ, chi hộ tự động, khiếu nại có bằng chứng/chat, hoá đơn.
