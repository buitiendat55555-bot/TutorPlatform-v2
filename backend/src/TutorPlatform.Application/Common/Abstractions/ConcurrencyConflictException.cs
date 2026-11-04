namespace TutorPlatform.Application.Common.Abstractions;

/// <summary>
/// <see cref="IAppDbContext.SaveChangesAsync"/> phát hiện bản ghi đã bị request khác sửa kể từ lúc đọc (concurrency
/// token không khớp — vd. <c>xmin</c> của <c>bookings</c>). Infrastructure dịch <c>DbUpdateConcurrencyException</c>
/// sang exception này để handler trả 409 thay vì ghi đè thay đổi của người khác.
/// </summary>
public sealed class ConcurrencyConflictException : Exception
{
    public ConcurrencyConflictException() { }

    public ConcurrencyConflictException(string? message)
        : base(message) { }

    public ConcurrencyConflictException(string? message, Exception? innerException)
        : base(message, innerException) { }
}
