using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using TutorPlatform.Infrastructure.Persistence;
using TutorPlatform.IntegrationTests.Infrastructure;

namespace TutorPlatform.IntegrationTests.Persistence;

[Collection(DatabaseTestGroup.Name)]
public class MigrationTests(ApiFactory factory)
{
    [Fact]
    public async Task Startup_AppliesAllMigrations()
    {
        await using var scope = factory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var ct = TestContext.Current.CancellationToken;

        var pending = await db.Database.GetPendingMigrationsAsync(ct);
        var applied = await db.Database.GetAppliedMigrationsAsync(ct);

        pending.ShouldBeEmpty();
        applied.ShouldContain(m => m.EndsWith("_InitialSchema", StringComparison.Ordinal));
        applied.ShouldContain(m => m.EndsWith("_UniqueNormalizedEmail", StringComparison.Ordinal));
        applied.ShouldContain(m => m.EndsWith("_Phase2TutorBusiness", StringComparison.Ordinal));
        applied.ShouldContain(m => m.EndsWith("_Phase4Realtime", StringComparison.Ordinal));
        applied.ShouldContain(m =>
            m.EndsWith("_Phase7LearningDocuments", StringComparison.Ordinal)
        );
    }

    [Fact]
    public async Task Model_HasNoChangesMissingFromMigrations()
    {
        await using var scope = factory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        db.Database.HasPendingModelChanges().ShouldBeFalse();
    }

    [Fact]
    public async Task Database_HasVectorExtension()
    {
        var extensions = await QueryStringsAsync("SELECT extname FROM pg_extension");

        extensions.ShouldContain("vector");
        // Exclusion constraint chống trùng giờ (D1) cần "=" trên uuid trong GiST.
        extensions.ShouldContain("btree_gist");
    }

    [Fact]
    public async Task DocumentChunks_HasHnswCosineIndex_OnEmbeddingColumn()
    {
        var definitions = await QueryStringsAsync(
            "SELECT indexdef FROM pg_indexes WHERE tablename = 'document_chunks'"
        );

        definitions.ShouldContain(d =>
            d.Contains("USING hnsw", StringComparison.Ordinal)
            && d.Contains("(embedding vector_cosine_ops)", StringComparison.Ordinal)
            && d.Contains("m='16'", StringComparison.Ordinal)
            && d.Contains("ef_construction='64'", StringComparison.Ordinal)
        );
    }

    [Fact]
    public async Task TutorProfileEmbeddings_HasHnswCosineIndex_AndStaleFlagDefaultsToTrue()
    {
        var definitions = await QueryStringsAsync(
            "SELECT indexdef FROM pg_indexes WHERE tablename = 'tutor_profile_embeddings'"
        );
        var stale = await QueryStringsAsync(
            "SELECT column_default FROM information_schema.columns WHERE table_name = 'tutor_profiles' AND column_name = 'embedding_stale'"
        );

        definitions.ShouldContain(d =>
            d.Contains("USING hnsw", StringComparison.Ordinal)
            && d.Contains("(embedding vector_cosine_ops)", StringComparison.Ordinal)
        );
        stale.ShouldBe(["true"]);
    }

    [Fact]
    public async Task Database_HasSnakeCaseTables_IncludingRenamedIdentityTables()
    {
        var tables = await QueryStringsAsync(
            "SELECT table_name FROM information_schema.tables WHERE table_schema = 'public'"
        );

        tables.ShouldBe(
            [
                "__EFMigrationsHistory",
                "ai_conversations",
                "assignments",
                "ai_messages",
                "ai_quiz_attempts",
                "ai_study_items",
                "ai_usage_daily",
                "blog_posts",
                "booking_sessions",
                "bookings",
                "chat_attachments",
                "coupon_redemptions",
                "coupons",
                "conversation_participants",
                "conversations",
                "device_tokens",
                "document_chunks",
                "focus_sessions",
                "grade_levels",
                "group_class_enrollments",
                "group_classes",
                "guest_invite_guests",
                "guest_invites",
                "learning_documents",
                "lecture_segments",
                "ledger_accounts",
                "ledger_entries",
                "ledger_journals",
                "messages",
                "notifications",
                "payments",
                "refresh_tokens",
                "reviews",
                "role_claims",
                "roles",
                "session_disputes",
                "stored_files",
                "student_profiles",
                "subjects",
                "tutor_availabilities",
                "tutor_certificates",
                "quiz_battle_answers",
                "quiz_battle_matches",
                "quiz_battle_participants",
                "quiz_battle_questions",
                "tutor_profile_embeddings",
                "tutor_profiles",
                "tutor_subjects",
                "user_claims",
                "user_logins",
                "user_roles",
                "user_badges",
                "user_tokens",
                "users",
                "whiteboard_snapshots",
                "withdrawals",
                "xp_events",
            ],
            ignoreOrder: true
        );
    }

    [Theory]
    [InlineData("tutor_profiles", "hourly_rate", "numeric(18,2)")]
    [InlineData("tutor_profiles", "rating_average", "numeric(3,2)")]
    [InlineData("bookings", "hourly_rate", "numeric(18,2)")]
    [InlineData("bookings", "total_amount", "numeric(18,2)")]
    [InlineData("ledger_accounts", "balance", "numeric(18,2)")]
    [InlineData("ledger_entries", "amount", "numeric(18,2)")]
    [InlineData("ledger_entries", "balance_after", "numeric(18,2)")]
    [InlineData("payments", "amount", "numeric(18,2)")]
    [InlineData("withdrawals", "amount", "numeric(18,2)")]
    [InlineData("booking_sessions", "amount", "numeric(18,2)")]
    public async Task MoneyAndRating_AreNumeric(string table, string column, string expected)
    {
        var columns = await QueryStringsAsync(
            """
            SELECT data_type || '(' || numeric_precision || ',' || numeric_scale || ')'
            FROM information_schema.columns
            WHERE table_name = @table AND column_name = @column
            """,
            ("table", table),
            ("column", column)
        );

        columns.ShouldBe([expected]);
    }

    [Theory]
    [InlineData("start_time")]
    [InlineData("end_time")]
    public async Task Availability_TimesAreTimeColumns(string column)
    {
        var types = await QueryStringsAsync(
            """
            SELECT data_type FROM information_schema.columns
            WHERE table_name = 'tutor_availabilities' AND column_name = @column
            """,
            ("column", column)
        );

        types.ShouldBe(["time without time zone"]);
    }

    [Fact]
    public async Task BookingSessions_HasExclusionConstraint_OnScheduledTutorTimeRange()
    {
        var definitions = await QueryStringsAsync(
            """
            SELECT pg_get_constraintdef(oid) FROM pg_constraint
            WHERE conname = 'ex_booking_sessions_tutor_no_overlap' AND contype = 'x'
            """
        );

        var definition = definitions.ShouldHaveSingleItem();
        definition.ShouldContain("EXCLUDE USING gist");
        definition.ShouldContain("tutor_profile_id WITH =");
        definition.ShouldContain("tstzrange(starts_at, ends_at");
        definition.ShouldContain("'Scheduled'");
    }

    [Fact]
    public async Task BookingSessions_HasPartialIndexOnScheduledStartsAt()
    {
        var indexes = await IndexDefinitionsAsync("booking_sessions");

        indexes.ShouldContain(def =>
            def.Contains("(starts_at)", StringComparison.Ordinal)
            && def.Contains("WHERE", StringComparison.Ordinal)
            && def.Contains("'Scheduled'", StringComparison.Ordinal)
        );
    }

    [Theory]
    [InlineData("subjects", "slug")]
    [InlineData("grade_levels", "slug")]
    [InlineData("refresh_tokens", "token_hash")]
    [InlineData("student_profiles", "user_id")]
    [InlineData("tutor_profiles", "user_id")]
    [InlineData("users", "normalized_email")]
    [InlineData("users", "normalized_user_name")]
    [InlineData("reviews", "booking_id")]
    [InlineData("tutor_certificates", "storage_key")]
    [InlineData("chat_attachments", "storage_key")]
    [InlineData("messages", "attachment_id")]
    [InlineData("conversations", "student_id, tutor_id")]
    public async Task Column_HasUniqueIndex(string table, string column)
    {
        var indexes = await IndexDefinitionsAsync(table);

        indexes.ShouldContain(def =>
            def.StartsWith("CREATE UNIQUE INDEX", StringComparison.Ordinal)
            && def.EndsWith($"({column})", StringComparison.Ordinal)
        );
    }

    [Theory]
    [InlineData("refresh_tokens", "user_id")]
    [InlineData("refresh_tokens", "family_id")]
    [InlineData("student_profiles", "grade_level_id")]
    [InlineData("tutor_subjects", "subject_id")]
    [InlineData("tutor_subjects", "grade_level_id")]
    [InlineData("tutor_profiles", "status")]
    [InlineData("tutor_profiles", "hourly_rate")]
    [InlineData("tutor_profiles", "rating_average")]
    [InlineData("booking_sessions", "booking_id")]
    [InlineData("booking_sessions", "tutor_profile_id")]
    [InlineData("bookings", "status")]
    [InlineData("tutor_certificates", "tutor_profile_id")]
    [InlineData("conversation_participants", "user_id")]
    [InlineData("conversations", "tutor_id")]
    [InlineData("messages", "sender_id")]
    [InlineData("chat_attachments", "conversation_id")]
    [InlineData("whiteboard_snapshots", "created_by")]
    public async Task Column_HasIndex(string table, string column)
    {
        var indexes = await IndexDefinitionsAsync(table);

        indexes.ShouldContain(def => def.EndsWith($"({column})", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("messages", "(conversation_id, sent_at DESC, id DESC)")]
    [InlineData("notifications", "(user_id, read_at, created_at DESC)")]
    [InlineData("whiteboard_snapshots", "(booking_session_id, created_at)")]
    public async Task Phase4_HasCompositeIndex(string table, string columns)
    {
        var indexes = await IndexDefinitionsAsync(table);

        indexes.ShouldContain(def => def.EndsWith(columns, StringComparison.Ordinal));
    }

    [Fact]
    public async Task ChatAttachments_HasPartialIndexForOrphans()
    {
        var indexes = await IndexDefinitionsAsync("chat_attachments");

        indexes.ShouldContain(def =>
            def.Contains("(uploaded_at)", StringComparison.Ordinal)
            && def.Contains("WHERE (attached_at IS NULL)", StringComparison.Ordinal)
        );
    }

    private Task<List<string>> IndexDefinitionsAsync(string table) =>
        QueryStringsAsync(
            "SELECT indexdef FROM pg_indexes WHERE schemaname = 'public' AND tablename = @table",
            ("table", table)
        );

    private async Task<List<string>> QueryStringsAsync(
        string sql,
        params (string Name, object Value)[] parameters
    )
    {
        var ct = TestContext.Current.CancellationToken;
        await using var connection = new NpgsqlConnection(factory.ConnectionString);
        await connection.OpenAsync(ct);
        await using var command = new NpgsqlCommand(sql, connection);
        foreach (var (name, value) in parameters)
        {
            command.Parameters.AddWithValue(name, value);
        }

        await using var reader = await command.ExecuteReaderAsync(ct);
        var result = new List<string>();
        while (await reader.ReadAsync(ct))
        {
            result.Add(reader.GetString(0));
        }

        return result;
    }
}
