using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TutorPlatform.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddCoupons : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "coupon_code",
                table: "bookings",
                type: "character varying(32)",
                maxLength: 32,
                nullable: true
            );

            migrationBuilder.AddColumn<Guid>(
                name: "coupon_id",
                table: "bookings",
                type: "uuid",
                nullable: true
            );

            migrationBuilder.AddColumn<decimal>(
                name: "discount_amount",
                table: "bookings",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m
            );

            migrationBuilder.AddColumn<decimal>(
                name: "discount_amount",
                table: "booking_sessions",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m
            );

            migrationBuilder.CreateTable(
                name: "coupons",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    code = table.Column<string>(
                        type: "character varying(32)",
                        maxLength: 32,
                        nullable: false
                    ),
                    kind = table.Column<string>(
                        type: "character varying(32)",
                        maxLength: 32,
                        nullable: false
                    ),
                    value = table.Column<decimal>(
                        type: "numeric(18,2)",
                        precision: 18,
                        scale: 2,
                        nullable: false
                    ),
                    max_discount = table.Column<decimal>(
                        type: "numeric(18,2)",
                        precision: 18,
                        scale: 2,
                        nullable: true
                    ),
                    min_order_amount = table.Column<decimal>(
                        type: "numeric(18,2)",
                        precision: 18,
                        scale: 2,
                        nullable: true
                    ),
                    valid_from = table.Column<DateTimeOffset>(
                        type: "timestamp with time zone",
                        nullable: false
                    ),
                    valid_until = table.Column<DateTimeOffset>(
                        type: "timestamp with time zone",
                        nullable: false
                    ),
                    max_redemptions = table.Column<int>(type: "integer", nullable: true),
                    per_user_limit = table.Column<int>(type: "integer", nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    redeemed_count = table.Column<int>(type: "integer", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                    created_at = table.Column<DateTimeOffset>(
                        type: "timestamp with time zone",
                        nullable: false
                    ),
                    updated_at = table.Column<DateTimeOffset>(
                        type: "timestamp with time zone",
                        nullable: true
                    ),
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_coupons", x => x.id);
                    table.CheckConstraint(
                        "ck_coupons_max_redemptions",
                        "max_redemptions IS NULL OR max_redemptions >= 1"
                    );
                    table.CheckConstraint("ck_coupons_per_user_limit", "per_user_limit >= 1");
                    table.CheckConstraint("ck_coupons_redeemed_count", "redeemed_count >= 0");
                    table.CheckConstraint("ck_coupons_valid_period", "valid_until > valid_from");
                    table.CheckConstraint(
                        "ck_coupons_value_range",
                        "(kind = 'Percent' AND value >= 1 AND value <= 100) OR (kind = 'Fixed' AND value > 0)"
                    );
                }
            );

            migrationBuilder.CreateTable(
                name: "coupon_redemptions",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    coupon_id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    booking_id = table.Column<Guid>(type: "uuid", nullable: false),
                    discount_amount = table.Column<decimal>(
                        type: "numeric(18,2)",
                        precision: 18,
                        scale: 2,
                        nullable: false
                    ),
                    created_at = table.Column<DateTimeOffset>(
                        type: "timestamp with time zone",
                        nullable: false
                    ),
                    released_at = table.Column<DateTimeOffset>(
                        type: "timestamp with time zone",
                        nullable: true
                    ),
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_coupon_redemptions", x => x.id);
                    table.CheckConstraint(
                        "ck_coupon_redemptions_discount_positive",
                        "discount_amount > 0"
                    );
                    table.ForeignKey(
                        name: "fk_coupon_redemptions_bookings_booking_id",
                        column: x => x.booking_id,
                        principalTable: "bookings",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict
                    );
                    table.ForeignKey(
                        name: "fk_coupon_redemptions_coupons_coupon_id",
                        column: x => x.coupon_id,
                        principalTable: "coupons",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict
                    );
                    table.ForeignKey(
                        name: "fk_coupon_redemptions_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict
                    );
                }
            );

            migrationBuilder.CreateIndex(
                name: "ix_bookings_coupon_id",
                table: "bookings",
                column: "coupon_id"
            );

            migrationBuilder.AddCheckConstraint(
                name: "ck_bookings_discount_range",
                table: "bookings",
                sql: "discount_amount >= 0 AND discount_amount <= total_amount"
            );

            migrationBuilder.AddCheckConstraint(
                name: "ck_booking_sessions_discount_range",
                table: "booking_sessions",
                sql: "discount_amount >= 0 AND discount_amount <= amount"
            );

            migrationBuilder.CreateIndex(
                name: "ix_coupon_redemptions_booking_id",
                table: "coupon_redemptions",
                column: "booking_id",
                unique: true
            );

            migrationBuilder.CreateIndex(
                name: "ix_coupon_redemptions_coupon_id_created_at",
                table: "coupon_redemptions",
                columns: new[] { "coupon_id", "created_at" }
            );

            migrationBuilder.CreateIndex(
                name: "ix_coupon_redemptions_coupon_id_user_id",
                table: "coupon_redemptions",
                columns: new[] { "coupon_id", "user_id" }
            );

            migrationBuilder.CreateIndex(
                name: "ix_coupon_redemptions_user_id",
                table: "coupon_redemptions",
                column: "user_id"
            );

            migrationBuilder.CreateIndex(
                name: "ix_coupons_code",
                table: "coupons",
                column: "code",
                unique: true
            );

            migrationBuilder.AddForeignKey(
                name: "fk_bookings_coupons_coupon_id",
                table: "bookings",
                column: "coupon_id",
                principalTable: "coupons",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict
            );
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_bookings_coupons_coupon_id",
                table: "bookings"
            );

            migrationBuilder.DropTable(name: "coupon_redemptions");

            migrationBuilder.DropTable(name: "coupons");

            migrationBuilder.DropIndex(name: "ix_bookings_coupon_id", table: "bookings");

            migrationBuilder.DropCheckConstraint(
                name: "ck_bookings_discount_range",
                table: "bookings"
            );

            migrationBuilder.DropCheckConstraint(
                name: "ck_booking_sessions_discount_range",
                table: "booking_sessions"
            );

            migrationBuilder.DropColumn(name: "coupon_code", table: "bookings");

            migrationBuilder.DropColumn(name: "coupon_id", table: "bookings");

            migrationBuilder.DropColumn(name: "discount_amount", table: "bookings");

            migrationBuilder.DropColumn(name: "discount_amount", table: "booking_sessions");
        }
    }
}
