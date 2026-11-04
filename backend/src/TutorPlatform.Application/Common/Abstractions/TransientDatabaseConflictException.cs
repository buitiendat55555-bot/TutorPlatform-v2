namespace TutorPlatform.Application.Common.Abstractions;

/// <summary>
/// <see cref="IAppDbContext.SaveChangesAsync"/> bị CSDL huỷ vì xung đột tạm thời giữa các giao dịch song song —
/// deadlock (PostgreSQL <c>40P01</c>) hoặc lỗi tuần tự hoá (<c>40001</c>). Giao dịch đã rollback, không có gì được
/// ghi; handler có thể đọc lại và thử lại. Ví dụ: nhiều học viên đặt cùng khung giờ cùng lúc — mỗi lệnh INSERT chèn
/// mục index GiST của exclusion constraint rồi chờ giao dịch kia, hai bên chờ nhau và PostgreSQL huỷ một bên bằng
/// <c>40P01</c> thay vì <c>23P01</c>.
/// </summary>
public sealed class TransientDatabaseConflictException : Exception
{
    public TransientDatabaseConflictException() { }

    public TransientDatabaseConflictException(string? message)
        : base(message) { }

    public TransientDatabaseConflictException(string? message, Exception? innerException)
        : base(message, innerException) { }
}
