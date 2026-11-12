using System.Text.Json;
using FluentValidation;
using Mediator;
using TutorPlatform.Application.Auth;
using TutorPlatform.Application.Bookings;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Application.Common.Paging;
using TutorPlatform.Application.Common.Results;
using TutorPlatform.Application.Resources;
using TutorPlatform.Domain.Ai;
using TutorPlatform.Domain.Common;

namespace TutorPlatform.Application.Ai.Conversations;

/// <summary>Chuyển bản ghi sang DTO (dùng chung các use case hội thoại).</summary>
internal static class AiConversationMapping
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public static AiConversationDto ToDto(AiConversation c) =>
        new(c.Id, c.Title, c.SubjectId, c.BookingId, c.MessageCount, c.CreatedAt, c.LastMessageAt);

    public static IReadOnlyList<AiMessageCitationDto> ParseCitations(string? json)
    {
        if (string.IsNullOrWhiteSpace(json) || json == "[]")
        {
            return [];
        }

        try
        {
            return JsonSerializer.Deserialize<List<AiMessageCitationDto>>(json, Json) ?? [];
        }
        catch (JsonException)
        {
            return [];
        }
    }
}

/// <summary>Mở cuộc trò chuyện mới (tuỳ chọn gắn môn, buổi học của chính mình). Tối đa 100 cuộc mỗi người.</summary>
public sealed record CreateAiConversationCommand(string? Title, Guid? SubjectId, Guid? BookingId)
    : ICommand<Result<AiConversationDto>>;

public sealed class CreateAiConversationCommandValidator
    : AbstractValidator<CreateAiConversationCommand>
{
    public CreateAiConversationCommandValidator()
    {
        RuleFor(x => x.Title)
            .MaximumLength(AiConversation.TitleMaxLength)
            .WithMessage(AiText.Format(Messages.AiContentTooLong, AiConversation.TitleMaxLength));
    }
}

public sealed class CreateAiConversationCommandHandler(
    ICurrentUser currentUser,
    IAppDbContext db,
    IQueryExecutor executor,
    TimeProvider time
) : ICommandHandler<CreateAiConversationCommand, Result<AiConversationDto>>
{
    public async ValueTask<Result<AiConversationDto>> Handle(
        CreateAiConversationCommand command,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(command);
        if (currentUser.UserId is not { } userId)
        {
            return AuthErrors.Unauthenticated;
        }

        if (command.SubjectId is { } subjectId)
        {
            var exists = await executor.AnyAsync(
                db.Subjects.Where(s => s.Id == subjectId && s.IsActive),
                cancellationToken
            );
            if (!exists)
            {
                return AiErrors.SubjectNotFound;
            }
        }

        if (command.BookingId is { } bookingId)
        {
            // Chống IDOR: chỉ học viên hoặc gia sư của buổi học; người khác nhận 404 như không tồn tại.
            var mine = await executor.AnyAsync(
                from b in db.Bookings
                join p in db.TutorProfiles on b.TutorProfileId equals p.Id
                where b.Id == bookingId && (b.StudentId == userId || p.UserId == userId)
                select b.Id,
                cancellationToken
            );
            if (!mine)
            {
                return BookingErrors.NotFound;
            }
        }

        var count = await executor.CountAsync(
            db.AiConversations.Where(c => c.OwnerId == userId),
            cancellationToken
        );
        if (count >= AiConversation.MaxPerOwner)
        {
            return AiErrors.ConversationLimit(AiConversation.MaxPerOwner);
        }

        AiConversation conversation;
        try
        {
            conversation = AiConversation.Start(
                userId,
                command.Title,
                command.SubjectId,
                command.BookingId,
                time.GetUtcNow()
            );
        }
        catch (DomainException)
        {
            return Error.Validation("ai.invalid_argument", Messages.ValidationFailed);
        }

        db.Add(conversation);
        await db.SaveChangesAsync(cancellationToken);
        return AiConversationMapping.ToDto(conversation);
    }
}

/// <summary>Cuộc trò chuyện của tôi, mới hoạt động nhất trước.</summary>
public sealed record ListAiConversationsQuery(
    int Page = 1,
    int PageSize = PageRequest.DefaultPageSize
) : IQuery<Result<PagedResult<AiConversationDto>>>;

public sealed class ListAiConversationsQueryHandler(
    ICurrentUser currentUser,
    IAppDbContext db,
    IQueryExecutor executor
) : IQueryHandler<ListAiConversationsQuery, Result<PagedResult<AiConversationDto>>>
{
    public async ValueTask<Result<PagedResult<AiConversationDto>>> Handle(
        ListAiConversationsQuery query,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(query);
        if (currentUser.UserId is not { } userId)
        {
            return AuthErrors.Unauthenticated;
        }

        return await db
            .AiConversations.Where(c => c.OwnerId == userId)
            .OrderByDescending(c => c.LastMessageAt)
            .ThenByDescending(c => c.Id)
            .Select(c => new AiConversationDto(
                c.Id,
                c.Title,
                c.SubjectId,
                c.BookingId,
                c.MessageCount,
                c.CreatedAt,
                c.LastMessageAt
            ))
            .ToPagedResultAsync(
                new PageRequest(query.Page, query.PageSize),
                executor,
                cancellationToken
            );
    }
}

public sealed record GetAiConversationQuery(Guid Id) : IQuery<Result<AiConversationDto>>;

public sealed class GetAiConversationQueryHandler(
    ICurrentUser currentUser,
    IAppDbContext db,
    IQueryExecutor executor
) : IQueryHandler<GetAiConversationQuery, Result<AiConversationDto>>
{
    public async ValueTask<Result<AiConversationDto>> Handle(
        GetAiConversationQuery query,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(query);
        if (currentUser.UserId is not { } userId)
        {
            return AuthErrors.Unauthenticated;
        }

        var dto = await executor.FirstOrDefaultAsync(
            db.AiConversations.Where(c => c.Id == query.Id && c.OwnerId == userId)
                .Select(c => new AiConversationDto(
                    c.Id,
                    c.Title,
                    c.SubjectId,
                    c.BookingId,
                    c.MessageCount,
                    c.CreatedAt,
                    c.LastMessageAt
                )),
            cancellationToken
        );
        return dto is null ? AiErrors.ConversationNotFound : dto;
    }
}

public sealed record RenameAiConversationCommand(Guid Id, string? Title)
    : ICommand<Result<AiConversationDto>>;

public sealed class RenameAiConversationCommandValidator
    : AbstractValidator<RenameAiConversationCommand>
{
    public RenameAiConversationCommandValidator()
    {
        RuleFor(x => x.Title)
            .Must(t => !string.IsNullOrWhiteSpace(t))
            .WithMessage(Messages.AiContentRequired);
        RuleFor(x => x.Title)
            .MaximumLength(AiConversation.TitleMaxLength)
            .WithMessage(AiText.Format(Messages.AiContentTooLong, AiConversation.TitleMaxLength));
    }
}

public sealed class RenameAiConversationCommandHandler(
    ICurrentUser currentUser,
    IAppDbContext db,
    IQueryExecutor executor
) : ICommandHandler<RenameAiConversationCommand, Result<AiConversationDto>>
{
    public async ValueTask<Result<AiConversationDto>> Handle(
        RenameAiConversationCommand command,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(command);
        if (currentUser.UserId is not { } userId)
        {
            return AuthErrors.Unauthenticated;
        }

        var conversation = await executor.FirstOrDefaultAsync(
            db.AiConversations.Where(c => c.Id == command.Id && c.OwnerId == userId),
            cancellationToken
        );
        if (conversation is null)
        {
            return AiErrors.ConversationNotFound;
        }

        try
        {
            conversation.Rename(command.Title);
        }
        catch (DomainException)
        {
            return Error.Validation("ai.invalid_argument", Messages.ValidationFailed);
        }

        await db.SaveChangesAsync(cancellationToken);
        return AiConversationMapping.ToDto(conversation);
    }
}

/// <summary>Xoá cứng cuộc trò chuyện và mọi tin (cascade).</summary>
public sealed record DeleteAiConversationCommand(Guid Id) : ICommand<Result>;

public sealed class DeleteAiConversationCommandHandler(
    ICurrentUser currentUser,
    IAppDbContext db,
    IQueryExecutor executor
) : ICommandHandler<DeleteAiConversationCommand, Result>
{
    public async ValueTask<Result> Handle(
        DeleteAiConversationCommand command,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(command);
        if (currentUser.UserId is not { } userId)
        {
            return AuthErrors.Unauthenticated;
        }

        var conversation = await executor.FirstOrDefaultAsync(
            db.AiConversations.Where(c => c.Id == command.Id && c.OwnerId == userId),
            cancellationToken
        );
        if (conversation is null)
        {
            return AiErrors.ConversationNotFound;
        }

        db.Remove(conversation);
        await db.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}

/// <summary>Lịch sử tin theo con trỏ, mới nhất trước (<c>before</c> = id tin cũ nhất đã có).</summary>
public sealed record ListAiMessagesQuery(
    Guid ConversationId,
    Guid? Before,
    int Limit = ListAiMessagesQuery.DefaultLimit
) : IQuery<Result<AiMessagePageDto>>
{
    public const int DefaultLimit = 30;
    public const int MaxLimit = 100;
}

public sealed class ListAiMessagesQueryValidator : AbstractValidator<ListAiMessagesQuery>
{
    public ListAiMessagesQueryValidator()
    {
        RuleFor(x => x.Limit)
            .InclusiveBetween(1, ListAiMessagesQuery.MaxLimit)
            .WithMessage(AiText.Format(Messages.ChatLimitRange, ListAiMessagesQuery.MaxLimit));
    }
}

public sealed class ListAiMessagesQueryHandler(
    ICurrentUser currentUser,
    IAppDbContext db,
    IQueryExecutor executor
) : IQueryHandler<ListAiMessagesQuery, Result<AiMessagePageDto>>
{
    private sealed record Cursor(DateTimeOffset CreatedAt, Guid Id);

    public async ValueTask<Result<AiMessagePageDto>> Handle(
        ListAiMessagesQuery query,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(query);
        if (currentUser.UserId is not { } userId)
        {
            return AuthErrors.Unauthenticated;
        }

        var owned = await executor.AnyAsync(
            db.AiConversations.Where(c => c.Id == query.ConversationId && c.OwnerId == userId),
            cancellationToken
        );
        if (!owned)
        {
            return AiErrors.ConversationNotFound;
        }

        var messages = db.AiMessages.Where(m => m.ConversationId == query.ConversationId);
        if (query.Before is { } beforeId)
        {
            var cursor = await executor.FirstOrDefaultAsync(
                messages.Where(m => m.Id == beforeId).Select(m => new Cursor(m.CreatedAt, m.Id)),
                cancellationToken
            );
            if (cursor is null)
            {
                return Error.Validation("ai.invalid_cursor", Messages.ChatInvalidCursor);
            }

            messages = messages.Where(m =>
                m.CreatedAt < cursor.CreatedAt
                || (m.CreatedAt == cursor.CreatedAt && m.Id.CompareTo(cursor.Id) < 0)
            );
        }

        var rows = await executor.ToListAsync(
            messages
                .OrderByDescending(m => m.CreatedAt)
                .ThenByDescending(m => m.Id)
                .Take(query.Limit + 1),
            cancellationToken
        );
        var hasMore = rows.Count > query.Limit;
        var page = rows.Take(query.Limit).ToList();
        var items = page.Select(m => new AiMessageDto(
                m.Id,
                m.Role,
                m.Mode,
                m.Content,
                m.Status,
                AiConversationMapping.ParseCitations(m.Citations),
                m.PromptVersion,
                m.Model,
                m.TtftMs,
                m.CreatedAt
            ))
            .ToList();
        return new AiMessagePageDto(items, hasMore ? page[^1].Id : null);
    }
}

/// <summary>Job dọn: xoá cuộc trò chuyện không hoạt động quá <c>AI:RetentionDays</c> ngày. Trả số cuộc đã xoá.</summary>
public sealed record CleanupAiConversationsCommand(int BatchSize = 100) : ICommand<int>;

public sealed class CleanupAiConversationsCommandHandler(
    IAppDbContext db,
    IQueryExecutor executor,
    AiSettings settings,
    TimeProvider time
) : ICommandHandler<CleanupAiConversationsCommand, int>
{
    public async ValueTask<int> Handle(
        CleanupAiConversationsCommand command,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(command);
        var cutoff = time.GetUtcNow().AddDays(-settings.RetentionDays);
        var stale = await executor.ToListAsync(
            db.AiConversations.Where(c => c.LastMessageAt < cutoff)
                .OrderBy(c => c.LastMessageAt)
                .Take(Math.Max(1, command.BatchSize)),
            cancellationToken
        );
        foreach (var conversation in stale)
        {
            db.Remove(conversation);
        }

        if (stale.Count > 0)
        {
            await db.SaveChangesAsync(cancellationToken);
        }

        return stale.Count;
    }
}
