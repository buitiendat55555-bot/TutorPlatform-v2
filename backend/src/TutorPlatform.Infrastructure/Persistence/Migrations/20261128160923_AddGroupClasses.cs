using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TutorPlatform.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddGroupClasses : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<Guid>(
                name: "booking_session_id",
                table: "whiteboard_snapshots",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid"
            );

            migrationBuilder.AddColumn<Guid>(
                name: "group_class_id",
                table: "whiteboard_snapshots",
                type: "uuid",
                nullable: true
            );

            migrationBuilder.AlterColumn<Guid>(
                name: "booking_session_id",
                table: "lecture_segments",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid"
            );

            migrationBuilder.AddColumn<Guid>(
                name: "group_class_id",
                table: "lecture_segments",
                type: "uuid",
                nullable: true
            );

            migrationBuilder.CreateTable(
                name: "group_classes",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tutor_profile_id = table.Column<Guid>(type: "uuid", nullable: false),
                    tutor_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    subject_id = table.Column<Guid>(type: "uuid", nullable: false),
                    title = table.Column<string>(
                        type: "character varying(120)",
                        maxLength: 120,
                        nullable: false
                    ),
                    description = table.Column<string>(
                        type: "character varying(1000)",
                        maxLength: 1000,
                        nullable: true
                    ),
                    starts_at = table.Column<DateTimeOffset>(
                        type: "timestamp with time zone",
                        nullable: false
                    ),
                    ends_at = table.Column<DateTimeOffset>(
                        type: "timestamp with time zone",
                        nullable: false
                    ),
                    capacity = table.Column<int>(type: "integer", nullable: false),
                    price_per_student = table.Column<decimal>(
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
                    cancelled_at = table.Column<DateTimeOffset>(
                        type: "timestamp with time zone",
                        nullable: true
                    ),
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
                    table.PrimaryKey("pk_group_classes", x => x.id);
                    table.CheckConstraint("ck_group_classes_capacity", "capacity BETWEEN 2 AND 4");
                    table.CheckConstraint(
                        "ck_group_classes_price",
                        "price_per_student >= 0 AND price_per_student <= 5000000"
                    );
                    table.CheckConstraint("ck_group_classes_time", "ends_at > starts_at");
                    table.ForeignKey(
                        name: "fk_group_classes_subjects_subject_id",
                        column: x => x.subject_id,
                        principalTable: "subjects",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict
                    );
                    table.ForeignKey(
                        name: "fk_group_classes_tutor_profiles_tutor_profile_id",
                        column: x => x.tutor_profile_id,
                        principalTable: "tutor_profiles",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict
                    );
                    table.ForeignKey(
                        name: "fk_group_classes_users_tutor_user_id",
                        column: x => x.tutor_user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict
                    );
                }
            );

            migrationBuilder.CreateTable(
                name: "group_class_enrollments",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    group_class_id = table.Column<Guid>(type: "uuid", nullable: false),
                    student_id = table.Column<Guid>(type: "uuid", nullable: false),
                    status = table.Column<string>(
                        type: "character varying(32)",
                        maxLength: 32,
                        nullable: false
                    ),
                    created_at = table.Column<DateTimeOffset>(
                        type: "timestamp with time zone",
                        nullable: false
                    ),
                    cancelled_at = table.Column<DateTimeOffset>(
                        type: "timestamp with time zone",
                        nullable: true
                    ),
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_group_class_enrollments", x => x.id);
                    table.ForeignKey(
                        name: "fk_group_class_enrollments_group_classes_group_class_id",
                        column: x => x.group_class_id,
                        principalTable: "group_classes",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade
                    );
                    table.ForeignKey(
                        name: "fk_group_class_enrollments_users_student_id",
                        column: x => x.student_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict
                    );
                }
            );

            migrationBuilder.CreateIndex(
                name: "ix_whiteboard_snapshots_group_class_id_created_at",
                table: "whiteboard_snapshots",
                columns: new[] { "group_class_id", "created_at" }
            );

            migrationBuilder.AddCheckConstraint(
                name: "ck_whiteboard_snapshots_room",
                table: "whiteboard_snapshots",
                sql: "num_nonnulls(booking_session_id, group_class_id) = 1"
            );

            migrationBuilder.CreateIndex(
                name: "ix_lecture_segments_group_class_id_started_at",
                table: "lecture_segments",
                columns: new[] { "group_class_id", "started_at" }
            );

            migrationBuilder.AddCheckConstraint(
                name: "ck_lecture_segments_room",
                table: "lecture_segments",
                sql: "num_nonnulls(booking_session_id, group_class_id) = 1"
            );

            migrationBuilder.CreateIndex(
                name: "ix_group_class_enrollments_group_class_id_student_id",
                table: "group_class_enrollments",
                columns: new[] { "group_class_id", "student_id" },
                unique: true
            );

            migrationBuilder.CreateIndex(
                name: "ix_group_class_enrollments_student_id",
                table: "group_class_enrollments",
                column: "student_id"
            );

            migrationBuilder.CreateIndex(
                name: "ix_group_classes_status_starts_at",
                table: "group_classes",
                columns: new[] { "status", "starts_at" }
            );

            migrationBuilder.CreateIndex(
                name: "ix_group_classes_subject_id",
                table: "group_classes",
                column: "subject_id"
            );

            migrationBuilder.CreateIndex(
                name: "ix_group_classes_tutor_profile_id_starts_at",
                table: "group_classes",
                columns: new[] { "tutor_profile_id", "starts_at" }
            );

            migrationBuilder.CreateIndex(
                name: "ix_group_classes_tutor_user_id",
                table: "group_classes",
                column: "tutor_user_id"
            );

            migrationBuilder.AddForeignKey(
                name: "fk_lecture_segments_group_classes_group_class_id",
                table: "lecture_segments",
                column: "group_class_id",
                principalTable: "group_classes",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade
            );

            migrationBuilder.AddForeignKey(
                name: "fk_whiteboard_snapshots_group_classes_group_class_id",
                table: "whiteboard_snapshots",
                column: "group_class_id",
                principalTable: "group_classes",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict
            );
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_lecture_segments_group_classes_group_class_id",
                table: "lecture_segments"
            );

            migrationBuilder.DropForeignKey(
                name: "fk_whiteboard_snapshots_group_classes_group_class_id",
                table: "whiteboard_snapshots"
            );

            migrationBuilder.DropTable(name: "group_class_enrollments");

            migrationBuilder.DropTable(name: "group_classes");

            migrationBuilder.DropIndex(
                name: "ix_whiteboard_snapshots_group_class_id_created_at",
                table: "whiteboard_snapshots"
            );

            migrationBuilder.DropCheckConstraint(
                name: "ck_whiteboard_snapshots_room",
                table: "whiteboard_snapshots"
            );

            migrationBuilder.DropIndex(
                name: "ix_lecture_segments_group_class_id_started_at",
                table: "lecture_segments"
            );

            migrationBuilder.DropCheckConstraint(
                name: "ck_lecture_segments_room",
                table: "lecture_segments"
            );

            migrationBuilder.DropColumn(name: "group_class_id", table: "whiteboard_snapshots");

            migrationBuilder.DropColumn(name: "group_class_id", table: "lecture_segments");

            migrationBuilder.AlterColumn<Guid>(
                name: "booking_session_id",
                table: "whiteboard_snapshots",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true
            );

            migrationBuilder.AlterColumn<Guid>(
                name: "booking_session_id",
                table: "lecture_segments",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true
            );
        }
    }
}
