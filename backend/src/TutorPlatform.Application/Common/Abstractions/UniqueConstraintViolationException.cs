namespace TutorPlatform.Application.Common.Abstractions;

/// <summary>
/// <see cref="IAppDbContext.SaveChangesAsync"/> vi phạm ràng buộc unique (vd. hai request song song cùng tạo một bản
/// ghi 1-1). Infrastructure chuyển lỗi của provider (PostgreSQL <c>23505</c>) sang exception này để handler trả 409 mà
/// không phụ thuộc Npgsql/EF Core.
/// </summary>
public sealed class UniqueConstraintViolationException : Exception
{
    public UniqueConstraintViolationException() { }

    public UniqueConstraintViolationException(string? message)
        : base(message) { }

    public UniqueConstraintViolationException(string? message, Exception? innerException)
        : base(message, innerException) { }

    public UniqueConstraintViolationException(
        string? constraintName,
        string? message,
        Exception? innerException
    )
        : base(message, innerException) => ConstraintName = constraintName;

    /// <summary>Tên ràng buộc/index bị vi phạm (vd. <c>ix_tutor_profiles_user_id</c>), nếu provider cung cấp.</summary>
    public string? ConstraintName { get; }
}
