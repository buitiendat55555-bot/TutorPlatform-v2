using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TutorPlatform.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class Phase2TutorBusiness : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "intro_video_url",
                table: "tutor_profiles",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true
            );

            migrationBuilder.AddColumn<decimal>(
                name: "rating_average",
                table: "tutor_profiles",
                type: "numeric(3,2)",
                precision: 3,
                scale: 2,
                nullable: false,
                defaultValue: 0m
            );

            migrationBuilder.AddColumn<int>(
                name: "review_count",
                table: "tutor_profiles",
                type: "integer",
                nullable: false,
                defaultValue: 0
            );

            migrationBuilder.CreateTable(
                name: "bookings",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    student_id = table.Column<Guid>(type: "uuid", nullable: false),
                    tutor_profile_id = table.Column<Guid>(type: "uuid", nullable: false),
                    subject_id = table.Column<Guid>(type: "uuid", nullable: false),
                    grade_level_id = table.Column<Guid>(type: "uuid", nullable: false),
                    type = table.Column<string>(
                        type: "character varying(32)",
                        maxLength: 32,
                        nullable: false
                    ),
                    mode = table.Column<string>(
                        type: "character varying(32)",
                        maxLength: 32,
                        nullable: false
                    ),
                    status = table.Column<string>(
                        type: "character varying(32)",
                        maxLength: 32,
                        nullable: false
                    ),
                    hourly_rate = table.Column<decimal>(
                        type: "numeric(18,2)",
                        precision: 18,
                        scale: 2,
                        nullable: false
                    ),
                    total_amount = table.Column<decimal>(
                        type: "numeric(18,2)",
                        precision: 18,
                        scale: 2,
                        nullable: false
                    ),
                    rejection_reason = table.Column<string>(
                        type: "character varying(1000)",
                        maxLength: 1000,
                        nullable: true
                    ),
                    cancel_reason = table.Column<string>(
                        type: "character varying(1000)",
                        maxLength: 1000,
                        nullable: true
                    ),
                    cancelled_by = table.Column<string>(
                        type: "character varying(32)",
                        maxLength: 32,
                        nullable: true
                    ),
                    cancelled_at = table.Column<DateTimeOffset>(
                        type: "timestamp with time zone",
                        nullable: true
                    ),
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
                    table.PrimaryKey("pk_bookings", x => x.id);
                    table.ForeignKey(
                        name: "fk_bookings_grade_levels_grade_level_id",
                        column: x => x.grade_level_id,
                        principalTable: "grade_levels",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict
                    );
                    table.ForeignKey(
                        name: "fk_bookings_subjects_subject_id",
                        column: x => x.subject_id,
                        principalTable: "subjects",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict
                    );
                    table.ForeignKey(
                        name: "fk_bookings_tutor_profiles_tutor_profile_id",
                        column: x => x.tutor_profile_id,
                        principalTable: "tutor_profiles",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict
                    );
                    table.ForeignKey(
                        name: "fk_bookings_users_student_id",
                        column: x => x.student_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict
                    );
                }
            );

            migrationBuilder.CreateTable(
                name: "tutor_availabilities",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tutor_profile_id = table.Column<Guid>(type: "uuid", nullable: false),
                    day_of_week = table.Column<int>(type: "integer", nullable: false),
                    start_time = table.Column<TimeOnly>(
                        type: "time without time zone",
                        nullable: false
                    ),
                    end_time = table.Column<TimeOnly>(
                        type: "time without time zone",
                        nullable: false
                    ),
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_tutor_availabilities", x => x.id);
                    table.CheckConstraint(
                        "ck_tutor_availabilities_day_of_week",
                        "day_of_week BETWEEN 0 AND 6"
                    );
                    table.CheckConstraint(
                        "ck_tutor_availabilities_time_range",
                        "start_time < end_time"
                    );
                    table.ForeignKey(
                        name: "fk_tutor_availabilities_tutor_profiles_tutor_profile_id",
                        column: x => x.tutor_profile_id,
                        principalTable: "tutor_profiles",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade
                    );
                }
            );

            migrationBuilder.CreateTable(
                name: "tutor_certificates",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tutor_profile_id = table.Column<Guid>(type: "uuid", nullable: false),
                    title = table.Column<string>(
                        type: "character varying(200)",
                        maxLength: 200,
                        nullable: false
                    ),
                    storage_key = table.Column<string>(
                        type: "character varying(200)",
                        maxLength: 200,
                        nullable: false
                    ),
                    file_name = table.Column<string>(
                        type: "character varying(255)",
                        maxLength: 255,
                        nullable: false
                    ),
                    content_type = table.Column<string>(
                        type: "character varying(100)",
                        maxLength: 100,
                        nullable: false
                    ),
                    size_bytes = table.Column<long>(type: "bigint", nullable: false),
                    uploaded_at = table.Column<DateTimeOffset>(
                        type: "timestamp with time zone",
                        nullable: false
                    ),
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_tutor_certificates", x => x.id);
                    table.ForeignKey(
                        name: "fk_tutor_certificates_tutor_profiles_tutor_profile_id",
                        column: x => x.tutor_profile_id,
                        principalTable: "tutor_profiles",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade
                    );
                }
            );

            migrationBuilder.CreateTable(
                name: "booking_sessions",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    booking_id = table.Column<Guid>(type: "uuid", nullable: false),
                    tutor_profile_id = table.Column<Guid>(type: "uuid", nullable: false),
                    starts_at = table.Column<DateTimeOffset>(
                        type: "timestamp with time zone",
                        nullable: false
                    ),
                    ends_at = table.Column<DateTimeOffset>(
                        type: "timestamp with time zone",
                        nullable: false
                    ),
                    amount = table.Column<decimal>(
                        type: "numeric(18,2)",
                        precision: 18,
                        scale: 2,
                        nullable: false
                    ),
                    status = table.Column<string>(
                        type: "character varying(32)",
                        maxLength: 32,
                        nullable: false
                    ),
                    meeting_url = table.Column<string>(
                        type: "character varying(500)",
                        maxLength: 500,
                        nullable: true
                    ),
                    reminder_sent = table.Column<bool>(type: "boolean", nullable: false),
                    completed_at = table.Column<DateTimeOffset>(
                        type: "timestamp with time zone",
                        nullable: true
                    ),
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_booking_sessions", x => x.id);
                    table.CheckConstraint("ck_booking_sessions_time_range", "starts_at < ends_at");
                    table.ForeignKey(
                        name: "fk_booking_sessions_bookings_booking_id",
                        column: x => x.booking_id,
                        principalTable: "bookings",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade
                    );
                    table.ForeignKey(
                        name: "fk_booking_sessions_tutor_profiles_tutor_profile_id",
                        column: x => x.tutor_profile_id,
                        principalTable: "tutor_profiles",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict
                    );
                }
            );

            migrationBuilder.CreateTable(
                name: "reviews",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    booking_id = table.Column<Guid>(type: "uuid", nullable: false),
                    student_id = table.Column<Guid>(type: "uuid", nullable: false),
                    tutor_profile_id = table.Column<Guid>(type: "uuid", nullable: false),
                    rating = table.Column<int>(type: "integer", nullable: false),
                    comment = table.Column<string>(
                        type: "character varying(2000)",
                        maxLength: 2000,
                        nullable: true
                    ),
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
                    table.PrimaryKey("pk_reviews", x => x.id);
                    table.CheckConstraint("ck_reviews_rating", "rating BETWEEN 1 AND 5");
                    table.ForeignKey(
                        name: "fk_reviews_bookings_booking_id",
                        column: x => x.booking_id,
                        principalTable: "bookings",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict
                    );
                    table.ForeignKey(
                        name: "fk_reviews_tutor_profiles_tutor_profile_id",
                        column: x => x.tutor_profile_id,
                        principalTable: "tutor_profiles",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict
                    );
                    table.ForeignKey(
                        name: "fk_reviews_users_student_id",
                        column: x => x.student_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict
                    );
                }
            );

            migrationBuilder.CreateIndex(
                name: "ix_tutor_profiles_hourly_rate",
                table: "tutor_profiles",
                column: "hourly_rate"
            );

            migrationBuilder.CreateIndex(
                name: "ix_tutor_profiles_rating_average",
                table: "tutor_profiles",
                column: "rating_average"
            );

            migrationBuilder.CreateIndex(
                name: "ix_booking_sessions_booking_id",
                table: "booking_sessions",
                column: "booking_id"
            );

            migrationBuilder.CreateIndex(
                name: "ix_booking_sessions_starts_at_scheduled",
                table: "booking_sessions",
                column: "starts_at",
                filter: "status = 'Scheduled'"
            );

            migrationBuilder.CreateIndex(
                name: "ix_booking_sessions_tutor_profile_id",
                table: "booking_sessions",
                column: "tutor_profile_id"
            );

            migrationBuilder.CreateIndex(
                name: "ix_bookings_grade_level_id",
                table: "bookings",
                column: "grade_level_id"
            );

            migrationBuilder.CreateIndex(
                name: "ix_bookings_status",
                table: "bookings",
                column: "status"
            );

            migrationBuilder.CreateIndex(
                name: "ix_bookings_student_id_status",
                table: "bookings",
                columns: new[] { "student_id", "status" }
            );

            migrationBuilder.CreateIndex(
                name: "ix_bookings_subject_id",
                table: "bookings",
                column: "subject_id"
            );

            migrationBuilder.CreateIndex(
                name: "ix_bookings_tutor_profile_id_status",
                table: "bookings",
                columns: new[] { "tutor_profile_id", "status" }
            );

            migrationBuilder.CreateIndex(
                name: "ix_reviews_booking_id",
                table: "reviews",
                column: "booking_id",
                unique: true
            );

            migrationBuilder.CreateIndex(
                name: "ix_reviews_student_id",
                table: "reviews",
                column: "student_id"
            );

            migrationBuilder.CreateIndex(
                name: "ix_reviews_tutor_profile_id_created_at",
                table: "reviews",
                columns: new[] { "tutor_profile_id", "created_at" }
            );

            migrationBuilder.CreateIndex(
                name: "ix_tutor_availabilities_tutor_profile_id_day_of_week",
                table: "tutor_availabilities",
                columns: new[] { "tutor_profile_id", "day_of_week" }
            );

            migrationBuilder.CreateIndex(
                name: "ix_tutor_certificates_storage_key",
                table: "tutor_certificates",
                column: "storage_key",
                unique: true
            );

            migrationBuilder.CreateIndex(
                name: "ix_tutor_certificates_tutor_profile_id",
                table: "tutor_certificates",
                column: "tutor_profile_id"
            );

            // D1: chống đặt trùng giờ ở mức CSDL — hai buổi Scheduled của cùng gia sư không được chồng khoảng
            // [starts_at, ends_at). Npgsql EF Core chưa có API cho exclusion constraint nên viết SQL ở đây;
            // btree_gist cho phép dùng toán tử "=" trên uuid trong index GiST. Vi phạm → SQLSTATE 23P01.
            migrationBuilder.Sql("CREATE EXTENSION IF NOT EXISTS btree_gist;");
            migrationBuilder.Sql(
                """
                ALTER TABLE booking_sessions
                    ADD CONSTRAINT ex_booking_sessions_tutor_no_overlap
                    EXCLUDE USING gist (
                        tutor_profile_id WITH =,
                        tstzrange(starts_at, ends_at, '[)') WITH &&
                    )
                    WHERE (status = 'Scheduled');
                """
            );
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                "ALTER TABLE booking_sessions DROP CONSTRAINT IF EXISTS ex_booking_sessions_tutor_no_overlap;"
            );
            migrationBuilder.Sql("DROP EXTENSION IF EXISTS btree_gist;");

            migrationBuilder.DropTable(name: "booking_sessions");

            migrationBuilder.DropTable(name: "reviews");

            migrationBuilder.DropTable(name: "tutor_availabilities");

            migrationBuilder.DropTable(name: "tutor_certificates");

            migrationBuilder.DropTable(name: "bookings");

            migrationBuilder.DropIndex(
                name: "ix_tutor_profiles_hourly_rate",
                table: "tutor_profiles"
            );

            migrationBuilder.DropIndex(
                name: "ix_tutor_profiles_rating_average",
                table: "tutor_profiles"
            );

            migrationBuilder.DropColumn(name: "intro_video_url", table: "tutor_profiles");

            migrationBuilder.DropColumn(name: "rating_average", table: "tutor_profiles");

            migrationBuilder.DropColumn(name: "review_count", table: "tutor_profiles");
        }
    }
}
