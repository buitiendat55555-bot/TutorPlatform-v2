using FluentValidation;
using Mediator;
using TutorPlatform.Application.Ai.Abstractions;
using TutorPlatform.Application.Auth;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Application.Common.Results;
using TutorPlatform.Application.Resources;
using TutorPlatform.Domain.Ai;

namespace TutorPlatform.Application.Ai.Chat;

/// <summary>
/// Hỏi nhanh trợ giảng một câu, không lưu (khói/tạm thời của Task 1; Task 2 thay bằng gửi tin trong hội thoại). Kiểm
/// đăng nhập → máy chạy mô hình sẵn sàng → giành quyền sinh, rồi trả luồng sự kiện.
/// </summary>
public sealed record StreamChatCommand(string Content, AiMode Mode)
    : ICommand<Result<AssistantReply>>
{
    public const int ContentMaxLength = 2000;
}

public sealed class StreamChatCommandValidator : AbstractValidator<StreamChatCommand>
{
    public StreamChatCommandValidator()
    {
        RuleFor(x => x.Content)
            .Must(c => !string.IsNullOrWhiteSpace(c))
            .WithMessage(Messages.AiContentRequired);
        RuleFor(x => x.Content)
            .MaximumLength(StreamChatCommand.ContentMaxLength)
            .WithMessage(
                AiText.Format(Messages.AiContentTooLong, StreamChatCommand.ContentMaxLength)
            );
        RuleFor(x => x.Mode).IsInEnum().WithMessage(Messages.AiModeInvalid);
    }
}

public sealed class StreamChatCommandHandler(
    ICurrentUser currentUser,
    AiPreconditions preconditions,
    IAiConcurrencyGate gate,
    PromptBuilder prompts,
    AssistantGenerator generator,
    AiSettings settings
) : ICommandHandler<StreamChatCommand, Result<AssistantReply>>
{
    public async ValueTask<Result<AssistantReply>> Handle(
        StreamChatCommand command,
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

        var lease = await gate.AcquireAsync(userId, cancellationToken);
        if (lease.IsFailure)
        {
            return lease.Error;
        }

        var built = prompts.Build(
            new PromptContext(command.Mode, command.Content.Trim(), History: [])
        );
        var meta = new AiMetaEvent(
            null,
            null,
            null,
            command.Mode,
            built.Version,
            settings.ChatModel,
            Grounded: false
        );
        var request = new GenerationRequest(built.Messages, meta, []);
        return new AssistantReply(
            ct => generator.StreamAsync(request, new GenerationOutcome(), null, ct),
            lease.Value
        );
    }
}
