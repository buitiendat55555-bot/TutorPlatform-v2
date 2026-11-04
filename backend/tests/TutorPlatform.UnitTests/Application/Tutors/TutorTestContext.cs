using NSubstitute;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Application.Tutors.Abstractions;
using TutorPlatform.Domain.Catalog;
using TutorPlatform.Domain.Tutors;
using TutorPlatform.Infrastructure.Persistence;

namespace TutorPlatform.UnitTests.Application.Tutors;

/// <summary>Dựng sẵn substitute cho handler module gia sư: người dùng hiện tại, CSDL trong bộ nhớ, kho hồ sơ.</summary>
internal sealed class TutorTestContext
{
    public TutorTestContext()
    {
        CurrentUser.UserId.Returns(UserId);
        Db.Subjects.Returns(_ => Subjects.AsQueryable());
        Db.GradeLevels.Returns(_ => GradeLevels.AsQueryable());
        Db.TutorProfiles.Returns(_ => Profiles.AsQueryable());
        Db.TutorCertificates.Returns(_ => Profiles.SelectMany(p => p.Certificates).AsQueryable());
        Db.TutorAvailabilities.Returns(_ => Profiles.SelectMany(p => p.Availability).AsQueryable());
        Db.TutorSubjects.Returns(_ => Profiles.SelectMany(p => p.Subjects).AsQueryable());
        Repository
            .GetByUserIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns(ci => Profiles.Find(p => p.UserId == ci.Arg<Guid>()));
        Repository
            .GetByIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns(ci => Profiles.Find(p => p.Id == ci.Arg<Guid>()));
    }

    public Guid UserId { get; } = Guid.CreateVersion7();

    public ICurrentUser CurrentUser { get; } = Substitute.For<ICurrentUser>();

    public IAppDbContext Db { get; } = Substitute.For<IAppDbContext>();

    public ITutorProfileRepository Repository { get; } = Substitute.For<ITutorProfileRepository>();

    public IQueryExecutor Executor { get; } = new EfQueryExecutor();

    public List<Subject> Subjects { get; } = [];

    public List<GradeLevel> GradeLevels { get; } = [];

    public List<TutorProfile> Profiles { get; } = [];

    /// <summary>Hồ sơ của người dùng hiện tại (Pending, online, 200.000đ/giờ).</summary>
    public TutorProfile AddOwnProfile(TutorStatus status = TutorStatus.Pending) =>
        AddProfile(UserId, status);

    public TutorProfile AddProfile(Guid userId, TutorStatus status = TutorStatus.Pending)
    {
        var profile = TutorProfile.Create(userId, 200_000m, TeachingMode.Online);
        if (status == TutorStatus.Approved)
        {
            profile.Approve();
        }
        else if (status == TutorStatus.Rejected)
        {
            profile.Reject("Thiếu bằng cấp");
        }

        Profiles.Add(profile);
        return profile;
    }
}
