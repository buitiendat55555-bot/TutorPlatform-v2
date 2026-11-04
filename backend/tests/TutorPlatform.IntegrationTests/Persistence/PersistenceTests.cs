using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using Npgsql;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Domain.Catalog;
using TutorPlatform.Domain.Tutors;
using TutorPlatform.Infrastructure.Identity;
using TutorPlatform.Infrastructure.Persistence;
using TutorPlatform.IntegrationTests.Infrastructure;

namespace TutorPlatform.IntegrationTests.Persistence;

public class PersistenceTests(ApiFactory factory) : DatabaseTest(factory)
{
    private static readonly DateTimeOffset T0 = new(2026, 11, 3, 1, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task SaveChanges_SetsCreatedAtOnInsert_AndUpdatedAtOnUpdate()
    {
        var ct = TestContext.Current.CancellationToken;
        var clock = new FakeTimeProvider(T0);
        var user = await CreateUserAsync(ct);
        Guid tutorId;

        await using (var db = CreateContext(clock))
        {
            var tutor = TutorProfile.Create(user.Id, 200_000m, TeachingMode.Online);
            tutorId = tutor.Id;
            db.Add(tutor);
            await db.SaveChangesAsync(ct);

            tutor.CreatedAt.ShouldBe(T0);
            tutor.UpdatedAt.ShouldBeNull();
        }

        clock.Advance(TimeSpan.FromMinutes(5));
        await using (var db = CreateContext(clock))
        {
            var tutor = await db.TutorProfiles.SingleAsync(t => t.Id == tutorId, ct);
            tutor.ChangeHourlyRate(250_000m);
            await db.SaveChangesAsync(ct);
        }

        await using (var db = CreateContext(clock))
        {
            var tutor = await db.TutorProfiles.AsNoTracking().SingleAsync(t => t.Id == tutorId, ct);
            tutor.CreatedAt.ShouldBe(T0);
            tutor.UpdatedAt.ShouldBe(T0.AddMinutes(5));
            tutor.HourlyRate.ShouldBe(250_000m);
        }
    }

    [Fact]
    public async Task SaveChanges_SetsCreatedAt_ForAppUser()
    {
        var ct = TestContext.Current.CancellationToken;
        await using var db = CreateContext(new FakeTimeProvider(T0));
        var user = NewUser();

        db.Users.Add(user);
        await db.SaveChangesAsync(ct);

        user.CreatedAt.ShouldBe(T0);
    }

    [Fact]
    public async Task TutorProfile_RoundTrips_WithSubjects_AndEnumsStoredAsText()
    {
        var ct = TestContext.Current.CancellationToken;
        var user = await CreateUserAsync(ct);
        var subject = Subject.Create("Toán", "toan");
        var grade = GradeLevel.Create("THPT", "thpt", 3);
        Guid tutorId;

        await using (var scope = Factory.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<IAppDbContext>();
            db.Add(subject);
            db.Add(grade);
            var tutor = TutorProfile.Create(
                user.Id,
                300_000m,
                TeachingMode.Both,
                area: "Cầu Giấy, Hà Nội"
            );
            tutor.AddSubject(subject.Id, grade.Id);
            tutorId = tutor.Id;
            db.Add(tutor);
            await db.SaveChangesAsync(ct);
        }

        // Thêm môn cho hồ sơ đã có: entity con mới phải được INSERT, không bị coi là UPDATE.
        var subject2 = Subject.Create("Vật lý", "vat-ly");
        await using (var scope = Factory.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            db.Add(subject2);
            var tutor = await db
                .TutorProfiles.Include(t => t.Subjects)
                .SingleAsync(t => t.Id == tutorId, ct);
            tutor.AddSubject(subject2.Id, grade.Id);
            await db.SaveChangesAsync(ct);
        }

        await using (var scope = Factory.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var tutor = await db
                .TutorProfiles.AsNoTracking()
                .Include(t => t.Subjects)
                .SingleAsync(t => t.Id == tutorId, ct);

            tutor.Status.ShouldBe(TutorStatus.Pending);
            tutor.TeachingMode.ShouldBe(TeachingMode.Both);
            tutor
                .Subjects.Select(s => s.SubjectId)
                .ShouldBe([subject.Id, subject2.Id], ignoreOrder: true);
        }

        var stored = await ScalarAsync<string>(
            "SELECT status || '/' || teaching_mode FROM tutor_profiles WHERE id = @id",
            tutorId
        );
        stored.ShouldBe("Pending/Both");
    }

    [Fact]
    public async Task Subject_DuplicateSlug_IsRejectedByUniqueIndex()
    {
        var ct = TestContext.Current.CancellationToken;
        await using var scope = Factory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.Add(Subject.Create("Toán", "toan"));
        db.Add(Subject.Create("Toán học", "toan"));

        var ex = await Should.ThrowAsync<DbUpdateException>(() => db.SaveChangesAsync(ct));

        ex.InnerException.ShouldBeOfType<PostgresException>()
            .SqlState.ShouldBe(PostgresErrorCodes.UniqueViolation);
    }

    [Fact]
    public async Task RefreshToken_DuplicateHash_IsRejectedByUniqueIndex()
    {
        var ct = TestContext.Current.CancellationToken;
        var user = await CreateUserAsync(ct);
        await using var scope = Factory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var familyId = Guid.CreateVersion7();
        db.RefreshTokens.Add(NewToken(user.Id, familyId, "hash-1"));
        db.RefreshTokens.Add(NewToken(user.Id, familyId, "hash-1"));

        var ex = await Should.ThrowAsync<DbUpdateException>(() => db.SaveChangesAsync(ct));

        ex.InnerException.ShouldBeOfType<PostgresException>()
            .SqlState.ShouldBe(PostgresErrorCodes.UniqueViolation);
    }

    [Fact]
    public async Task DeletingUser_CascadesToRefreshTokens()
    {
        var ct = TestContext.Current.CancellationToken;
        var user = await CreateUserAsync(ct);
        await using (var scope = Factory.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            db.RefreshTokens.Add(NewToken(user.Id, Guid.CreateVersion7(), "hash-1"));
            await db.SaveChangesAsync(ct);
        }

        await using (var scope = Factory.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            await db.Users.Where(u => u.Id == user.Id).ExecuteDeleteAsync(ct);

            (await db.RefreshTokens.CountAsync(ct)).ShouldBe(0);
        }
    }

    [Fact]
    public async Task QueryExecutor_ExecutesQueryablesFromAppDbContext()
    {
        var ct = TestContext.Current.CancellationToken;
        await using var scope = Factory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<IAppDbContext>();
        var executor = scope.ServiceProvider.GetRequiredService<IQueryExecutor>();
        db.Add(Subject.Create("Toán", "toan"));
        db.Add(Subject.Create("Ngữ văn", "ngu-van"));
        await db.SaveChangesAsync(ct);

        var query = db.Subjects.Where(s => s.IsActive).OrderBy(s => s.Slug);

        (await executor.CountAsync(query, ct)).ShouldBe(2);
        (await executor.AnyAsync(query, ct)).ShouldBeTrue();
        (await executor.FirstOrDefaultAsync(query, ct))!.Slug.ShouldBe("ngu-van");
        (await executor.ToListAsync(query.Select(s => s.Slug), ct)).ShouldBe(["ngu-van", "toan"]);
    }

    private AppDbContext CreateContext(TimeProvider clock) =>
        new(
            AppDbContextOptions
                .Configure(new DbContextOptionsBuilder<AppDbContext>(), Factory.ConnectionString)
                .AddInterceptors(new AuditableEntityInterceptor(clock))
                .Options
        );

    private async Task<AppUser> CreateUserAsync(CancellationToken ct)
    {
        await using var scope = Factory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var user = NewUser();
        db.Users.Add(user);
        await db.SaveChangesAsync(ct);
        return user;
    }

    private static AppUser NewUser()
    {
        var email = $"{Guid.NewGuid():N}@example.test";
        return new AppUser
        {
            UserName = email,
            NormalizedUserName = email.ToUpperInvariant(),
            Email = email,
            NormalizedEmail = email.ToUpperInvariant(),
            FullName = "Nguyễn Văn A",
        };
    }

    private static RefreshToken NewToken(Guid userId, Guid familyId, string hash) =>
        new()
        {
            UserId = userId,
            FamilyId = familyId,
            TokenHash = hash,
            CreatedAt = T0,
            ExpiresAt = T0.AddDays(7),
        };

    private async Task<T> ScalarAsync<T>(string sql, Guid id)
    {
        var ct = TestContext.Current.CancellationToken;
        await using var connection = new NpgsqlConnection(Factory.ConnectionString);
        await connection.OpenAsync(ct);
        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddWithValue("id", id);
        return (T)(await command.ExecuteScalarAsync(ct))!;
    }
}
