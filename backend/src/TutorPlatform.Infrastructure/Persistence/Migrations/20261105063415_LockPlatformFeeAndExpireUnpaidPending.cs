using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TutorPlatform.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class LockPlatformFeeAndExpireUnpaidPending : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "platform_fee_percent",
                table: "bookings",
                type: "numeric(5,2)",
                precision: 5,
                scale: 2,
                nullable: true
            );

            // Dữ liệu GD2: lịch Pending chưa từng thanh toán (không có paid_at) không còn hợp lệ từ GD3 (Pending = đã
            // trả, P1) ⇒ Expired và nhả chỗ (huỷ buổi còn Scheduled) như job hết hạn; không có tiền nên không ghi sổ.
            // Migration dữ liệu chạy một lần ở bước triển khai, không phải SQL lúc khởi động.
            migrationBuilder.Sql(
                """
                UPDATE booking_sessions SET status = 'Cancelled'
                WHERE status = 'Scheduled'
                  AND booking_id IN (SELECT id FROM bookings WHERE status = 'Pending' AND paid_at IS NULL);
                UPDATE bookings SET status = 'Expired', updated_at = now()
                WHERE status = 'Pending' AND paid_at IS NULL;
                """
            );
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Không khôi phục lịch đã chuyển Expired (không phân biệt được với lịch hết hạn thật).
            migrationBuilder.DropColumn(name: "platform_fee_percent", table: "bookings");
        }
    }
}
