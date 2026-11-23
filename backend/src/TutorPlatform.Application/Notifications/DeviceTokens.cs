using FluentValidation;
using Mediator;
using TutorPlatform.Application.Auth;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Application.Common.Results;
using TutorPlatform.Application.Resources;
using TutorPlatform.Domain.Notifications;

namespace TutorPlatform.Application.Notifications;

/// <summary>Đăng ký (hoặc làm mới) token push FCM của thiết bị hiện tại cho người dùng đang đăng nhập (idempotent).</summary>
public sealed record RegisterPushTokenCommand(string? Token, string? Platform) : ICommand<Result>;

public sealed class RegisterPushTokenCommandValidator : AbstractValidator<RegisterPushTokenCommand>
{
    public RegisterPushTokenCommandValidator()
    {
        RuleFor(x => x.Token).Must(DeviceToken.IsValidToken).WithMessage(Messages.PushTokenInvalid);
        RuleFor(x => x.Platform)
            .Must(PushPlatforms.IsValid)
            .WithMessage(Messages.PushPlatformInvalid);
    }
}

public static class PushPlatforms
{
    public static bool IsValid(string? value) => TryParse(value, out _);

    public static bool TryParse(string? value, out DevicePlatform platform)
    {
        switch (value?.Trim().ToLowerInvariant())
        {
            case "android":
                platform = DevicePlatform.Android;
                return true;
            case "ios":
                platform = DevicePlatform.Ios;
                return true;
            default:
                platform = default;
                return false;
        }
    }
}

public sealed class RegisterPushTokenCommandHandler(
    IAppDbContext db,
    IQueryExecutor executor,
    ICurrentUser currentUser,
    TimeProvider time
) : ICommandHandler<RegisterPushTokenCommand, Result>
{
    public async ValueTask<Result> Handle(
        RegisterPushTokenCommand command,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(command);
        if (currentUser.UserId is not { } userId)
        {
            return AuthErrors.Unauthenticated;
        }

        _ = PushPlatforms.TryParse(command.Platform, out var platform); // đã được validator kiểm
        var token = command.Token!.Trim();
        var hash = DeviceToken.HashOf(token);
        var now = time.GetUtcNow();

        var existing = await executor.FirstOrDefaultAsync(
            db.DeviceTokens.Where(d => d.TokenHash == hash),
            cancellationToken
        );
        if (existing is not null)
        {
            existing.Reassign(userId, platform, now);
        }
        else
        {
            db.Add(DeviceToken.Register(userId, token, platform, now));
            await TrimOldAsync(userId, cancellationToken);
        }

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (UniqueConstraintViolationException)
        {
            // Yêu cầu song song của cùng thiết bị đã lưu token này: kết quả mong muốn đã đạt.
        }

        return Result.Success();
    }

    /// <summary>Giữ tối đa <see cref="DeviceToken.MaxPerUser"/> thiết bị mỗi người: thêm mới thì bỏ các token cũ nhất.</summary>
    private async Task TrimOldAsync(Guid userId, CancellationToken cancellationToken)
    {
        var keep = DeviceToken.MaxPerUser - 1;
        var owned = await executor.ToListAsync(
            db.DeviceTokens.Where(d => d.UserId == userId).OrderByDescending(d => d.LastSeenAt),
            cancellationToken
        );
        foreach (var old in owned.Skip(keep))
        {
            db.Remove(old);
        }
    }
}

/// <summary>Gỡ token push (đăng xuất/tắt thông báo). Chỉ gỡ được token của chính mình; không có ⇒ vẫn thành công (idempotent).</summary>
public sealed record UnregisterPushTokenCommand(string? Token) : ICommand<Result>;

public sealed class UnregisterPushTokenCommandValidator
    : AbstractValidator<UnregisterPushTokenCommand>
{
    public UnregisterPushTokenCommandValidator()
    {
        RuleFor(x => x.Token).Must(DeviceToken.IsValidToken).WithMessage(Messages.PushTokenInvalid);
    }
}

public sealed class UnregisterPushTokenCommandHandler(
    IAppDbContext db,
    IQueryExecutor executor,
    ICurrentUser currentUser
) : ICommandHandler<UnregisterPushTokenCommand, Result>
{
    public async ValueTask<Result> Handle(
        UnregisterPushTokenCommand command,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(command);
        if (currentUser.UserId is not { } userId)
        {
            return AuthErrors.Unauthenticated;
        }

        var hash = DeviceToken.HashOf(command.Token!.Trim());
        // Lọc theo UserId: token của người khác coi như không có (không lộ, không xoá được — chống IDOR).
        var existing = await executor.FirstOrDefaultAsync(
            db.DeviceTokens.Where(d => d.TokenHash == hash && d.UserId == userId),
            cancellationToken
        );
        if (existing is not null)
        {
            db.Remove(existing);
            await db.SaveChangesAsync(cancellationToken);
        }

        return Result.Success();
    }
}
