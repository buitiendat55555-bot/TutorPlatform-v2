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
                "grade_levels",
                "refresh_tokens",
                "role_claims",
                "roles",
                "student_profiles",
                "subjects",
                "tutor_profiles",
                "tutor_subjects",
                "user_claims",
                "user_logins",
                "user_roles",
                "user_tokens",
                "users",
            ],
            ignoreOrder: true
        );
    }

    [Fact]
    public async Task HourlyRate_IsNumeric18_2()
    {
        var columns = await QueryStringsAsync(
            """
            SELECT data_type || '(' || numeric_precision || ',' || numeric_scale || ')'
            FROM information_schema.columns
            WHERE table_name = 'tutor_profiles' AND column_name = 'hourly_rate'
            """
        );

        columns.ShouldBe(["numeric(18,2)"]);
    }

    [Theory]
    [InlineData("subjects", "slug")]
    [InlineData("grade_levels", "slug")]
    [InlineData("refresh_tokens", "token_hash")]
    [InlineData("student_profiles", "user_id")]
    [InlineData("tutor_profiles", "user_id")]
    [InlineData("users", "normalized_email")]
    [InlineData("users", "normalized_user_name")]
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
    public async Task Column_HasIndex(string table, string column)
    {
        var indexes = await IndexDefinitionsAsync(table);

        indexes.ShouldContain(def => def.EndsWith($"({column})", StringComparison.Ordinal));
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
