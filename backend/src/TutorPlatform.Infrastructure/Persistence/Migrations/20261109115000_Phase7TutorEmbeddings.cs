using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Pgvector;

#nullable disable

namespace TutorPlatform.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class Phase7TutorEmbeddings : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "embedding_stale",
                table: "tutor_profiles",
                type: "boolean",
                nullable: false,
                // Hồ sơ đã có (kể cả bản seed) cần được worker embed lần đầu; hồ sơ mới do domain đặt true.
                defaultValue: true
            );

            migrationBuilder.CreateTable(
                name: "tutor_profile_embeddings",
                columns: table => new
                {
                    tutor_profile_id = table.Column<Guid>(type: "uuid", nullable: false),
                    content_hash = table.Column<string>(
                        type: "character varying(64)",
                        maxLength: 64,
                        nullable: false
                    ),
                    model = table.Column<string>(
                        type: "character varying(100)",
                        maxLength: 100,
                        nullable: false
                    ),
                    updated_at = table.Column<DateTimeOffset>(
                        type: "timestamp with time zone",
                        nullable: false
                    ),
                    embedding = table.Column<Vector>(type: "vector(768)", nullable: false),
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_tutor_profile_embeddings", x => x.tutor_profile_id);
                    table.ForeignKey(
                        name: "fk_tutor_profile_embeddings_tutor_profiles_tutor_profile_id",
                        column: x => x.tutor_profile_id,
                        principalTable: "tutor_profiles",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade
                    );
                }
            );

            migrationBuilder.CreateIndex(
                name: "ix_tutor_profiles_embedding_stale",
                table: "tutor_profiles",
                column: "embedding_stale",
                filter: "embedding_stale"
            );

            migrationBuilder
                .CreateIndex(
                    name: "ix_tutor_profile_embeddings_embedding",
                    table: "tutor_profile_embeddings",
                    column: "embedding"
                )
                .Annotation("Npgsql:IndexMethod", "hnsw")
                .Annotation("Npgsql:IndexOperators", new[] { "vector_cosine_ops" })
                .Annotation("Npgsql:StorageParameter:ef_construction", 64)
                .Annotation("Npgsql:StorageParameter:m", 16);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "tutor_profile_embeddings");

            migrationBuilder.DropIndex(
                name: "ix_tutor_profiles_embedding_stale",
                table: "tutor_profiles"
            );

            migrationBuilder.DropColumn(name: "embedding_stale", table: "tutor_profiles");
        }
    }
}
