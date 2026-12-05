using Mediator;
using Microsoft.Extensions.AI;
using TutorPlatform.Application.Ai.Abstractions;
using TutorPlatform.Application.Ai.Safety;
using TutorPlatform.Application.Ai.Structured;
using TutorPlatform.Application.Ai.Study;
using TutorPlatform.Application.Ai.Usage;
using TutorPlatform.Application.Auth;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Application.Common.Results;

namespace TutorPlatform.Application.Ai.Homework;

/// <summary>
/// Đọc đề bài từ ảnh chụp (Đợt 4). Thứ tự: đăng nhập → AI bật và sẵn sàng (503) → ảnh JPG/PNG/WebP, không quá
/// <c>AI:Vision:MaxBytes</c> (400, không tính hạn mức) → hạn mức <c>transcribe</c> (429, dùng chung với chuyển giọng nói: cùng là
/// "chuyển đầu vào thành chữ") → hàng đợi sinh → model thị giác. Ảnh không có đề ⇒ 400 <c>ai.homework_no_problem</c>. Lỗi do máy
/// hoàn lượt. Ảnh chỉ nằm trong bộ nhớ: không lưu, không log.
/// </summary>
public sealed record ReadHomeworkPhotoCommand(ReadOnlyMemory<byte> Image)
    : ICommand<Result<HomeworkPhotoDto>>;

public sealed class ReadHomeworkPhotoCommandHandler(
    ICurrentUser currentUser,
    AiPreconditions preconditions,
    AiQuotaService quota,
    IAiConcurrencyGate gate,
    IImageTextReader reader,
    AiSettings settings,
    TimeProvider time
) : ICommandHandler<ReadHomeworkPhotoCommand, Result<HomeworkPhotoDto>>
{
    public async ValueTask<Result<HomeworkPhotoDto>> Handle(
        ReadHomeworkPhotoCommand command,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(command);
        if (currentUser.UserId is not { } userId)
        {
            return AuthErrors.Unauthenticated;
        }

        if (await preconditions.CheckChatAsync(cancellationToken) is { } unavailable)
        {
            return unavailable;
        }

        var mediaType = HomeworkImage.MediaType(command.Image.Span);
        if (
            mediaType is null
            || command.Image.Length == 0
            || command.Image.Length > settings.Vision.MaxBytes
        )
        {
            return AiErrors.ImageInvalid(settings.Vision.MaxBytes / (1024 * 1024));
        }

        if (await quota.TryReserveTranscribeAsync(userId, cancellationToken) is { } exceeded)
        {
            return exceeded;
        }

        var lease = await gate.AcquireAsync(userId, cancellationToken);
        if (lease.IsFailure)
        {
            await quota.RefundTranscribeAsync(userId, CancellationToken.None);
            return lease.Error;
        }

        using var held = lease.Value;
        var started = time.GetTimestamp();
        var read = await reader.ReadAsync(command.Image, mediaType, cancellationToken);
        if (read.IsFailure)
        {
            if (AiErrors.IsMachineFault(read.Error))
            {
                await quota.RefundTranscribeAsync(userId, CancellationToken.None);
            }

            return read.Error;
        }

        var problem = HomeworkImage.CleanProblem(read.Value);
        if (problem.Length < HomeworkLimits.ProblemMin)
        {
            return AiErrors.HomeworkNoProblem;
        }

        return new HomeworkPhotoDto(problem, (long)time.GetElapsedTime(started).TotalMilliseconds);
    }
}

/// <summary>
/// Gợi ý giải bài tập từng bước (đề đã đọc từ ảnh và được người dùng xem/sửa, hoặc tự gõ). Thứ tự: đăng nhập → độ dài đề (400)
/// → kiểm duyệt (400 <c>ai.content_blocked</c>) → AI sẵn sàng (503) → hạn mức <c>generate</c> (429) → hàng đợi → sinh JSON có
/// schema. Không lưu: đề bài và gợi ý chỉ trả về client.
/// </summary>
public sealed record GetHomeworkHintsCommand(string? Problem) : ICommand<Result<HomeworkHintsDto>>;

public sealed class GetHomeworkHintsCommandHandler(
    ICurrentUser currentUser,
    AiInputGuard guard,
    AiPreconditions preconditions,
    AiQuotaService quota,
    IAiConcurrencyGate gate,
    StructuredGenerator generator,
    IPromptLibrary prompts,
    AiSettings settings,
    TimeProvider time
) : ICommandHandler<GetHomeworkHintsCommand, Result<HomeworkHintsDto>>
{
    public async ValueTask<Result<HomeworkHintsDto>> Handle(
        GetHomeworkHintsCommand command,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(command);
        if (currentUser.UserId is not { } userId)
        {
            return AuthErrors.Unauthenticated;
        }

        var problem = (command.Problem ?? string.Empty).Trim();
        if (problem.Length is < HomeworkLimits.ProblemMin or > HomeworkLimits.ProblemMax)
        {
            return AiErrors.HomeworkProblemInvalid(
                HomeworkLimits.ProblemMin,
                HomeworkLimits.ProblemMax
            );
        }

        var guarded = StudyContentService.GuardText(guard, problem);
        if (guarded.IsFailure)
        {
            return guarded.Error;
        }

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
        var started = time.GetTimestamp();
        var generated = await generator.GenerateAsync(
            [
                new ChatMessage(ChatRole.System, prompts.Get(PromptIds.HomeworkHints).Content),
                new ChatMessage(ChatRole.User, HomeworkSchemas.HintsMessage(guarded.Value)),
            ],
            HomeworkSchemas.HintsSpec,
            cancellationToken,
            settings.HomeworkHintsModel
        );
        if (generated.IsFailure)
        {
            if (AiErrors.IsMachineFault(generated.Error))
            {
                await quota.RefundGenerateAsync(userId, CancellationToken.None);
            }

            return generated.Error;
        }

        await quota.AddOutputTokensAsync(
            userId,
            generated.Value.OutputTokens,
            CancellationToken.None
        );
        var value = generated.Value.Value;
        return new HomeworkHintsDto(
            problem,
            [.. value.Requirements.Select(r => HomeworkSchemas.NormalizeLatex(r.Trim()))],
            [
                .. value.Steps.Select(s => new HomeworkStepDto(
                    HomeworkSchemas.NormalizeLatex(s.Title.Trim()),
                    HomeworkSchemas.NormalizeLatex(s.Hint.Trim())
                )),
            ],
            HomeworkSchemas.NormalizeLatex(value.Answer.Trim()),
            (long)time.GetElapsedTime(started).TotalMilliseconds
        );
    }
}
