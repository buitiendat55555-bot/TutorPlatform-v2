using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TutorPlatform.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddGamification : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "user_badges",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    code = table.Column<string>(
                        type: "character varying(64)",
                        maxLength: 64,
                        nullable: false
                    ),
                    awarded_at = table.Column<DateTimeOffset>(
                        type: "timestamp with time zone",
                        nullable: false
                    ),
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_user_badges", x => x.id);
                    table.ForeignKey(
                        name: "fk_user_badges_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict
                    );
                }
            );

            migrationBuilder.CreateTable(
                name: "xp_events",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    kind = table.Column<string>(
                        type: "character varying(32)",
                        maxLength: 32,
                        nullable: false
                    ),
                    points = table.Column<int>(type: "integer", nullable: false),
                    ref_id = table.Column<Guid>(type: "uuid", nullable: true),
                    score = table.Column<decimal>(
                        type: "numeric(4,2)",
                        precision: 4,
                        scale: 2,
                        nullable: true
                    ),
                    created_at = table.Column<DateTimeOffset>(
                        type: "timestamp with time zone",
                        nullable: false
                    ),
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_xp_events", x => x.id);
                    table.CheckConstraint("ck_xp_events_points", "points > 0");
                    table.ForeignKey(
                        name: "fk_xp_events_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict
                    );
                }
            );

            migrationBuilder.CreateIndex(
                name: "ix_user_badges_user_id_code",
                table: "user_badges",
                columns: new[] { "user_id", "code" },
                unique: true
            );

            migrationBuilder.CreateIndex(
                name: "ix_xp_events_user_id_created_at",
                table: "xp_events",
                columns: new[] { "user_id", "created_at" }
            );

            migrationBuilder.CreateIndex(
                name: "ix_xp_events_user_id_kind_ref_id",
                table: "xp_events",
                columns: new[] { "user_id", "kind", "ref_id" },
                unique: true,
                filter: "ref_id IS NOT NULL"
            );
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "user_badges");

            migrationBuilder.DropTable(name: "xp_events");
        }
    }
}
