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
    public async Task ParallelAvailabilityPut_Never500_ConflictsAre409_FinalStateIsOneOfRequests()
    {
        var token = (
            await new AuthApi(Factory, Factory.CreateClient()).SignUpAndLoginAsync(
                "lich-ranh@example.com",
                "Tutor"
            )
        ).AccessToken;
        await new TutorApi(Factory.CreateClient()).CreateProfileAsync(token);

        for (var round = 0; round < 3; round++)
        {
            var responses = await Task.WhenAll(
                Enumerable
                    .Range(0, 6)
                    .Select(i =>
                        new TutorApi(Factory.CreateClient()).PutAvailabilityAsync(
                            token,
                            new[]
                            {
                                new
                                {
                                    dayOfWeek = "Monday",
                                    startTime = $"{8 + i:00}:00",
                                    endTime = $"{9 + i:00}:00",
                                },
                            }
                        )
                    )
            );
            try
            {
                responses.ShouldContain(r => r.StatusCode == HttpStatusCode.OK);
                foreach (var r in responses.Where(r => r.StatusCode != HttpStatusCode.OK))
                {
                    r.StatusCode.ShouldBe(
                        HttpStatusCode.Conflict,
                        await r.Content.ReadAsStringAsync(Ct)
                    );
                    (await AuthApi.ReadProblemCodeAsync(r)).ShouldBe("tutor.concurrency_conflict");
                }
            }
            finally
            {
                foreach (var r in responses)
                {
                    r.Dispose();
                }
            }

            // Không trộn khung của nhiều request: đúng một khung.
            await using var scope = Factory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            (await db.TutorAvailabilities.CountAsync(Ct)).ShouldBe(1);
        }
    }

    [Fact]
    public async Task ParallelCertificateUploads_NeverExceedMax_Never500()
    {
        var token = (
            await new AuthApi(Factory, Factory.CreateClient()).SignUpAndLoginAsync(
                "bang-cap@example.com",
                "Tutor"
            )
        ).AccessToken;
        var api = new TutorApi(Factory.CreateClient());
        await api.CreateProfileAsync(token);
        for (var i = 0; i < TutorProfile.MaxCertificates - 2; i++)
        {
            await api.UploadValidAsync(token);
        }

        var responses = await Task.WhenAll(
            Enumerable
                .Range(0, 6)
                .Select(_ =>
                    new TutorApi(Factory.CreateClient()).UploadAsync(token, TutorApi.PdfBytes)
                )
        );
        try
        {
            foreach (var r in responses)
            {
                r.StatusCode.ShouldBeOneOf(
                    HttpStatusCode.Created,
                    HttpStatusCode.Conflict,
                    HttpStatusCode.BadRequest
                );
                if (r.StatusCode == HttpStatusCode.Conflict)
                {
                    (await AuthApi.ReadProblemCodeAsync(r)).ShouldBe("tutor.concurrency_conflict");
                }
                else if (r.StatusCode == HttpStatusCode.BadRequest)
                {
                    (await AuthApi.ReadProblemCodeAsync(r)).ShouldBe("tutor.too_many_certificates");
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
        (await db.TutorCertificates.CountAsync(Ct)).ShouldBeLessThanOrEqualTo(
            TutorProfile.MaxCertificates
        );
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
