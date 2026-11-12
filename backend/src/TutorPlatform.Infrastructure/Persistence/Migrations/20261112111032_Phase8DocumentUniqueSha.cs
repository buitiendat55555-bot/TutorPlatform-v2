using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TutorPlatform.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class Phase8DocumentUniqueSha : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Gộp bản trùng (cùng chủ + cùng buổi học + cùng SHA-256) TRƯỚC khi tạo unique index; giữ bản cũ nhất.
            // - Nếu bản giữ lại chưa Ready mà có bản trùng Ready: dời đoạn (chunk) và trạng thái xử lý sang bản giữ lại.
            // - Bài sinh ra (ai_study_items.source_document_ids) trỏ lại bản giữ lại.
            // - Bản trùng còn lại bị xoá (đoạn của chúng xoá theo khoá ngoại CASCADE). Tệp vật lý của bản trùng không xoá được
            //   bằng SQL nên thành tệp mồ côi (vô hại, dọn bằng tay nếu cần).
            migrationBuilder.Sql(
                """
                CREATE TEMP TABLE _doc_dups AS
                SELECT id AS dup_id, keep_id
                FROM (
                    SELECT id,
                           row_number() OVER w AS rn,
                           first_value(id) OVER w AS keep_id
                    FROM learning_documents
                    WINDOW w AS (PARTITION BY owner_id, booking_id, sha256 ORDER BY created_at, id)
                ) t
                WHERE rn > 1;

                CREATE TEMP TABLE _doc_donor AS
                SELECT DISTINCT ON (d.keep_id) d.keep_id, d.dup_id AS donor_id
                FROM _doc_dups d
                JOIN learning_documents dup ON dup.id = d.dup_id AND dup.status = 'Ready'
                JOIN learning_documents keep ON keep.id = d.keep_id AND keep.status <> 'Ready'
                ORDER BY d.keep_id, dup.created_at, dup.id;

                DELETE FROM document_chunks c USING _doc_donor o WHERE c.document_id = o.keep_id;
                UPDATE document_chunks c SET document_id = o.keep_id FROM _doc_donor o WHERE c.document_id = o.donor_id;
                UPDATE learning_documents k
                SET status = s.status, error_code = s.error_code, page_count = s.page_count, chunk_count = s.chunk_count,
                    attempts = s.attempts, processing_started_at = s.processing_started_at, processed_at = s.processed_at
                FROM _doc_donor o JOIN learning_documents s ON s.id = o.donor_id
                WHERE k.id = o.keep_id;

                UPDATE ai_study_items si
                SET source_document_ids = ARRAY(
                    SELECT v FROM (
                        SELECT coalesce(m.keep_id, x.id) AS v, min(x.ord) AS ord
                        FROM unnest(si.source_document_ids) WITH ORDINALITY AS x(id, ord)
                        LEFT JOIN _doc_dups m ON m.dup_id = x.id
                        GROUP BY 1
                    ) q ORDER BY ord)
                WHERE si.source_document_ids && ARRAY(SELECT dup_id FROM _doc_dups);

                DELETE FROM learning_documents d USING _doc_dups m WHERE d.id = m.dup_id;

                DROP TABLE _doc_donor;
                DROP TABLE _doc_dups;
                """
            );

            migrationBuilder.DropIndex(
                name: "ix_learning_documents_owner_id_sha256",
                table: "learning_documents"
            );

            migrationBuilder
                .CreateIndex(
                    name: "ix_learning_documents_owner_id_booking_id_sha256",
                    table: "learning_documents",
                    columns: new[] { "owner_id", "booking_id", "sha256" },
                    unique: true
                )
                .Annotation("Npgsql:NullsDistinct", false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_learning_documents_owner_id_booking_id_sha256",
                table: "learning_documents"
            );

            migrationBuilder.CreateIndex(
                name: "ix_learning_documents_owner_id_sha256",
                table: "learning_documents",
                columns: new[] { "owner_id", "sha256" }
            );
        }
    }
}
