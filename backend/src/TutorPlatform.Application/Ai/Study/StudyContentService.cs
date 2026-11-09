using Microsoft.Extensions.AI;
using TutorPlatform.Application.Ai.Abstractions;
using TutorPlatform.Application.Ai.Safety;
using TutorPlatform.Application.Ai.Structured;
using TutorPlatform.Application.Ai.Usage;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Application.Common.Results;
using TutorPlatform.Domain.Ai;

namespace TutorPlatform.Application.Ai.Study;

/// <summary>Quyền xem nội dung học tập: của mình, hoặc được gia sư chia sẻ cho buổi học mình là học viên/gia sư. Lọc trong SQL.</summary>
public sealed class StudyAccess(IAppDbContext db)
{
    public IQueryable<StudyItem> Visible(Guid userId) =>
        db.StudyItems.Where(i =>
            i.OwnerId == userId
            || (
                i.SharedWithBooking
                && i.BookingId != null
                && (
                    from b in db.Bookings
                    join p in db.TutorProfiles on b.TutorProfileId equals p.Id
                    where b.Id == i.BookingId && (b.StudentId == userId || p.UserId == userId)
                    select b.Id
                ).Any()
            )
        );

    public IQueryable<StudyItem> Owned(Guid userId) =>
        db.StudyItems.Where(i => i.OwnerId == userId);

    /// <summary>Mình là gia sư của buổi học này.</summary>
    public IQueryable<Guid> TutorBookings(Guid userId) =>
        from b in db.Bookings
        join p in db.TutorProfiles on b.TutorProfileId equals p.Id
        where p.UserId == userId
        select b.Id;
}

/// <summary>Kế hoạch một lần sinh nội dung học tập, do từng use case dựng.</summary>
public sealed record GenerationPlan<T>(
    StudyItemKind Kind,
    Guid? BookingId,
    IReadOnlyList<Guid> SourceDocumentIds,
    string Title,
    string PromptId,
    string UserMessage,
    StructuredSpec<T> Spec,
    Func<T, T>? Normalize = null
)
    where T : class;

/// <summary>
/// Luồng chung của bốn use case sinh nội dung: máy chạy mô hình sẵn sàng (503) → hạn mức sinh (429) → quyền sinh (409/503) →
/// <see cref="StructuredGenerator"/> → lưu <see cref="StudyItem"/>. Lỗi do máy chạy mô hình (mất kết nối, quá hạn) hoàn lại lượt
/// hạn mức; JSON sai sau mọi lần thử vẫn tính lượt vì đã tốn tài nguyên.
/// </summary>
public sealed class StudyContentService(
    AiPreconditions preconditions,
    AiQuotaService quota,
    IAiConcurrencyGate gate,
    StructuredGenerator generator,
    IPromptLibrary prompts,
    IAppDbContext db,
    AiSettings settings,
    TimeProvider time
)
{
    /// <summary>Kiểm duyệt văn bản người dùng nhập (chủ đề, mục tiêu): chặn ⇒ 400; trả bản đã che thông tin cá nhân.</summary>
    public static Result<string> GuardText(AiInputGuard guard, string? text)
    {
        ArgumentNullException.ThrowIfNull(guard);
        if (string.IsNullOrWhiteSpace(text))
        {
            return string.Empty;
        }

        var check = guard.Check(text);
        return check.Verdict == InputVerdict.Allowed ? check.Masked : AiErrors.ContentBlocked;
    }

    public async Task<Result<StudyItemDto>> GenerateAsync<T>(
        Guid userId,
        GenerationPlan<T> plan,
        CancellationToken cancellationToken
    )
        where T : class
    {
        ArgumentNullException.ThrowIfNull(plan);
        if (await preconditions.CheckChatAsync(cancellationToken) is { } unavailable)
        {
            return unavailable;
        }

        if (await quota.TryReserveGenerateAsync(userId, cancellationToken) is { } exceeded)
        {
            return exceeded;
        }

        var lease = await gate.AcquireAsync(userId, cancellationToken);
        if (lease.IsFailure)
        {
            await quota.RefundGenerateAsync(userId, CancellationToken.None);
            return lease.Error;
        }

        using var held = lease.Value;
        var prompt = prompts.Get(plan.PromptId);
        Result<StructuredResult<T>> generated;
        try
        {
            generated = await generator.GenerateAsync(
                [
                    new ChatMessage(ChatRole.System, prompt.Content),
                    new ChatMessage(ChatRole.User, plan.UserMessage),
                ],
                plan.Spec,
                cancellationToken
            );
        }
        catch (OperationCanceledException)
        {
            await quota.RefundGenerateAsync(userId, CancellationToken.None);
            throw;
        }

        if (generated.IsFailure)
        {
            if (generated.Error.Code is "ai.unavailable" or "ai.timeout")
            {
                await quota.RefundGenerateAsync(userId, CancellationToken.None);
            }

            return generated.Error;
        }

        var value = plan.Normalize is null
            ? generated.Value.Value
            : plan.Normalize(generated.Value.Value);
        var item = StudyItem.Create(
            userId,
            plan.Kind,
            plan.BookingId,
            plan.SourceDocumentIds,
            plan.Title,
            StudyItemMapper.Serialize(value),
            prompt.Label,
            settings.ChatModel,
            time.GetUtcNow()
        );
        db.Add(item);
        await db.SaveChangesAsync(cancellationToken);
        await quota.AddOutputTokensAsync(
            userId,
            generated.Value.OutputTokens,
            CancellationToken.None
        );
        return StudyItemMapper.ToDto(item, userId, null);
    }

    /// <summary>Cắt tiêu đề theo giới hạn cột.</summary>
    public static string Title(string prefix, string? detail)
    {
        var text = string.IsNullOrWhiteSpace(detail) ? prefix : $"{prefix}: {detail.Trim()}";
        return text.Length <= StudyItem.TitleMaxLength
            ? text
            : text[..(StudyItem.TitleMaxLength - 1)] + "…";
    }
}
