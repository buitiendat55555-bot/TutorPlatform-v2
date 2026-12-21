using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TutorPlatform.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddGuestInvites : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "guest_invites",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    session_id = table.Column<Guid>(type: "uuid", nullable: false),
                    code = table.Column<string>(
                        type: "character(6)",
                        fixedLength: true,
                        maxLength: 6,
                        nullable: false
                    ),
                    title = table.Column<string>(
                        type: "character varying(200)",
                        maxLength: 200,
                        nullable: false
                    ),
                    subject_name = table.Column<string>(
                        type: "character varying(200)",
                        maxLength: 200,
                        nullable: false
                    ),
                    tutor_name = table.Column<string>(
                        type: "character varying(200)",
                        maxLength: 200,
                        nullable: false
                    ),
                    expires_at = table.Column<DateTimeOffset>(
                        type: "timestamp with time zone",
                        nullable: false
                    ),
                    max_guests = table.Column<int>(type: "integer", nullable: false),
                    created_at = table.Column<DateTimeOffset>(
                        type: "timestamp with time zone",
                        nullable: false
                    ),
                    revoked_at = table.Column<DateTimeOffset>(
                        type: "timestamp with time zone",
                        nullable: true
                    ),
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_guest_invites", x => x.id);
                    table.CheckConstraint("ck_guest_invites_code", "code ~ '^[0-9]{6}$'");
                    table.CheckConstraint(
                        "ck_guest_invites_max_guests",
                        "max_guests BETWEEN 1 AND 100"
                    );
                }
            );

            migrationBuilder.CreateTable(
                name: "guest_invite_guests",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    guest_invite_id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(
                        type: "character varying(60)",
                        maxLength: 60,
                        nullable: false
                    ),
                    token_hash = table.Column<string>(
                        type: "character(64)",
                        fixedLength: true,
                        maxLength: 64,
                        nullable: false
                    ),
                    joined_at = table.Column<DateTimeOffset>(
                        type: "timestamp with time zone",
                        nullable: false
                    ),
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_guest_invite_guests", x => x.id);
                    table.ForeignKey(
                        name: "fk_guest_invite_guests_guest_invites_guest_invite_id",
                        column: x => x.guest_invite_id,
                        principalTable: "guest_invites",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade
                    );
                }
            );

            migrationBuilder.CreateIndex(
                name: "ix_guest_invite_guests_guest_invite_id",
                table: "guest_invite_guests",
                column: "guest_invite_id"
            );

            migrationBuilder.CreateIndex(
                name: "ix_guest_invite_guests_token_hash",
                table: "guest_invite_guests",
                column: "token_hash",
                unique: true
            );

            migrationBuilder.CreateIndex(
                name: "ix_guest_invites_code",
                table: "guest_invites",
                column: "code",
                unique: true,
                filter: "revoked_at IS NULL"
            );

            migrationBuilder.CreateIndex(
                name: "ix_guest_invites_expires_at",
                table: "guest_invites",
                column: "expires_at"
            );

            migrationBuilder.CreateIndex(
                name: "ix_guest_invites_session_id_created_at",
                table: "guest_invites",
                columns: new[] { "session_id", "created_at" }
            );
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "guest_invite_guests");

            migrationBuilder.DropTable(name: "guest_invites");
        }
    }
}
