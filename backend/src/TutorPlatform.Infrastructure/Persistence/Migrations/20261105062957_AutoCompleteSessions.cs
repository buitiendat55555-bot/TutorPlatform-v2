using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TutorPlatform.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AutoCompleteSessions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "completed_automatically",
                table: "booking_sessions",
                type: "boolean",
                nullable: false,
                defaultValue: false
            );

            migrationBuilder.CreateIndex(
                name: "ix_booking_sessions_ends_at_scheduled_held",
                table: "booking_sessions",
                column: "ends_at",
                filter: "status = 'Scheduled' AND payout_status = 'Held'"
            );
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_booking_sessions_ends_at_scheduled_held",
                table: "booking_sessions"
            );

            migrationBuilder.DropColumn(name: "completed_automatically", table: "booking_sessions");
        }
    }
}
