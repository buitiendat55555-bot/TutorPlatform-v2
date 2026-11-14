using Mediator;
using Microsoft.Extensions.Logging;
using TutorPlatform.Application.Auth;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Application.Common.Files;
using TutorPlatform.Application.Common.Results;
using TutorPlatform.Application.Resources;
using TutorPlatform.Application.Tutors.Common;
using TutorPlatform.Domain.Tutors;

namespace TutorPlatform.Application.Users.Avatar;

/// <summary>Truy cập khoá file ảnh đại diện của tài khoản (Infrastructure cài trên bảng người dùng).</summary>
public interface IUserAvatars
{
    Task<string?> GetKeyAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>Đặt (hoặc xoá khi <c>null</c>) khoá ảnh; <c>false</c> nếu không có tài khoản.</summary>
    Task<bool> SetKeyAsync(Guid userId, string? key, CancellationToken cancellationToken = default);
}

/// <summary>
/// URL ảnh đại diện tương đối (<c>/api/users/{id}/avatar?v=...</c>); <c>null</c> khi chưa có ảnh — client tự vẽ chữ cái
/// đầu, API không bịa ảnh. Tham số <c>v</c> là tên file (đổi ảnh ⇒ URL đổi ⇒ cache trình duyệt tự làm mới).
/// </summary>
public static class AvatarUrls
{
    /// <summary>Ảnh của một tài khoản (route cần đăng nhập) — dùng cho chính người dùng.</summary>
    public static string? ForUser(Guid userId, string? avatarKey) =>
        string.IsNullOrEmpty(avatarKey)
            ? null
            : $"/api/users/{userId:D}/avatar?v={Path.GetFileNameWithoutExtension(avatarKey)}";

    /// <summary>Ảnh công khai của gia sư, theo id hồ sơ (không lộ id người dùng).</summary>
    public static string? ForTutor(Guid tutorProfileId, string? avatarKey) =>
        string.IsNullOrEmpty(avatarKey)
            ? null
            : $"/api/tutors/{tutorProfileId:D}/avatar?v={Path.GetFileNameWithoutExtension(avatarKey)}";
}

/// <summary>
/// Ảnh đại diện chỉ nhận PNG, JPEG, WebP — nhận diện bằng magic bytes (không tin <c>Content-Type</c> hay đuôi tên file);
/// SVG/GIF/HTML bị từ chối.
/// </summary>
public static class AvatarSignature
{
    public const long MaxBytes = 2 * 1024 * 1024;

    private const int HeaderLength = 12;

    public static readonly FileKind WebP = new("image/webp", ".webp", [".webp"]);

    public static FileKind? Detect(ReadOnlySpan<byte> header)
    {
        if (
            header.Length >= HeaderLength
            && header[..4].SequenceEqual("RIFF"u8)
            && header.Slice(8, 4).SequenceEqual("WEBP"u8)
        )
        {
            return WebP;
        }

        return FileSignature.Detect(header) is { } kind && kind != FileSignature.Pdf ? kind : null;
    }

    public static async Task<FileKind?> DetectAsync(
        Stream content,
        CancellationToken cancellationToken = default
    )
    {
        ArgumentNullException.ThrowIfNull(content);
        var buffer = new byte[HeaderLength];
        content.Position = 0;
        var read = await content.ReadAtLeastAsync(
            buffer,
            HeaderLength,
            throwOnEndOfStream: false,
            cancellationToken
        );
        content.Position = 0;
        return Detect(buffer.AsSpan(0, read));
    }
}

public static class AvatarErrors
{
    public static Error FileRequired { get; } =
        Error.Validation("avatar.file_required", Messages.AvatarFileRequired);

    public static Error FileTooLarge { get; } =
        Error.Validation(
            "avatar.file_too_large",
            TutorValidation.Format(
                Messages.AvatarFileTooLarge,
                AvatarSignature.MaxBytes / (1024 * 1024)
            )
        );

    public static Error InvalidType { get; } =
        Error.Validation("avatar.invalid_type", Messages.AvatarInvalidType);

    public static Error NotFound { get; } =
        Error.NotFound("avatar.not_found", Messages.AvatarNotFound);
}

public sealed record AvatarDto(string AvatarUrl);

/// <summary>Tải/đổi ảnh đại diện của chính mình (id lấy từ token, không nhận id từ client). Luồng thuộc về bên gọi.</summary>
public sealed record UploadMyAvatarCommand(Stream? Content, long Length)
    : ICommand<Result<AvatarDto>>;

public sealed partial class UploadMyAvatarCommandHandler(
    IUserAvatars avatars,
    IFileStorage storage,
    ICurrentUser currentUser,
    ILogger<UploadMyAvatarCommandHandler> logger
) : ICommandHandler<UploadMyAvatarCommand, Result<AvatarDto>>
{
    public const string StorageCategory = "avatars";

    public async ValueTask<Result<AvatarDto>> Handle(
        UploadMyAvatarCommand command,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(command);
        if (currentUser.UserId is not { } userId)
        {
            return AuthErrors.Unauthenticated;
        }

        if (command.Content is null || command.Length <= 0)
        {
            return AvatarErrors.FileRequired;
        }

        if (command.Length > AvatarSignature.MaxBytes)
        {
            return AvatarErrors.FileTooLarge;
        }

        await using var buffered = command.Content.CanSeek ? null : new MemoryStream();
        var content = command.Content;
        if (buffered is not null)
        {
            // Đọc tối đa MaxBytes + 1 để chặn client nói dối Length.
            await command.Content.CopyToAsync(buffered, cancellationToken);
            content = buffered;
        }

        if (content.Length > AvatarSignature.MaxBytes)
        {
            return AvatarErrors.FileTooLarge;
        }

        var kind = await AvatarSignature.DetectAsync(content, cancellationToken);
        if (kind is null)
        {
            return AvatarErrors.InvalidType;
        }

        var oldKey = await avatars.GetKeyAsync(userId, cancellationToken);
        var key = await storage.SaveAsync(
            StorageCategory,
            content,
            kind.Extension,
            cancellationToken
        );
        try
        {
            if (!await avatars.SetKeyAsync(userId, key, cancellationToken))
            {
                await DeleteQuietlyAsync(key);
                return AuthErrors.Unauthenticated;
            }
        }
        catch
        {
            await DeleteQuietlyAsync(key);
            throw;
        }

        if (oldKey is not null)
        {
            await DeleteQuietlyAsync(oldKey);
        }

        return new AvatarDto(AvatarUrls.ForUser(userId, key)!);
    }

    private async Task DeleteQuietlyAsync(string key)
    {
        try
        {
            await storage.DeleteAsync(key, CancellationToken.None);
        }
#pragma warning disable CA1031 // Dọn file mồ côi là best-effort.
        catch (Exception ex)
#pragma warning restore CA1031
        {
            LogDeleteFailed(logger, ex.GetType().Name);
        }
    }

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "Không xoá được file ảnh đại diện cũ/mồ côi: {ErrorType}"
    )]
    private static partial void LogDeleteFailed(ILogger logger, string errorType);
}

/// <summary>Gỡ ảnh đại diện của chính mình (idempotent).</summary>
public sealed record DeleteMyAvatarCommand : ICommand<Result>;

public sealed class DeleteMyAvatarCommandHandler(
    IUserAvatars avatars,
    IFileStorage storage,
    ICurrentUser currentUser
) : ICommandHandler<DeleteMyAvatarCommand, Result>
{
    public async ValueTask<Result> Handle(
        DeleteMyAvatarCommand command,
        CancellationToken cancellationToken
    )
    {
        if (currentUser.UserId is not { } userId)
        {
            return AuthErrors.Unauthenticated;
        }

        var key = await avatars.GetKeyAsync(userId, cancellationToken);
        if (key is null)
        {
            return Result.Success();
        }

        await avatars.SetKeyAsync(userId, null, cancellationToken);
        await storage.DeleteAsync(key, CancellationToken.None);
        return Result.Success();
    }
}

/// <summary>Luồng ảnh + loại nội dung đã nhận diện lúc tải lên; bên gọi đóng luồng.</summary>
public sealed record AvatarFile(Stream Content, string ContentType);

/// <summary>Mở luồng ảnh theo khoá và suy ra loại nội dung từ đuôi do hệ thống đặt lúc tải lên.</summary>
internal static class AvatarFiles
{
    public static async Task<Result<AvatarFile>> OpenAsync(
        IFileStorage storage,
        string? key,
        CancellationToken cancellationToken
    )
    {
        if (key is null)
        {
            return AvatarErrors.NotFound;
        }

        var stream = await storage.OpenReadAsync(key, cancellationToken);
        if (stream is null)
        {
            return AvatarErrors.NotFound;
        }

        var contentType = Path.GetExtension(key).ToLowerInvariant() switch
        {
            ".png" => FileSignature.Png.ContentType,
            ".webp" => AvatarSignature.WebP.ContentType,
            _ => FileSignature.Jpeg.ContentType,
        };
        return new AvatarFile(stream, contentType);
    }
}

/// <summary>
/// Xem ảnh đại diện của một tài khoản theo id người dùng — chỉ người đã đăng nhập (route yêu cầu xác thực). Chưa có ảnh
/// hoặc không có tài khoản ⇒ 404 như nhau.
/// </summary>
public sealed record GetAvatarQuery(Guid UserId) : IQuery<Result<AvatarFile>>;

public sealed class GetAvatarQueryHandler(IUserAvatars avatars, IFileStorage storage)
    : IQueryHandler<GetAvatarQuery, Result<AvatarFile>>
{
    public async ValueTask<Result<AvatarFile>> Handle(
        GetAvatarQuery query,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(query);
        return await AvatarFiles.OpenAsync(
            storage,
            await avatars.GetKeyAsync(query.UserId, cancellationToken),
            cancellationToken
        );
    }
}

/// <summary>
/// Ảnh đại diện công khai của gia sư ĐÃ DUYỆT (hiện trên thẻ tìm kiếm), tra theo id hồ sơ gia sư để không lộ id người
/// dùng. Hồ sơ chưa duyệt/không có/chưa có ảnh ⇒ 404 như nhau.
/// </summary>
public sealed record GetTutorAvatarQuery(Guid TutorProfileId) : IQuery<Result<AvatarFile>>;

public sealed class GetTutorAvatarQueryHandler(
    IUserAvatars avatars,
    IFileStorage storage,
    IAppDbContext db,
    IQueryExecutor executor
) : IQueryHandler<GetTutorAvatarQuery, Result<AvatarFile>>
{
    public async ValueTask<Result<AvatarFile>> Handle(
        GetTutorAvatarQuery query,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(query);
        var userId = await executor.FirstOrDefaultAsync(
            db.TutorProfiles.Where(p =>
                    p.Id == query.TutorProfileId && p.Status == TutorStatus.Approved
                )
                .Select(p => (Guid?)p.UserId),
            cancellationToken
        );
        if (userId is not { } id)
        {
            return AvatarErrors.NotFound;
        }

        return await AvatarFiles.OpenAsync(
            storage,
            await avatars.GetKeyAsync(id, cancellationToken),
            cancellationToken
        );
    }
}
