using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TutorPlatform.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class BookingConcurrencyToken : Migration
    {
        /// <inheritdoc />
        // xmin là cột hệ thống của PostgreSQL: Npgsql bỏ qua AddColumn/DropColumn của nó khi sinh SQL — migration này
        // chỉ ghi concurrency token vào model (bookings.xmin, kiểu xid), không đổi bảng thật.
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<uint>(
                name: "xmin",
                table: "bookings",
                type: "xid",
                rowVersion: true,
                nullable: false,
                defaultValue: 0u
            );
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(name: "xmin", table: "bookings");
        }
    }
}
