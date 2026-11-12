using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using TutorPlatform.Infrastructure.Persistence;
using TutorPlatform.IntegrationTests.Infrastructure;

namespace TutorPlatform.IntegrationTests.Persistence;

/// <summary>
/// Migration <c>Phase8DocumentUniqueSha</c>: gộp bản trùng (cùng chủ + cùng buổi + cùng SHA-256, kể cả buổi = NULL) giữ bản cũ
/// nhất, dời đoạn/trạng thái từ bản Ready sang bản giữ lại khi cần, trỏ lại bài sinh ra, rồi tạo unique index. Lùi CSDL test về
/// migration trước, nạp dữ liệu trùng bằng SQL, áp lại (luôn trả CSDL về bản mới nhất).
/// </summary>
public class DocumentDedupeMigrationTests(ApiFactory factory) : DatabaseTest(factory)
{
    private const string PreviousMigration = "20261112035052_Phase7TutorEmbeddingLease";

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Duplicates_AreMerged_KeepingOldest_ChunksMoved_StudyItemsRepointed_ThenIndexIsUnique()
    {
        var owner = await Factory.CreateUserAsync("dedupe-a@example.com", "Student");
        var other = await Factory.CreateUserAsync("dedupe-b@example.com", "Student");
        var sha = new string('a', 64);
        var shaReady = new string('b', 64);
        var shaTriple = new string('c', 64);
        var t0 = DateTimeOffset.UtcNow.AddHours(-5);

        var oldestPending = Guid.CreateVersion7();
        var newerReady = Guid.CreateVersion7();
        var oldestReady = Guid.CreateVersion7();
        var newerDup = Guid.CreateVersion7();
        var otherOwner = Guid.CreateVersion7();
        var t1 = Guid.CreateVersion7();
        var t2 = Guid.CreateVersion7();
        var t3 = Guid.CreateVersion7();
        var item = Guid.CreateVersion7();

        await using var scope = Factory.CreateScope();
        var migrator = scope
            .ServiceProvider.GetRequiredService<AppDbContext>()
            .GetService<IMigrator>();
        try
        {
            await migrator.MigrateAsync(PreviousMigration, Ct);
            NpgsqlConnection.ClearAllPools();

            // Nhóm 1 (buổi = NULL): bản cũ nhất Pending, bản mới hơn Ready có 2 đoạn => đoạn dời sang bản cũ nhất.
            await InsertDocAsync(oldestPending, owner, sha, "Pending", t0);
            await InsertDocAsync(newerReady, owner, sha, "Ready", t0.AddMinutes(1), 2);
            await InsertChunkAsync(newerReady, owner, 0);
            await InsertChunkAsync(newerReady, owner, 1);
            // Nhóm 2: bản cũ nhất đã Ready có 1 đoạn; bản trùng có 1 đoạn => bản trùng bị xoá, đoạn bản giữ lại nguyên.
            await InsertDocAsync(oldestReady, owner, shaReady, "Ready", t0, 1);
            await InsertChunkAsync(oldestReady, owner, 0);
            await InsertDocAsync(newerDup, owner, shaReady, "Ready", t0.AddMinutes(1), 1);
            await InsertChunkAsync(newerDup, owner, 0);
            // Cùng nội dung nhưng khác chủ: không phải trùng.
            await InsertDocAsync(otherOwner, other, sha, "Pending", t0);
            // Nhóm 3: ba bản.
            await InsertDocAsync(t1, owner, shaTriple, "Failed", t0);
            await InsertDocAsync(t2, owner, shaTriple, "Pending", t0.AddMinutes(1));
            await InsertDocAsync(t3, owner, shaTriple, "Pending", t0.AddMinutes(2));
            // Bài sinh ra tham chiếu bản trùng (giữ thứ tự, bỏ lặp).
            await ExecuteAsync(
                $"""
                INSERT INTO ai_study_items (id, booking_id, created_at, kind, model, owner_id, payload, prompt_version,
                    schema_version, shared_with_booking, source_document_ids, title)
                VALUES ('{item}', NULL, now(), 'Quiz', 'm', '{owner}', '[]'::jsonb, 'v1', 1, false,
                    ARRAY['{newerReady}','{t3}','{t2}']::uuid[], 'Bài')
                """
            );

            await migrator.MigrateAsync(cancellationToken: Ct);
            NpgsqlConnection.ClearAllPools();

            (await ScalarAsync<long>("SELECT count(*) FROM learning_documents")).ShouldBe(4);
            (
                await ScalarAsync<long>(
                    $"SELECT count(*) FROM learning_documents WHERE id IN ('{oldestPending}','{oldestReady}','{t1}','{otherOwner}')"
                )
            ).ShouldBe(4);

            // Đoạn dời sang bản giữ lại; trạng thái/chunk_count lấy từ bản Ready.
            (
                await ScalarAsync<long>(
                    $"SELECT count(*) FROM document_chunks WHERE document_id = '{oldestPending}'"
                )
            ).ShouldBe(2);
            (
                await ScalarAsync<string>(
                    $"SELECT status FROM learning_documents WHERE id = '{oldestPending}'"
                )
            ).ShouldBe("Ready");
            (
                await ScalarAsync<int>(
                    $"SELECT chunk_count FROM learning_documents WHERE id = '{oldestPending}'"
                )
            ).ShouldBe(2);
            // Bản cũ nhất đã Ready: đoạn nguyên vẹn, không nhân đôi.
            (
                await ScalarAsync<long>(
                    $"SELECT count(*) FROM document_chunks WHERE document_id = '{oldestReady}'"
                )
            ).ShouldBe(1);
            (await ScalarAsync<long>("SELECT count(*) FROM document_chunks")).ShouldBe(3);
            // Bài sinh ra: trỏ bản giữ lại, đúng thứ tự, không lặp.
            (
                await ScalarAsync<string>(
                    $"SELECT array_to_string(source_document_ids, ',') FROM ai_study_items WHERE id = '{item}'"
                )
            ).ShouldBe($"{oldestPending},{t1}");

            // Index unique NULLS NOT DISTINCT: thêm bản trùng với booking_id NULL phải bị từ chối.
            var violation = await Should.ThrowAsync<PostgresException>(() =>
                InsertDocAsync(Guid.CreateVersion7(), owner, sha, "Pending", t0)
            );
            violation.SqlState.ShouldBe(PostgresErrorCodes.UniqueViolation);
        }
        finally
        {
            await migrator.MigrateAsync(cancellationToken: Ct);
            NpgsqlConnection.ClearAllPools();
        }
    }

    private Task InsertDocAsync(
        Guid id,
        Guid ownerId,
        string sha,
        string status,
        DateTimeOffset createdAt,
        int chunkCount = 0
    ) =>
        ExecuteAsync(
            $"""
            INSERT INTO learning_documents (id, owner_id, booking_id, kind, title, size_bytes, sha256, status, page_count,
                chunk_count, attempts, next_attempt_at, created_at, note_text)
            VALUES ('{id}', '{ownerId}', NULL, 'Note', 'T', 10, '{sha}', '{status}', 0, {chunkCount}, 0, now(),
                '{createdAt:O}', 'x')
            """
        );

    private Task InsertChunkAsync(Guid documentId, Guid ownerId, int ordinal) =>
        ExecuteAsync(
            $"""
            INSERT INTO document_chunks (id, booking_id, char_count, content, created_at, document_id, embedding, ordinal,
                owner_id, page, section, suspicious)
            VALUES ('{Guid.CreateVersion7()}', NULL, 1, 'x', now(), '{documentId}',
                array_fill(0.1::real, ARRAY[768])::vector, {ordinal}, '{ownerId}', NULL, NULL, false)
            """
        );

    private async Task ExecuteAsync(string sql)
    {
        await using var connection = new NpgsqlConnection(Factory.ConnectionString);
        await connection.OpenAsync(Ct);
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync(Ct);
    }

    private async Task<T> ScalarAsync<T>(string sql)
    {
        await using var connection = new NpgsqlConnection(Factory.ConnectionString);
        await connection.OpenAsync(Ct);
        await using var command = new NpgsqlCommand(sql, connection);
        return (T)(await command.ExecuteScalarAsync(Ct))!;
    }
}
