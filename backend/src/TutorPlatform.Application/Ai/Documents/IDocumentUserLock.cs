namespace TutorPlatform.Application.Ai.Documents;

/// <summary>
/// Khoá theo người dùng cho thao tác thêm tài liệu: các lần tải/tạo ghi chú song song của CÙNG người dùng chạy tuần tự để
/// kiểm trùng nội dung và hạn mức dung lượng (SUM rồi INSERT) không bị race. Cài bằng PostgreSQL <c>pg_advisory_xact_lock</c>,
/// tự nhả khi giao dịch kết thúc; phải gọi trong <c>IUnitOfWork.ExecuteInTransactionAsync</c>.
/// </summary>
public interface IDocumentUserLock
{
    Task LockAsync(Guid userId, CancellationToken cancellationToken = default);
}
