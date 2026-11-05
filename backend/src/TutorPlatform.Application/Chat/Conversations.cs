using Mediator;
using TutorPlatform.Application.Auth;
using TutorPlatform.Application.Chat.Common;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Application.Common.Paging;
using TutorPlatform.Application.Common.Results;
using TutorPlatform.Domain.Chat;
using TutorPlatform.Domain.Common;
using TutorPlatform.Domain.Tutors;
using TutorPlatform.Domain.Users;

namespace TutorPlatform.Application.Chat;

/// <summary>
/// Mở (hoặc lấy lại) hội thoại 1-1 (R1). Học viên gửi <paramref name="TutorId"/> = id hồ sơ gia sư: hồ sơ phải
/// <see cref="TutorStatus.Approved"/> và tài khoản không bị khoá, ngược lại 404 <c>chat.tutor_not_found</c>. Gia sư gửi
/// <paramref name="StudentId"/> = id tài khoản học viên: học viên phải có ít nhất một lịch với gia sư này <b>đã thanh toán</b>
/// (<c>PaidAt</c> có giá trị — tức Pending/Confirmed/Completed, kể cả đã huỷ/từ chối/hết hạn sau khi trả; lịch
/// <c>AwaitingPayment</c> hay hết hạn khi chưa trả không tính) và không bị khoá, ngược lại 404 <c>chat.student_not_found</c>
/// (404 thay vì 403 để không lộ tài khoản tồn tại). Mỗi cặp một hội thoại: đã có ⇒ trả lại (200), tạo mới ⇒ 201; hai request
/// song song ⇒ bên thua unique index đọc lại hội thoại vừa tạo.
/// </summary>
public sealed record StartConversationCommand(Guid? TutorId, Guid? StudentId)
    : ICommand<Result<StartConversationResult>>;

public sealed class StartConversationCommandHandler(
    IAppDbContext db,
    IQueryExecutor executor,
    IUserDirectory users,
    ICurrentUser currentUser,
    ConversationReader reader,
    TimeProvider time
) : ICommandHandler<StartConversationCommand, Result<StartConversationResult>>
{
    public async ValueTask<Result<StartConversationResult>> Handle(
        StartConversationCommand command,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(command);
        if (currentUser.UserId is not { } userId)
        {
            return AuthErrors.Unauthenticated;
        }

        Guid studentId;
        Guid tutorUserId;
        if (
            currentUser.IsInRole(Roles.Student)
            && command.TutorId is { } tutorProfileId
            && command.StudentId is null
        )
        {
            var tutor = await executor.FirstOrDefaultAsync(
                from p in db.TutorProfiles
                where p.Id == tutorProfileId && p.Status == TutorStatus.Approved
                join u in users.Users on p.UserId equals u.Id
                where !u.IsDisabled
                select (Guid?)p.UserId,
                cancellationToken
            );
            if (tutor is null || tutor == userId)
            {
                return ChatErrors.TutorNotFound;
            }

            studentId = userId;
            tutorUserId = tutor.Value;
        }
        else if (
            currentUser.IsInRole(Roles.Tutor)
            && command.StudentId is { } requestedStudent
            && command.TutorId is null
        )
        {
            var eligible = await executor.AnyAsync(
                from b in db.Bookings
                join p in db.TutorProfiles on b.TutorProfileId equals p.Id
                where p.UserId == userId && b.StudentId == requestedStudent && b.PaidAt != null
                join u in users.Users on b.StudentId equals u.Id
                where !u.IsDisabled
                select b.Id,
                cancellationToken
            );
            if (!eligible || requestedStudent == userId)
            {
                return ChatErrors.StudentNotFound;
            }

            studentId = requestedStudent;
            tutorUserId = userId;
        }
        else
        {
            return ChatErrors.InvalidTarget;
        }

        var existing = await FindAsync(studentId, tutorUserId, cancellationToken);
        if (existing is { } existingId)
        {
            return await ReadAsync(userId, existingId, created: false, cancellationToken);
        }

        Conversation conversation;
        try
        {
            conversation = Conversation.Start(studentId, tutorUserId, time.GetUtcNow());
        }
        catch (DomainException ex)
        {
            return ChatErrors.FromDomain(ex);
        }

        db.Add(conversation);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (UniqueConstraintViolationException)
        {
            // Mở song song: bên kia vừa tạo — bỏ bản của mình, trả hội thoại đã có.
            db.Remove(conversation);
            var winner = await FindAsync(studentId, tutorUserId, cancellationToken);
            if (winner is null)
            {
                return ChatErrors.Conflict;
            }

            return await ReadAsync(userId, winner.Value, created: false, cancellationToken);
        }

        return await ReadAsync(userId, conversation.Id, created: true, cancellationToken);
    }

    private Task<Guid?> FindAsync(Guid studentId, Guid tutorUserId, CancellationToken ct) =>
        executor.FirstOrDefaultAsync(
            db.Conversations.Where(c => c.StudentId == studentId && c.TutorId == tutorUserId)
                .Select(c => (Guid?)c.Id),
            ct
        );

    private async Task<Result<StartConversationResult>> ReadAsync(
        Guid userId,
        Guid conversationId,
        bool created,
        CancellationToken ct
    )
    {
        var dto = await reader.GetAsync(userId, conversationId, ct);
        return dto is null ? ChatErrors.Conflict : new StartConversationResult(dto, created);
    }
}

/// <summary>Hội thoại của tôi, tin mới nhất trước (<c>?page=&amp;pageSize=</c>).</summary>
public sealed record ListConversationsQuery(
    int Page = 1,
    int PageSize = PageRequest.DefaultPageSize
) : IQuery<Result<PagedResult<ConversationDto>>>;

public sealed class ListConversationsQueryHandler(
    ICurrentUser currentUser,
    ConversationReader reader
) : IQueryHandler<ListConversationsQuery, Result<PagedResult<ConversationDto>>>
{
    public async ValueTask<Result<PagedResult<ConversationDto>>> Handle(
        ListConversationsQuery query,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(query);
        if (currentUser.UserId is not { } userId)
        {
            return AuthErrors.Unauthenticated;
        }

        return await reader.PageAsync(
            userId,
            new PageRequest(query.Page, query.PageSize),
            cancellationToken
        );
    }
}
