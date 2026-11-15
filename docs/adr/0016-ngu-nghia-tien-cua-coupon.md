# ADR 0016 — Ngữ nghĩa tiền của mã giảm giá (coupon)

- Trạng thái: Chấp nhận
- Ngày: 2026-11-15
- Liên quan: [ADR 0006](0006-vi-escrow-so-cai-ghi-so-kep.md) (sổ cái ghi sổ kép, escrow), [ADR 0007](0007-thanh-toan-truoc-va-cong-gia-lap.md) (trả trước, IPN)

## Bối cảnh
Mã giảm giá làm học viên trả ít hơn giá niêm yết. Tiền là phần nhạy cảm nhất: sổ cái phải luôn cân bằng, `/api/admin/finance/integrity` phải sạch, số dư người dùng không âm, và các luồng hiện có (giải ngân từng buổi, hoàn tiền từng phần, khiếu nại) không được đổi hành vi khi không có mã.

## Quyết định
1. **Giảm trên tổng tiền lịch (gross).** `bookings.total_amount` vẫn là tổng tiền các buổi (gross). Mã tính `discount` theo gross: Percent = `round(gross × % / 100)` (AwayFromZero) rồi cắt theo `max_discount`; Fixed = giá trị cố định. Luôn `0 ≤ discount ≤ gross − 10.000 đ` (`Coupon.MinPayableAmount`): học viên luôn trả tối thiểu 10.000 đ để vẫn đi qua cổng thanh toán (`payments.amount > 0`, VNPay có mức tối thiểu) và không cần luồng "lịch miễn phí". Đơn gross ≤ 10.000 đ không dùng được mã (`coupon.no_discount`).
2. **Học viên trả `gross − discount`, gia sư nhận như không có mã, nền tảng chịu phần giảm.** `payments.amount`, journal `Deposit`/`WalletPayment` và Escrow học viên đều mang số tiền học viên **thực trả** (`bookings.discount_amount` tách riêng). Phí nền tảng và tiền gia sư tính theo gross của từng buổi (`session.amount`) như cũ.
3. **Phần giảm được phân bổ cho từng buổi** (`booking_sessions.discount_amount`, chia theo tỷ lệ tiền buổi, phần dư từng đồng dồn cho các buổi đầu, tổng đúng bằng `discount`). Nhờ vậy lịch định kỳ vẫn giải ngân và hoàn tiền được từng buổi mà không đụng mô hình P3.
4. **Ghi sổ kép bằng tài khoản hệ thống `PromotionExpense`** (loại mới, không chủ, được âm — như `GatewayClearing`). Chỉ **một** journal thay đổi, `Release` của buổi có mã: Escrow học viên `−(amount − discount)`, Available gia sư `+(amount − phí)`, `PlatformRevenue +phí`, `PromotionExpense −discount`; tổng bằng 0. Buổi không có mã: `discount = 0`, dòng bị bỏ ⇒ journal y hệt trước. Số dư `PromotionExpense` âm đúng bằng tổng chi khuyến mãi nền tảng đã chịu; lãi gộp thực của nền tảng = `PlatformRevenue + PromotionExpense` (có thể thấp hơn phí danh nghĩa, thậm chí âm với buổi giảm sâu). `GET /api/admin/finance/summary` có thêm `promotionsFunded` (dương = chi).
5. **Hoàn tiền = đúng số học viên đã trả.** `BookingSession.Cancel` trả `amount − discount` của buổi nên `Reject`/`Cancel`/`Expire` và admin chốt khiếu nại `refund` đều hoàn `Escrow → Available` đúng số này; không hoàn phần giảm giá và không ghi gì vào `PromotionExpense` (nền tảng chưa chi gì). `EscrowLedger.RefundAsync` không đổi.
6. **Toàn vẹn.** Kiểm "Escrow = tiền các buổi đang giữ" so với `SUM(amount − discount_amount)`; các kiểm tra khác (tổng số dư 0, số dư = tổng bút toán, journal cân bằng, payment ⇔ journal nạp, không âm) giữ nguyên và vẫn đúng vì mọi journal cân bằng.
7. **Áp mã trong cùng giao dịch với tạo booking.** `POST /api/bookings` nhận `couponCode`; handler khoá lịch gia sư/học viên rồi khoá dòng mã (`SELECT … FOR NO KEY UPDATE`), kiểm hợp lệ (đang bật, trong hạn, tiền tối thiểu, còn lượt, `per_user_limit`), `Booking.ApplyCoupon`, tăng `redeemed_count` và thêm `coupon_redemptions` rồi lưu một lần. Khoá dòng tuần tự hoá mọi lần giữ/trả lượt của một mã nên không vượt `max_redemptions` khi song song (test 6 yêu cầu song song, còn 2 lượt ⇒ đúng 2 thành công). Thứ tự khoá: lịch gia sư/học viên → mã; trả lượt: booking (đã lưu) → mã; không vòng chờ.
8. **Trả lại lượt khi chưa thanh toán.** Lịch `AwaitingPayment` bị huỷ hoặc hết hạn giữ chỗ ⇒ `coupon_redemptions.released_at` được đặt (giữ bản ghi làm dấu vết), `redeemed_count` giảm; mã dùng lại được. Lịch đã thanh toán giữ lượt kể cả khi sau đó bị từ chối/huỷ/hết hạn chờ xác nhận (học viên đã dùng mã và được hoàn tiền đã trả); IPN đến muộn sau khi lịch hết hạn đưa tiền vào ví nhưng không khôi phục lượt.
9. **Không lộ giới hạn nội bộ, chống dò mã.** `POST /api/coupons/validate` chỉ trả `valid`, `kind`, `value`, `discountAmount`, `finalAmount`, `reason`; mã không có/đã tắt/chưa tới hạn cùng một lý do `coupon.not_found`; rate limit riêng theo người dùng (`RateLimiting:CouponValidate`, 10/phút → 429). Kiểm mã không giữ lượt.
10. **Mã đã có lượt dùng thì không đổi `code`/`kind`/`value`/`max_discount`** (409 `coupon.immutable_after_use`) vì lượt cũ ứng với mức giảm cũ; hạn, giới hạn, bật/tắt đổi tự do (tổng lượt không thấp hơn số lượt đang giữ).

## Phương án đã loại
- **Giảm trừ vào phí nền tảng của gia sư / giảm phần gia sư nhận**: trái yêu cầu gia sư nhận đủ và làm phí âm khó đối soát.
- **Escrow giữ gross, hoàn tiền tách phần giảm trả lại tài khoản khuyến mãi**: Escrow học viên hiển thị tiền họ không trả, mọi đường hoàn (huỷ, hết hạn, khiếu nại) phải biết phần giảm — nhiều chỗ sửa hơn và dễ sai số dư ví.
- **Ghi giảm giá thẳng vào `PlatformRevenue` (phí âm)**: mất khả năng báo cáo riêng chi phí khuyến mãi.
- **Cho giảm tới 0 đồng**: cần luồng lịch miễn phí không qua cổng/ví, thêm trạng thái và nhánh kiểm thử không đáng kể với đồ án.
- **Đếm lượt bằng `COUNT(*)` không khoá**: hai lịch song song cùng đọc "còn lượt" ⇒ vượt giới hạn.

## Hệ quả
- Migration `AddCoupons`: bảng `coupons`, `coupon_redemptions`, cột `discount_amount` (bookings, booking_sessions), `coupon_id`, `coupon_code` (bookings) + CHECK/index; dữ liệu cũ nhận `discount_amount = 0` nên hành vi không đổi.
- DTO: `BookingDto`/`BookingSummaryDto` thêm `discountAmount`, `couponCode`, `payableAmount`; `BookingSessionDto` thêm `discountAmount`; `PaymentDto` thêm `discountAmount`, `couponCode` (`amount` là số học viên thực trả). Ví học viên chỉ thấy số đã trả.
- Hạn chế: tổng thanh toán tối thiểu 10.000 đ; mỗi lịch tối đa một mã (không cộng dồn); mã áp theo cả lịch định kỳ (không theo từng buổi).
