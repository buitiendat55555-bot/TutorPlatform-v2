using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Domain.Tutors;
using TutorPlatform.Infrastructure.Persistence;
using TutorPlatform.IntegrationTests.Infrastructure;

namespace TutorPlatform.IntegrationTests.Tutors;

/// <summary>Hai PUT tạo hồ sơ gia sư đồng thời: index unique <c>user_id</c> chặn bản thứ hai → 409, không phải 500.</summary>
public class TutorProfileConcurrencyTests(ApiFactory factory) : DatabaseTest(factory)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task ConcurrentCreate_ExactlyOneCreated_OthersUpdatedOrConflict_Never500()
    {
        var token = (
            await new AuthApi(Factory, Factory.CreateClient()).SignUpAndLoginAsync(
                "song-song@example.com",
                "Tutor"
            )
        ).AccessToken;

        var responses = await Task.WhenAll(
            Enumerable
                .Range(0, 6)
                .Select(_ => new TutorApi(Factory.CreateClient()).PutProfileAsync(token))
        );

        try
        {
            responses.Count(r => r.StatusCode == HttpStatusCode.Created).ShouldBe(1);
            foreach (var other in responses.Where(r => r.StatusCode != HttpStatusCode.Created))
            {
                // Request đến sau khi bản đầu đã commit thì là cập nhật (200); chạy trùng thì 409.
                other.StatusCode.ShouldBeOneOf(HttpStatusCode.OK, HttpStatusCode.Conflict);
                if (other.StatusCode == HttpStatusCode.Conflict)
                {
                    (await AuthApi.ReadProblemCodeAsync(other)).ShouldBe("tutor.profile_conflict");
                }
            }
        }
        finally
        {
            foreach (var r in responses)
            {
                r.Dispose();
            }
        }

        await using var scope = Factory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        (await db.TutorProfiles.CountAsync(Ct)).ShouldBe(1);
    }

    [Fact]
    public async Task AppDbContextPort_UniqueViolation_IsTranslatedForApplication()
    {
        // Tái hiện chắc chắn nhánh "chạy trùng": bản ghi thứ hai cùng user_id lưu qua cổng IAppDbContext.
        var userId = await Factory.CreateUserAsync("trung@example.com", "Tutor");
        await using (var scope = Factory.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<IAppDbContext>();
            db.Add(TutorProfile.Create(userId, 200_000m, TeachingMode.Online));
            await db.SaveChangesAsync(Ct);
        }

        await using (var scope = Factory.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<IAppDbContext>();
            db.Add(TutorProfile.Create(userId, 300_000m, TeachingMode.Online));

            var ex = await Should.ThrowAsync<UniqueConstraintViolationException>(() =>
                db.SaveChangesAsync(Ct)
            );
            ex.ConstraintName.ShouldBe("ix_tutor_profiles_user_id");
            ex.InnerException.ShouldBeOfType<DbUpdateException>();
        }
    }
}
