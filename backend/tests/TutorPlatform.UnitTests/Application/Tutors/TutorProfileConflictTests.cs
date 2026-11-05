using NSubstitute;
using NSubstitute.ExceptionExtensions;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Application.Common.Results;
using TutorPlatform.Application.Tutors.Profile;
using TutorPlatform.Domain.Tutors;

namespace TutorPlatform.UnitTests.Application.Tutors;

/// <summary>Hai PUT tạo hồ sơ song song: vi phạm unique khi tạo mới → 409 <c>tutor.profile_conflict</c>.</summary>
public class TutorProfileConflictTests
{
    private readonly TutorTestContext _ctx = new();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Upsert_CreateHitsUniqueViolation_ReturnsConflict()
    {
        _ctx.Db.SaveChangesAsync(Arg.Any<CancellationToken>())
            .ThrowsAsync(
                new UniqueConstraintViolationException("ix_tutor_profiles_user_id", "dup", null)
            );

        var result = await new UpsertMyTutorProfileCommandHandler(
            _ctx.Repository,
            _ctx.Db,
            _ctx.Executor,
            _ctx.CurrentUser
        ).Handle(
            new UpsertMyTutorProfileCommand(250_000m, TeachingMode.Online, null, 1, null, null),
            Ct
        );

        result.Error!.Code.ShouldBe("tutor.profile_conflict");
        result.Error.Type.ShouldBe(ErrorType.Conflict);
    }

    [Fact]
    public async Task Upsert_UpdateHitsUniqueViolation_IsNotSwallowed()
    {
        // Chỉ nhánh tạo mới mới được dịch thành 409; cập nhật mà vi phạm unique là lỗi khác, không che đi.
        _ctx.AddOwnProfile();
        _ctx.Db.SaveChangesAsync(Arg.Any<CancellationToken>())
            .ThrowsAsync(new UniqueConstraintViolationException("x", "dup", null));

        await Should.ThrowAsync<UniqueConstraintViolationException>(async () =>
            await new UpsertMyTutorProfileCommandHandler(
                _ctx.Repository,
                _ctx.Db,
                _ctx.Executor,
                _ctx.CurrentUser
            ).Handle(
                new UpsertMyTutorProfileCommand(250_000m, TeachingMode.Online, null, 1, null, null),
                Ct
            )
        );
    }
}
