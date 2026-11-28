using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TutorPlatform.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddLectureSegments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "lecture_segments",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    booking_session_id = table.Column<Guid>(type: "uuid", nullable: false),
                    speaker_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    started_at = table.Column<DateTimeOffset>(
                        type: "timestamp with time zone",
                        nullable: false
                    ),
                    ended_at = table.Column<DateTimeOffset>(
                        type: "timestamp with time zone",
                        nullable: false
                    ),
                    text = table.Column<string>(
                        type: "character varying(4000)",
                        maxLength: 4000,
                        nullable: false
                    ),
                    created_at = table.Column<DateTimeOffset>(
                        type: "timestamp with time zone",
                        nullable: false
                    ),
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_lecture_segments", x => x.id);
                    table.CheckConstraint("ck_lecture_segments_time", "ended_at > started_at");
                    table.ForeignKey(
                        name: "fk_lecture_segments_booking_sessions_booking_session_id",
                        column: x => x.booking_session_id,
                        principalTable: "booking_sessions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade
                    );
                    table.ForeignKey(
                        name: "fk_lecture_segments_users_speaker_user_id",
                        column: x => x.speaker_user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict
                    );
                }
            );

            migrationBuilder.CreateIndex(
                name: "ix_lecture_segments_booking_session_id_started_at",
                table: "lecture_segments",
                columns: new[] { "booking_session_id", "started_at" }
            );

            migrationBuilder.CreateIndex(
                name: "ix_lecture_segments_created_at",
                table: "lecture_segments",
                column: "created_at"
            );

            migrationBuilder.CreateIndex(
                name: "ix_lecture_segments_speaker_user_id",
                table: "lecture_segments",
                column: "speaker_user_id"
            );
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "lecture_segments");
        }
    }
}
