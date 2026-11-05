using TutorPlatform.Application.Common.Results;
using TutorPlatform.Application.Resources;
using TutorPlatform.Application.Tutors.Common;
using TutorPlatform.Domain.Common;
using TutorPlatform.Domain.Tutors;

namespace TutorPlatform.Application.Tutors;

/// <summary>Lỗi nghiệp vụ của module gia sư (<c>tutor.*</c>) và file tải lên (<c>file.*</c>).</summary>
public static class TutorErrors
{
    /// <summary>Gia sư hiện tại chưa tạo hồ sơ (gọi <c>PUT /api/tutors/me/profile</c> trước).</summary>
    public static Error ProfileNotFound { get; } =
        Error.NotFound("tutor.profile_not_found", Messages.TutorProfileNotFound);

    /// <summary>Không có hồ sơ với id này (admin).</summary>
    public static Error NotFound { get; } =
        Error.NotFound("tutor.not_found", Messages.TutorNotFound);

    /// <summary>Bằng cấp không tồn tại HOẶC thuộc gia sư khác — cùng 404 để không lộ sự tồn tại (chống IDOR).</summary>
    public static Error CertificateNotFound { get; } =
        Error.NotFound("tutor.certificate_not_found", Messages.TutorCertificateNotFound);

    /// <summary>Hồ sơ vừa được tạo bởi request song song khác (unique <c>user_id</c>) → 409.</summary>
    public static Error ProfileConflict { get; } =
        Error.Conflict("tutor.profile_conflict", Messages.TutorProfileAlreadyExists);

    /// <summary>Hồ sơ (hoặc tập con) vừa bị request song song khác sửa (xmin lệch) → 409.</summary>
    public static Error ConcurrencyConflict { get; } =
        Error.Conflict("tutor.concurrency_conflict", Messages.TutorConcurrencyConflict);

    public static Error InvalidStatusForReview { get; } =
        Error.Conflict("tutor.invalid_status", Messages.TutorReviewInvalidStatus);

    public static Error SubjectNotFound { get; } =
        Error.Validation("tutor.invalid_subject", Messages.TutorSubjectNotFound);

    public static Error GradeLevelNotFound { get; } =
        Error.Validation("tutor.invalid_grade_level", Messages.TutorGradeLevelNotFound);

    public static Error TooManyCertificates { get; } =
        Error.Validation(
            "tutor.too_many_certificates",
            TutorValidation.Format(Messages.TutorTooManyCertificates, TutorProfile.MaxCertificates)
        );

    public static Error FileRequired { get; } =
        Error.Validation("file.required", Messages.FileRequired);

    public static Error FileEmpty { get; } = Error.Validation("file.empty", Messages.FileEmpty);

    public static Error FileTooLarge { get; } =
        Error.Validation(
            "file.too_large",
            TutorValidation.Format(
                Messages.FileTooLarge,
                TutorCertificate.MaxFileSizeBytes / (1024 * 1024)
            )
        );

    public static Error FileInvalidType { get; } =
        Error.Validation("file.invalid_type", Messages.FileInvalidType);

    /// <summary>Bản ghi còn nhưng file trên kho đã mất.</summary>
    public static Error FileNotFound { get; } =
        Error.NotFound("file.not_found", Messages.FileNotFound);

    /// <summary>Vi phạm bất biến miền (chốt chặn sau validator) → 400 giữ nguyên mã và thông điệp của miền.</summary>
    public static Error FromDomain(DomainException exception)
    {
        ArgumentNullException.ThrowIfNull(exception);
        return Error.Validation(exception.Code, exception.Message);
    }
}
