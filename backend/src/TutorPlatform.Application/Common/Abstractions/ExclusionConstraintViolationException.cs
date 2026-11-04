namespace TutorPlatform.Application.Common.Abstractions;

/// <summary>
/// <see cref="IAppDbContext.SaveChangesAsync"/> vi phạm exclusion constraint (PostgreSQL <c>23P01</c>), vd. hai buổi
/// học chồng giờ của cùng gia sư được lưu song song (D1). Infrastructure dịch lỗi của provider sang exception này để
/// handler trả 409 mà không phụ thuộc Npgsql/EF Core.
/// </summary>
public sealed class ExclusionConstraintViolationException : Exception
{
    public ExclusionConstraintViolationException() { }

    public ExclusionConstraintViolationException(string? message)
        : base(message) { }

    public ExclusionConstraintViolationException(string? message, Exception? innerException)
        : base(message, innerException) { }

    public ExclusionConstraintViolationException(
        string? constraintName,
        string? message,
        Exception? innerException
    )
        : base(message, innerException) => ConstraintName = constraintName;

    /// <summary>Tên ràng buộc bị vi phạm (vd. <c>ex_booking_sessions_tutor_no_overlap</c>), nếu provider cung cấp.</summary>
    public string? ConstraintName { get; }
}
