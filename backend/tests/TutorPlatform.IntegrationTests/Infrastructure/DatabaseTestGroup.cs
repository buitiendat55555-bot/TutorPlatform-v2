namespace TutorPlatform.IntegrationTests.Infrastructure;

/// <summary>
/// Các test dùng CSDL chạy tuần tự trong cùng collection, chia sẻ một <see cref="ApiFactory"/>
/// (và container của <see cref="PostgresFixture"/>).
/// </summary>
[CollectionDefinition(Name)]
public sealed class DatabaseTestGroup : ICollectionFixture<ApiFactory>
{
    public const string Name = "Database";
}

/// <summary>Lớp gốc cho test có ghi dữ liệu: xoá sạch dữ liệu trước mỗi test.</summary>
[Collection(DatabaseTestGroup.Name)]
public abstract class DatabaseTest(ApiFactory factory) : IAsyncLifetime
{
    protected ApiFactory Factory { get; } = factory;

    public virtual async ValueTask InitializeAsync() => await Factory.ResetDatabaseAsync();

    public virtual ValueTask DisposeAsync()
    {
        GC.SuppressFinalize(this);
        return ValueTask.CompletedTask;
    }
}
