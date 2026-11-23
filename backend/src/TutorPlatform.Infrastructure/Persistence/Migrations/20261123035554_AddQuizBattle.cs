using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TutorPlatform.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddQuizBattle : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "quiz_battle_matches",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    code = table.Column<string>(
                        type: "character varying(6)",
                        maxLength: 6,
                        nullable: false
                    ),
                    subject_key = table.Column<string>(
                        type: "character varying(50)",
                        maxLength: 50,
                        nullable: true
                    ),
                    question_count = table.Column<int>(type: "integer", nullable: false),
                    status = table.Column<string>(
                        type: "character varying(32)",
                        maxLength: 32,
                        nullable: false
                    ),
                    is_public = table.Column<bool>(type: "boolean", nullable: false),
                    host_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    started_at = table.Column<DateTimeOffset>(
                        type: "timestamp with time zone",
                        nullable: true
                    ),
                    finished_at = table.Column<DateTimeOffset>(
                        type: "timestamp with time zone",
                        nullable: true
                    ),
                    end_reason = table.Column<string>(
                        type: "character varying(32)",
                        maxLength: 32,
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
                    table.PrimaryKey("pk_quiz_battle_matches", x => x.id);
                    table.CheckConstraint(
                        "ck_quiz_battle_matches_question_count",
                        "question_count >= 1 AND question_count <= 20"
                    );
                    table.ForeignKey(
                        name: "fk_quiz_battle_matches_users_host_user_id",
                        column: x => x.host_user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict
                    );
                }
            );

            migrationBuilder.CreateTable(
                name: "quiz_battle_questions",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    subject_key = table.Column<string>(
                        type: "character varying(50)",
                        maxLength: 50,
                        nullable: false
                    ),
                    grade_level_key = table.Column<string>(
                        type: "character varying(50)",
                        maxLength: 50,
                        nullable: true
                    ),
                    text = table.Column<string>(
                        type: "character varying(500)",
                        maxLength: 500,
                        nullable: false
                    ),
                    options = table.Column<string[]>(type: "text[]", nullable: false),
                    correct_index = table.Column<int>(type: "integer", nullable: false),
                    explanation = table.Column<string>(
                        type: "character varying(500)",
                        maxLength: 500,
                        nullable: false
                    ),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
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
                    table.PrimaryKey("pk_quiz_battle_questions", x => x.id);
                    table.CheckConstraint(
                        "ck_quiz_battle_questions_correct_index",
                        "correct_index >= 0 AND correct_index <= 3"
                    );
                    table.CheckConstraint(
                        "ck_quiz_battle_questions_options",
                        "cardinality(options) = 4"
                    );
                }
            );

            migrationBuilder.CreateTable(
                name: "quiz_battle_participants",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    match_id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    seat = table.Column<int>(type: "integer", nullable: false),
                    score = table.Column<int>(type: "integer", nullable: false),
                    correct_count = table.Column<int>(type: "integer", nullable: false),
                    rank = table.Column<int>(type: "integer", nullable: true),
                    is_winner = table.Column<bool>(type: "boolean", nullable: false),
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
                    table.PrimaryKey("pk_quiz_battle_participants", x => x.id);
                    table.CheckConstraint(
                        "ck_quiz_battle_participants_score",
                        "score >= 0 AND correct_count >= 0"
                    );
                    table.CheckConstraint("ck_quiz_battle_participants_seat", "seat IN (1, 2)");
                    table.ForeignKey(
                        name: "fk_quiz_battle_participants_quiz_battle_matches_match_id",
                        column: x => x.match_id,
                        principalTable: "quiz_battle_matches",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade
                    );
                    table.ForeignKey(
                        name: "fk_quiz_battle_participants_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict
                    );
                }
            );

            migrationBuilder.CreateTable(
                name: "quiz_battle_answers",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    match_id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    question_index = table.Column<int>(type: "integer", nullable: false),
                    question_id = table.Column<Guid>(type: "uuid", nullable: false),
                    choice = table.Column<int>(type: "integer", nullable: true),
                    is_correct = table.Column<bool>(type: "boolean", nullable: false),
                    points = table.Column<int>(type: "integer", nullable: false),
                    elapsed_ms = table.Column<int>(type: "integer", nullable: true),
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
                    table.PrimaryKey("pk_quiz_battle_answers", x => x.id);
                    table.CheckConstraint(
                        "ck_quiz_battle_answers_choice",
                        "choice IS NULL OR (choice >= 0 AND choice <= 3)"
                    );
                    table.ForeignKey(
                        name: "fk_quiz_battle_answers_quiz_battle_matches_match_id",
                        column: x => x.match_id,
                        principalTable: "quiz_battle_matches",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade
                    );
                    table.ForeignKey(
                        name: "fk_quiz_battle_answers_quiz_battle_questions_question_id",
                        column: x => x.question_id,
                        principalTable: "quiz_battle_questions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict
                    );
                    table.ForeignKey(
                        name: "fk_quiz_battle_answers_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict
                    );
                }
            );

            migrationBuilder.CreateIndex(
                name: "ix_quiz_battle_answers_match_id_user_id_question_index",
                table: "quiz_battle_answers",
                columns: new[] { "match_id", "user_id", "question_index" },
                unique: true
            );

            migrationBuilder.CreateIndex(
                name: "ix_quiz_battle_answers_question_id",
                table: "quiz_battle_answers",
                column: "question_id"
            );

            migrationBuilder.CreateIndex(
                name: "ix_quiz_battle_answers_user_id",
                table: "quiz_battle_answers",
                column: "user_id"
            );

            migrationBuilder.CreateIndex(
                name: "ix_quiz_battle_matches_code",
                table: "quiz_battle_matches",
                column: "code",
                unique: true
            );

            migrationBuilder.CreateIndex(
                name: "ix_quiz_battle_matches_host_user_id",
                table: "quiz_battle_matches",
                column: "host_user_id"
            );

            migrationBuilder.CreateIndex(
                name: "ix_quiz_battle_matches_status_created_at",
                table: "quiz_battle_matches",
                columns: new[] { "status", "created_at" }
            );

            migrationBuilder.CreateIndex(
                name: "ix_quiz_battle_participants_match_id_seat",
                table: "quiz_battle_participants",
                columns: new[] { "match_id", "seat" },
                unique: true
            );

            migrationBuilder.CreateIndex(
                name: "ix_quiz_battle_participants_match_id_user_id",
                table: "quiz_battle_participants",
                columns: new[] { "match_id", "user_id" },
                unique: true
            );

            migrationBuilder.CreateIndex(
                name: "ix_quiz_battle_participants_user_id_created_at",
                table: "quiz_battle_participants",
                columns: new[] { "user_id", "created_at" }
            );

            migrationBuilder.CreateIndex(
                name: "ix_quiz_battle_questions_subject_key_is_active",
                table: "quiz_battle_questions",
                columns: new[] { "subject_key", "is_active" }
            );

            migrationBuilder.CreateIndex(
                name: "ix_quiz_battle_questions_text",
                table: "quiz_battle_questions",
                column: "text",
                unique: true
            );
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "quiz_battle_answers");

            migrationBuilder.DropTable(name: "quiz_battle_participants");

            migrationBuilder.DropTable(name: "quiz_battle_questions");

            migrationBuilder.DropTable(name: "quiz_battle_matches");
        }
    }
}
