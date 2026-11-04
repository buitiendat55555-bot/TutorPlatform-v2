using Testcontainers.PostgreSql;

[assembly: AssemblyFixture(typeof(TutorPlatform.IntegrationTests.Infrastructure.PostgresFixture))]

namespace TutorPlatform.IntegrationTests.Infrastructure;

/// <summary>
/// Một container PostgreSQL + pgvector dùng chung cho cả assembly test (khởi động một lần).
/// Image khớp <c>infra/docker-compose.yml</c>.
/// </summary>
public sealed class PostgresFixture : IAsyncLifetime
{
    public const string Image = "pgvector/pgvector:0.8.7-pg17";

    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder(Image)
        .WithDatabase("tutorplatform_test")
        .Build();

    public string ConnectionString => _container.GetConnectionString();

    public async ValueTask InitializeAsync() => await _container.StartAsync();

    public async ValueTask DisposeAsync() => await _container.DisposeAsync();
}
