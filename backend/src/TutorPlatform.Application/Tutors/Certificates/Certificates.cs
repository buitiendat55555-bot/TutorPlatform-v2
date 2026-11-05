using FluentValidation;
using Mediator;
using Microsoft.Extensions.Logging;
using TutorPlatform.Application.Auth;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Application.Common.Files;
using TutorPlatform.Application.Common.Results;
using TutorPlatform.Application.Resources;
using TutorPlatform.Application.Tutors.Abstractions;
using TutorPlatform.Application.Tutors.Common;
using TutorPlatform.Domain.Common;
using TutorPlatform.Domain.Tutors;

namespace TutorPlatform.Application.Tutors.Certificates;

/// <summary>
/// Gia sư tải lên một bằng cấp (D10): PDF/JPEG/PNG nhận diện bằng magic bytes và khớp đuôi tên file, ≤ 5 MB, tối đa
/// 10 file. Luồng <paramref name="Content"/> thuộc về bên gọi (handler không đóng). Hồ sơ <c>Rejected</c> ⇒ nộp lại.
/// </summary>
public sealed record UploadTutorCertificateCommand(
    string? Title,
    Stream? Content,
    string? FileName,
    long Length
) : ICommand<Result<TutorCertificateDto>>;

public sealed class UploadTutorCertificateCommandValidator
    : AbstractValidator<UploadTutorCertificateCommand>
{
    public UploadTutorCertificateCommandValidator()
    {
        RuleFor(x => x.Title)
            .Must(t =>
                !string.IsNullOrWhiteSpace(t) && t.Trim().Length <= TutorCertificate.TitleMaxLength
            )
            .WithMessage(
                TutorValidation.Format(
                    Messages.CertificateTitleRequired,
                    TutorCertificate.TitleMaxLength
                )
            );
    }
}

public sealed partial class UploadTutorCertificateCommandHandler(
    ITutorProfileRepository profiles,
    IAppDbContext db,
    IFileStorage storage,
    ICurrentUser currentUser,
    TimeProvider time,
    ILogger<UploadTutorCertificateCommandHandler> logger
) : ICommandHandler<UploadTutorCertificateCommand, Result<TutorCertificateDto>>
{
    public const string StorageCategory = "certificates";

    /// <summary>Đuôi file dài hơn mức này coi là bất thường khi cắt tên (vd. ".docx" dài 5).</summary>
    private const int MaxExtensionLength = 16;

    public async ValueTask<Result<TutorCertificateDto>> Handle(
        UploadTutorCertificateCommand command,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(command);
        if (currentUser.UserId is not { } userId)
        {
            return AuthErrors.Unauthenticated;
        }

        if (command.Content is null)
        {
            return TutorErrors.FileRequired;
        }

        if (command.Length <= 0)
        {
            return TutorErrors.FileEmpty;
        }

        if (command.Length > TutorCertificate.MaxFileSizeBytes)
        {
            return TutorErrors.FileTooLarge;
        }

        var profile = await profiles.GetByUserIdAsync(userId, cancellationToken);
        if (profile is null)
        {
            return TutorErrors.ProfileNotFound;
        }

        if (profile.Certificates.Count >= TutorProfile.MaxCertificates)
        {
            return TutorErrors.TooManyCertificates;
        }

        // Cần luồng seek được để đọc magic bytes rồi lưu từ đầu; file ≤ 5 MB nên chép vào bộ nhớ khi cần.
        await using var buffered = command.Content.CanSeek ? null : new MemoryStream();
        var content = command.Content;
        if (buffered is not null)
        {
            await command.Content.CopyToAsync(buffered, cancellationToken);
            content = buffered;
        }

        var kind = await FileSignature.DetectMatchingAsync(
            content,
            command.FileName,
            cancellationToken
        );
        if (kind is null)
        {
            return TutorErrors.FileInvalidType;
        }

        var fileName = SafeFileName(command.FileName!, kind);
        var key = await storage.SaveAsync(
            StorageCategory,
            content,
            kind.Extension,
            cancellationToken
        );
        try
        {
            var certificate = profile.AddCertificate(
                command.Title!,
                key,
                fileName,
                kind.ContentType,
                command.Length,
                time.GetUtcNow()
            );
            TutorValidation.ResubmitIfRejected(profile);
            await db.SaveChangesAsync(cancellationToken);
            return TutorProfileMapper.ToDto(certificate);
        }
        catch (DomainException ex)
        {
            await DeleteOrphanAsync(key);
            return TutorErrors.FromDomain(ex);
        }
        catch (ConcurrencyConflictException)
        {
            // Tải song song: hồ sơ vừa thêm bằng khác — không vượt giới hạn 10 bằng, client thử lại.
            await DeleteOrphanAsync(key);
            return TutorErrors.ConcurrencyConflict;
        }
        catch
        {
            // Lưu DB thất bại → dọn file mồ côi (best-effort) rồi để lỗi đi tiếp.
            await DeleteOrphanAsync(key);
            throw;
        }
    }

    /// <summary>Chỉ giữ tên (bỏ đường dẫn), cắt độ dài, giữ đuôi khớp loại file.</summary>
    public static string SafeFileName(string fileName, FileKind kind)
    {
        var name = Path.GetFileName(fileName.Replace('\\', '/').Trim());
        name = new string(name.Where(c => !char.IsControl(c) && c != '"').ToArray());
        // "..", "..." là thành phần đường dẫn chứ không phải tên file.
        if (
            string.IsNullOrWhiteSpace(Path.GetFileNameWithoutExtension(name))
            || name.Trim().Trim('.').Length == 0
        )
        {
            name = "certificate" + kind.Extension;
        }

        if (name.Length > TutorCertificate.FileNameMaxLength)
        {
            // Đuôi do client gửi có thể dài bất thường ("a." + 300 ký tự) → thay bằng đuôi chuẩn của loại file để
            // phép cắt không âm (trước đây ném ArgumentOutOfRangeException → 500).
            var extension = Path.GetExtension(name);
            if (extension.Length > MaxExtensionLength)
            {
                extension = kind.Extension;
            }

            name = name[..(TutorCertificate.FileNameMaxLength - extension.Length)] + extension;
        }

        return name;
    }

    private async Task DeleteOrphanAsync(string key)
    {
        try
        {
            await storage.DeleteAsync(key, CancellationToken.None);
        }
#pragma warning disable CA1031 // Dọn dẹp best-effort: không để lỗi xoá file che lỗi gốc.
        catch (Exception ex)
#pragma warning restore CA1031
        {
            LogOrphanCleanupFailed(logger, ex, key);
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Không xoá được file mồ côi {StorageKey}")]
    private static partial void LogOrphanCleanupFailed(
        ILogger logger,
        Exception exception,
        string storageKey
    );
}

/// <summary>Gia sư gỡ một bằng cấp của mình và xoá file (bằng của người khác → 404).</summary>
public sealed record DeleteTutorCertificateCommand(Guid CertificateId) : ICommand<Result>;

public sealed partial class DeleteTutorCertificateCommandHandler(
    ITutorProfileRepository profiles,
    IAppDbContext db,
    IFileStorage storage,
    ICurrentUser currentUser,
    ILogger<DeleteTutorCertificateCommandHandler> logger
) : ICommandHandler<DeleteTutorCertificateCommand, Result>
{
    public async ValueTask<Result> Handle(
        DeleteTutorCertificateCommand command,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(command);
        if (currentUser.UserId is not { } userId)
        {
            return AuthErrors.Unauthenticated;
        }

        var profile = await profiles.GetByUserIdAsync(userId, cancellationToken);
        var removed = profile?.RemoveCertificate(command.CertificateId);
        if (removed is null)
        {
            return TutorErrors.CertificateNotFound;
        }

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (ConcurrencyConflictException)
        {
            return TutorErrors.ConcurrencyConflict;
        }

        // Xoá file SAU khi DB đã cam kết: lỗi xoá file chỉ để lại file mồ côi (không lộ ra), không mất bản ghi.
        try
        {
            await storage.DeleteAsync(removed.StorageKey, CancellationToken.None);
        }
#pragma warning disable CA1031 // Best-effort.
        catch (Exception ex)
#pragma warning restore CA1031
        {
            LogDeleteFailed(logger, ex, removed.StorageKey);
        }

        return Result.Success();
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Không xoá được file bằng cấp {StorageKey}")]
    private static partial void LogDeleteFailed(
        ILogger logger,
        Exception exception,
        string storageKey
    );
}

/// <summary>File bằng cấp để tải về. Luồng <see cref="Content"/> do bên nhận đóng.</summary>
public sealed record CertificateFile(Stream Content, string ContentType, string FileName);

/// <summary>Gia sư tải file bằng cấp của chính mình (bằng của người khác → 404).</summary>
public sealed record GetMyCertificateFileQuery(Guid CertificateId)
    : IQuery<Result<CertificateFile>>;

/// <summary>Admin tải file bằng cấp của một hồ sơ (bằng không thuộc hồ sơ đó → 404).</summary>
public sealed record GetTutorCertificateFileQuery(Guid TutorProfileId, Guid CertificateId)
    : IQuery<Result<CertificateFile>>;

public sealed class GetMyCertificateFileQueryHandler(
    IAppDbContext db,
    IQueryExecutor executor,
    IFileStorage storage,
    ICurrentUser currentUser
) : IQueryHandler<GetMyCertificateFileQuery, Result<CertificateFile>>
{
    public async ValueTask<Result<CertificateFile>> Handle(
        GetMyCertificateFileQuery query,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(query);
        if (currentUser.UserId is not { } userId)
        {
            return AuthErrors.Unauthenticated;
        }

        var certificates =
            from c in db.TutorCertificates
            join p in db.TutorProfiles on c.TutorProfileId equals p.Id
            where c.Id == query.CertificateId && p.UserId == userId
            select c;
        return await CertificateFileReader.OpenAsync(
            certificates,
            executor,
            storage,
            cancellationToken
        );
    }
}

public sealed class GetTutorCertificateFileQueryHandler(
    IAppDbContext db,
    IQueryExecutor executor,
    IFileStorage storage
) : IQueryHandler<GetTutorCertificateFileQuery, Result<CertificateFile>>
{
    public async ValueTask<Result<CertificateFile>> Handle(
        GetTutorCertificateFileQuery query,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(query);
        return await CertificateFileReader.OpenAsync(
            db.TutorCertificates.Where(c =>
                c.Id == query.CertificateId && c.TutorProfileId == query.TutorProfileId
            ),
            executor,
            storage,
            cancellationToken
        );
    }
}

internal static class CertificateFileReader
{
    public static async Task<Result<CertificateFile>> OpenAsync(
        IQueryable<TutorCertificate> certificates,
        IQueryExecutor executor,
        IFileStorage storage,
        CancellationToken cancellationToken
    )
    {
        var certificate = await executor.FirstOrDefaultAsync(
            certificates.Select(c => new
            {
                c.StorageKey,
                c.ContentType,
                c.FileName,
            }),
            cancellationToken
        );
        if (certificate is null)
        {
            return TutorErrors.CertificateNotFound;
        }

        var stream = await storage.OpenReadAsync(certificate.StorageKey, cancellationToken);
        if (stream is null)
        {
            return TutorErrors.FileNotFound;
        }

        return new CertificateFile(stream, certificate.ContentType, certificate.FileName);
    }
}
