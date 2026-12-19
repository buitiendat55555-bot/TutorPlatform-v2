using FluentValidation;
using Mediator;
using TutorPlatform.Application.Auth;
using TutorPlatform.Application.Bookings.Abstractions;
using TutorPlatform.Application.Classroom;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Application.Common.Paging;
using TutorPlatform.Application.Common.Results;
using TutorPlatform.Application.Notifications;
using TutorPlatform.Application.Resources;
using TutorPlatform.Domain.Bookings;
using TutorPlatform.Domain.GroupClasses;
using TutorPlatform.Domain.Notifications;
using TutorPlatform.Domain.Tutors;
using TutorPlatform.Domain.Users;

namespace TutorPlatform.Application.GroupClasses;

// Buổi học nhóm (Đợt 3, ADR 0023): gia sư mở lớp ≤ 4 học viên, học viên đặt chỗ; phòng học dùng id lớp làm id phòng.

/// <summary>Nạp trọn aggregate <see cref="GroupClass"/> kèm chỗ (theo dõi thay đổi, có concurrency token xmin).</summary>
public interface IGroupClassRepository
{
    Task<GroupClass?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    void Add(GroupClass groupClass);
}

public static class GroupClassErrors
{
    public static Error NotFound { get; } =
        Error.NotFound("group_class.not_found", Messages.GroupClassNotFound);

    public static Error TutorProfileRequired { get; } =
        Error.Forbidden("group_class.tutor_not_approved", Messages.GroupClassTutorNotApproved);

    public static Error SlotTaken { get; } =
        Error.Conflict("group_class.slot_taken", Messages.GroupClassSlotTaken);

    public static Error Full { get; } = Error.Conflict("group_class.full", Messages.GroupClassFull);

    public static Error Closed { get; } =
        Error.Conflict("group_class.closed", Messages.GroupClassClosed);

    public static Error Started { get; } =
        Error.Conflict("group_class.started", Messages.GroupClassStarted);

    public static Error AlreadyEnrolled { get; } =
        Error.Conflict("group_class.already_enrolled", Messages.GroupClassAlreadyEnrolled);

    /// <summary>Đợt 9: huỷ chỗ khi đang trong phòng ⇒ chỗ trống cho người khác mà mình vẫn ở lại (phòng vượt sức chứa).</summary>
    public static Error InRoom { get; } =
        Error.Conflict("group_class.in_room", Messages.GroupClassLeaveInRoom);

    public static Error NotEnrolled { get; } =
        Error.Conflict("group_class.not_enrolled", Messages.GroupClassNotEnrolled);

    public static Error OwnClass { get; } =
        Error.Conflict("group_class.own_class", Messages.GroupClassOwnClass);

    public static Error StudentConflict { get; } =
        Error.Conflict("group_class.student_conflict", Messages.GroupClassStudentConflict);
}

/// <summary>Một người trong lớp (gia sư xem danh sách học viên; học viên chỉ thấy số chỗ).</summary>
public sealed record GroupClassMemberDto(Guid UserId, string FullName);

/// <summary>Lớp học nhóm. <see cref="MyRole"/>: <c>Tutor</c>, <c>Student</c> (đang giữ chỗ) hoặc <c>null</c>.</summary>
public sealed record GroupClassDto(
    Guid Id,
    string Title,
    string? Description,
    Guid SubjectId,
    string SubjectName,
    Guid TutorProfileId,
    string TutorName,
    DateTimeOffset StartsAt,
    DateTimeOffset EndsAt,
    int Capacity,
    int EnrolledCount,
    int SeatsLeft,
    decimal PricePerStudent,
    GroupClassStatus Status,
    string? MyRole,
    IReadOnlyList<GroupClassMemberDto> Students
);

internal static class GroupClassReader
{
    private sealed record Row(
        Guid Id,
        string Title,
        string? Description,
        Guid SubjectId,
        string SubjectName,
        Guid TutorProfileId,
        Guid TutorUserId,
        string TutorName,
        DateTimeOffset StartsAt,
        DateTimeOffset EndsAt,
        int Capacity,
        decimal Price,
        GroupClassStatus Status,
        List<Guid> StudentIds
    );

    public static async Task<List<GroupClassDto>> LoadAsync(
        IQueryable<GroupClass> classes,
        IAppDbContext db,
        IUserDirectory users,
        IQueryExecutor executor,
        Guid viewerId,
        CancellationToken cancellationToken
    )
    {
        var rows = await executor.ToListAsync(
            from g in classes
            join s in db.Subjects on g.SubjectId equals s.Id
            join u in users.Users on g.TutorUserId equals u.Id
            select new Row(
                g.Id,
                g.Title,
                g.Description,
                g.SubjectId,
                s.Name,
                g.TutorProfileId,
                g.TutorUserId,
                u.FullName,
                g.StartsAt,
                g.EndsAt,
                g.Capacity,
                g.PricePerStudent,
                g.Status,
                g.Enrollments.Where(e => e.Status == GroupEnrollmentStatus.Active)
                    .Select(e => e.StudentId)
                    .ToList()
            ),
            cancellationToken
        );
        var tutorRows = rows.Where(r => r.TutorUserId == viewerId).ToList();
        var names =
            tutorRows.Count == 0
                ? new Dictionary<Guid, DirectoryUser>()
                : await users.GetByIdsAsync(
                    [.. tutorRows.SelectMany(r => r.StudentIds).Distinct()],
                    cancellationToken
                );
        return
        [
            .. rows.Select(r =>
            {
                var isTutor = r.TutorUserId == viewerId;
                var role =
                    isTutor ? Roles.Tutor
                    : r.StudentIds.Contains(viewerId) ? Roles.Student
                    : null;
                return new GroupClassDto(
                    r.Id,
                    r.Title,
                    r.Description,
                    r.SubjectId,
                    r.SubjectName,
                    r.TutorProfileId,
                    r.TutorName,
                    r.StartsAt,
                    r.EndsAt,
                    r.Capacity,
                    r.StudentIds.Count,
                    Math.Max(0, r.Capacity - r.StudentIds.Count),
                    r.Price,
                    r.Status,
                    role,
                    isTutor
                        ?
                        [
                            .. r.StudentIds.Select(id => new GroupClassMemberDto(
                                id,
                                names.TryGetValue(id, out var u) ? u.FullName : string.Empty
                            )),
                        ]
                        : []
                );
            }),
        ];
    }
}

// ----------------------------------------------------------------- Tạo lớp

/// <summary>
/// Gia sư (hồ sơ đã duyệt) mở lớp nhóm: tiêu đề, môn mình dạy, giờ bắt đầu (tương lai), 30–180 phút, 2–4 học viên, học phí
/// mỗi học viên (VND, chỉ hiển thị). Trùng giờ với buổi 1-1 đang lên lịch hoặc lớp nhóm khác của mình ⇒ 409
/// <c>group_class.slot_taken</c> (khoá lịch gia sư dùng chung với đặt lịch 1-1 nên hai bên không chen nhau).
/// </summary>
public sealed record CreateGroupClassCommand(
    string? Title,
    string? Description,
    Guid SubjectId,
    DateTimeOffset StartsAt,
    int DurationMinutes,
    int Capacity,
    decimal PricePerStudent
) : ICommand<Result<GroupClassDto>>;

public sealed class CreateGroupClassCommandValidator : AbstractValidator<CreateGroupClassCommand>
{
    public CreateGroupClassCommandValidator()
    {
        RuleFor(x => x.Title)
            .Must(t =>
                !string.IsNullOrWhiteSpace(t) && t.Trim().Length <= GroupClass.TitleMaxLength
            )
            .WithMessage(Messages.GroupClassTitleInvalid);
        RuleFor(x => x.Description)
            .MaximumLength(GroupClass.DescriptionMaxLength)
            .WithMessage(Messages.GroupClassDescriptionTooLong);
        RuleFor(x => x.SubjectId)
            .NotEqual(Guid.Empty)
            .WithMessage(Messages.GroupClassSubjectRequired);
        RuleFor(x => x.DurationMinutes)
            .InclusiveBetween(GroupClass.MinMinutes, GroupClass.MaxMinutes)
            .WithMessage(Messages.GroupClassDurationInvalid);
        RuleFor(x => x.Capacity)
            .InclusiveBetween(GroupClass.MinCapacity, GroupClass.MaxCapacity)
            .WithMessage(Messages.GroupClassCapacityInvalid);
        RuleFor(x => x.PricePerStudent)
            .Must(p => p >= 0 && p <= GroupClass.MaxPricePerStudent && decimal.Truncate(p) == p)
            .WithMessage(Messages.GroupClassPriceInvalid);
    }
}

public sealed class CreateGroupClassCommandHandler(
    IAppDbContext db,
    IQueryExecutor executor,
    IUserDirectory users,
    IGroupClassRepository repository,
    IBookingRepository bookings,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    TimeProvider time
) : ICommandHandler<CreateGroupClassCommand, Result<GroupClassDto>>
{
    public async ValueTask<Result<GroupClassDto>> Handle(
        CreateGroupClassCommand command,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(command);
        if (currentUser.UserId is not { } userId)
        {
            return AuthErrors.Unauthenticated;
        }

        var profile = await executor.FirstOrDefaultAsync(
            db.TutorProfiles.Where(t => t.UserId == userId && t.Status == TutorStatus.Approved)
                .Select(t => new
                {
                    t.Id,
                    Teaches = t.Subjects.Any(s => s.SubjectId == command.SubjectId),
                }),
            cancellationToken
        );
        if (profile is null)
        {
            return GroupClassErrors.TutorProfileRequired;
        }

        if (!profile.Teaches)
        {
            return Error.Validation(
                "group_class.subject_not_taught",
                Messages.GroupClassSubjectNotTaught
            );
        }

        var now = time.GetUtcNow();
        if (command.StartsAt <= now)
        {
            return Error.Validation("group_class.start_in_past", Messages.GroupClassStartInPast);
        }

        var created = await unitOfWork.ExecuteInTransactionAsync<Result<Guid>>(
            async ct =>
            {
                await bookings.LockTutorScheduleAsync(profile.Id, ct);
                var start = command.StartsAt.ToUniversalTime();
                var end = start.AddMinutes(command.DurationMinutes);
                if (await TutorBusyAsync(profile.Id, start, end, ct))
                {
                    return GroupClassErrors.SlotTaken;
                }

                var groupClass = GroupClass.Create(
                    profile.Id,
                    userId,
                    command.SubjectId,
                    command.Title,
                    command.Description,
                    start,
                    command.DurationMinutes,
                    command.Capacity,
                    command.PricePerStudent,
                    now
                );
                repository.Add(groupClass);
                await db.SaveChangesAsync(ct);
                return groupClass.Id;
            },
            cancellationToken
        );
        if (created.IsFailure)
        {
            return created.Error;
        }

        var dto = await GroupClassReader.LoadAsync(
            db.GroupClasses.Where(g => g.Id == created.Value),
            db,
            users,
            executor,
            userId,
            cancellationToken
        );
        return dto.Single();
    }

    /// <summary>Gia sư bận: buổi 1-1 đang lên lịch hoặc lớp nhóm còn mở chồng giờ.</summary>
    private async Task<bool> TutorBusyAsync(
        Guid tutorProfileId,
        DateTimeOffset start,
        DateTimeOffset end,
        CancellationToken cancellationToken
    ) =>
        await executor.AnyAsync(
            db.BookingSessions.Where(s =>
                s.TutorProfileId == tutorProfileId
                && s.Status == SessionStatus.Scheduled
                && s.StartsAt < end
                && s.EndsAt > start
            ),
            cancellationToken
        )
        || await executor.AnyAsync(
            db.GroupClasses.Where(g =>
                g.TutorProfileId == tutorProfileId
                && g.Status == GroupClassStatus.Open
                && g.StartsAt < end
                && g.EndsAt > start
            ),
            cancellationToken
        );
}

// ----------------------------------------------------------------- Đặt chỗ / huỷ chỗ / huỷ lớp

/// <summary>
/// Học viên đặt chỗ: lớp mở, chưa bắt đầu, còn chỗ, không trùng giờ với buổi 1-1/lớp nhóm khác của chính mình. Hai người tranh
/// chỗ cuối cùng ⇒ một người nhận 409 (xmin của lớp). Thông báo cho gia sư không cần (gia sư thấy danh sách trong lớp).
/// </summary>
public sealed record EnrollGroupClassCommand(Guid GroupClassId) : ICommand<Result<GroupClassDto>>;

public sealed class EnrollGroupClassCommandHandler(
    IAppDbContext db,
    IQueryExecutor executor,
    IUserDirectory users,
    IGroupClassRepository repository,
    IBookingRepository bookings,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    TimeProvider time
) : ICommandHandler<EnrollGroupClassCommand, Result<GroupClassDto>>
{
    public async ValueTask<Result<GroupClassDto>> Handle(
        EnrollGroupClassCommand command,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(command);
        if (currentUser.UserId is not { } userId)
        {
            return AuthErrors.Unauthenticated;
        }

        var groupClass = await repository.GetByIdAsync(command.GroupClassId, cancellationToken);
        if (groupClass is null)
        {
            return GroupClassErrors.NotFound;
        }

        // Khoá lịch gia sư → học viên (cùng khoá với đặt lịch 1-1): hai lần đặt chỗ ở hai lớp trùng giờ, hoặc đặt chỗ chạy đua
        // với một lịch 1-1, không cùng lọt qua bước kiểm trùng (Đợt 9, code-review). xmin vẫn giữ sức chứa của lớp.
        var saved = await unitOfWork.ExecuteInTransactionAsync<Result>(
            async ct =>
            {
                await bookings.LockSchedulesAsync(groupClass.TutorProfileId, userId, ct);
                if (
                    !groupClass.IsActiveStudent(userId)
                    && await StudentBusyAsync(userId, groupClass, ct)
                )
                {
                    return GroupClassErrors.StudentConflict;
                }

                var outcome = groupClass.Enroll(userId, time.GetUtcNow());
                Error? error = outcome switch
                {
                    EnrollOutcome.Enrolled => null,
                    EnrollOutcome.AlreadyEnrolled => GroupClassErrors.AlreadyEnrolled,
                    EnrollOutcome.Full => GroupClassErrors.Full,
                    EnrollOutcome.Closed => GroupClassErrors.Closed,
                    EnrollOutcome.Started => GroupClassErrors.Started,
                    _ => GroupClassErrors.OwnClass,
                };
                if (error is not null)
                {
                    return error;
                }

                await db.SaveChangesAsync(ct);
                return Result.Success();
            },
            cancellationToken
        );
        if (saved.IsFailure)
        {
            return saved.Error;
        }

        return (
            await GroupClassReader.LoadAsync(
                db.GroupClasses.Where(g => g.Id == groupClass.Id),
                db,
                users,
                executor,
                userId,
                cancellationToken
            )
        ).Single();
    }

    private async Task<bool> StudentBusyAsync(
        Guid studentId,
        GroupClass target,
        CancellationToken cancellationToken
    ) =>
        await executor.AnyAsync(
            from s in db.BookingSessions
            join b in db.Bookings on s.BookingId equals b.Id
            where
                b.StudentId == studentId
                && s.Status == SessionStatus.Scheduled
                && s.StartsAt < target.EndsAt
                && s.EndsAt > target.StartsAt
            select s.Id,
            cancellationToken
        )
        || await executor.AnyAsync(
            db.GroupClasses.Where(g =>
                g.Id != target.Id
                && g.Status == GroupClassStatus.Open
                && g.StartsAt < target.EndsAt
                && g.EndsAt > target.StartsAt
                && g.Enrollments.Any(e =>
                    e.StudentId == studentId && e.Status == GroupEnrollmentStatus.Active
                )
            ),
            cancellationToken
        );
}

/// <summary>Học viên huỷ chỗ trước giờ bắt đầu.</summary>
public sealed record LeaveGroupClassCommand(Guid GroupClassId) : ICommand<Result>;

public sealed class LeaveGroupClassCommandHandler(
    IAppDbContext db,
    IGroupClassRepository repository,
    ICurrentUser currentUser,
    IWhiteboardStore rooms,
    TimeProvider time
) : ICommandHandler<LeaveGroupClassCommand, Result>
{
    public async ValueTask<Result> Handle(
        LeaveGroupClassCommand command,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(command);
        if (currentUser.UserId is not { } userId)
        {
            return AuthErrors.Unauthenticated;
        }

        var groupClass = await repository.GetByIdAsync(command.GroupClassId, cancellationToken);
        if (groupClass is null || !groupClass.IsMember(userId))
        {
            return GroupClassErrors.NotFound;
        }

        // Phòng lớp nhóm dùng id lớp làm id phòng (ClassroomAccess).
        if (rooms.IsPresent(groupClass.Id, userId))
        {
            return GroupClassErrors.InRoom;
        }

        var outcome = groupClass.Leave(userId, time.GetUtcNow());
        if (outcome != LeaveOutcome.Left)
        {
            return outcome == LeaveOutcome.Started
                ? GroupClassErrors.Started
                : GroupClassErrors.NotEnrolled;
        }

        await db.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}

/// <summary>Gia sư huỷ lớp (trước giờ kết thúc); học viên đang giữ chỗ nhận thông báo.</summary>
public sealed record CancelGroupClassCommand(Guid GroupClassId) : ICommand<Result>;

public sealed class CancelGroupClassCommandHandler(
    IAppDbContext db,
    IQueryExecutor executor,
    IGroupClassRepository repository,
    INotificationService notifications,
    ICurrentUser currentUser,
    TimeProvider time
) : ICommandHandler<CancelGroupClassCommand, Result>
{
    public async ValueTask<Result> Handle(
        CancelGroupClassCommand command,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(command);
        if (currentUser.UserId is not { } userId)
        {
            return AuthErrors.Unauthenticated;
        }

        var groupClass = await repository.GetByIdAsync(command.GroupClassId, cancellationToken);
        if (groupClass is null || groupClass.TutorUserId != userId)
        {
            return GroupClassErrors.NotFound;
        }

        if (!groupClass.Cancel(time.GetUtcNow()))
        {
            return GroupClassErrors.Closed;
        }

        var subject = await executor.FirstOrDefaultAsync(
            db.Subjects.Where(s => s.Id == groupClass.SubjectId).Select(s => s.Name),
            cancellationToken
        );
        foreach (var student in groupClass.ActiveStudentIds)
        {
            notifications.Notify(
                student,
                NotificationType.GroupClassCancelled,
                new NotificationArgs
                {
                    SubjectName = subject,
                    StartsAt = groupClass.StartsAt,
                    SessionId = groupClass.Id,
                }
            );
        }

        await db.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}

// ----------------------------------------------------------------- Đọc

/// <summary>Lớp nhóm sắp diễn ra còn mở (mới nhất bắt đầu trước), lọc theo môn; ai đăng nhập cũng xem được.</summary>
public sealed record ListGroupClassesQuery(
    Guid? SubjectId = null,
    int Page = 1,
    int PageSize = PageRequest.DefaultPageSize
) : IQuery<Result<PagedResult<GroupClassDto>>>;

public sealed class ListGroupClassesQueryHandler(
    IAppDbContext db,
    IQueryExecutor executor,
    IUserDirectory users,
    ICurrentUser currentUser,
    TimeProvider time
) : IQueryHandler<ListGroupClassesQuery, Result<PagedResult<GroupClassDto>>>
{
    public async ValueTask<Result<PagedResult<GroupClassDto>>> Handle(
        ListGroupClassesQuery query,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(query);
        if (currentUser.UserId is not { } userId)
        {
            return AuthErrors.Unauthenticated;
        }

        var page = new PageRequest(query.Page, query.PageSize);
        var now = time.GetUtcNow();
        var open = db.GroupClasses.Where(g =>
            g.Status == GroupClassStatus.Open && g.StartsAt > now
        );
        if (query.SubjectId is { } subject)
        {
            open = open.Where(g => g.SubjectId == subject);
        }

        var total = await executor.CountAsync(open, cancellationToken);
        var items = await GroupClassReader.LoadAsync(
            open.OrderBy(g => g.StartsAt).ThenBy(g => g.Id).Skip(page.Skip).Take(page.PageSize),
            db,
            users,
            executor,
            userId,
            cancellationToken
        );
        return new PagedResult<GroupClassDto>(items, page.Page, page.PageSize, total);
    }
}

/// <summary>Lớp nhóm của tôi: gia sư thấy lớp mình mở, học viên thấy lớp đang giữ chỗ; từ 1 ngày trước trở đi, sớm trước.</summary>
public sealed record MyGroupClassesQuery : IQuery<Result<IReadOnlyList<GroupClassDto>>>;

public sealed class MyGroupClassesQueryHandler(
    IAppDbContext db,
    IQueryExecutor executor,
    IUserDirectory users,
    ICurrentUser currentUser,
    TimeProvider time
) : IQueryHandler<MyGroupClassesQuery, Result<IReadOnlyList<GroupClassDto>>>
{
    public const int Limit = 50;

    public async ValueTask<Result<IReadOnlyList<GroupClassDto>>> Handle(
        MyGroupClassesQuery query,
        CancellationToken cancellationToken
    )
    {
        if (currentUser.UserId is not { } userId)
        {
            return AuthErrors.Unauthenticated;
        }

        var since = time.GetUtcNow().AddDays(-1);
        var mine = db.GroupClasses.Where(g =>
            g.EndsAt >= since
            && (
                g.TutorUserId == userId
                || g.Enrollments.Any(e =>
                    e.StudentId == userId && e.Status == GroupEnrollmentStatus.Active
                )
            )
        );
        return await GroupClassReader.LoadAsync(
            mine.OrderBy(g => g.StartsAt).ThenBy(g => g.Id).Take(Limit),
            db,
            users,
            executor,
            userId,
            cancellationToken
        );
    }
}

/// <summary>Chi tiết lớp nhóm (ai đăng nhập cũng xem được thông tin công khai; danh sách học viên chỉ gia sư của lớp thấy).</summary>
public sealed record GetGroupClassQuery(Guid GroupClassId) : IQuery<Result<GroupClassDto>>;

public sealed class GetGroupClassQueryHandler(
    IAppDbContext db,
    IQueryExecutor executor,
    IUserDirectory users,
    ICurrentUser currentUser
) : IQueryHandler<GetGroupClassQuery, Result<GroupClassDto>>
{
    public async ValueTask<Result<GroupClassDto>> Handle(
        GetGroupClassQuery query,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(query);
        if (currentUser.UserId is not { } userId)
        {
            return AuthErrors.Unauthenticated;
        }

        var found = await GroupClassReader.LoadAsync(
            db.GroupClasses.Where(g => g.Id == query.GroupClassId),
            db,
            users,
            executor,
            userId,
            cancellationToken
        );
        return found.Count == 1 ? found[0] : GroupClassErrors.NotFound;
    }
}
