namespace TutorPlatform.Application.QuizBattle;

/// <summary>
/// Khoá theo người dùng cho thao tác chiếm suất "trận đang mở" (tạo phòng / vào phòng): kiểm
/// <see cref="QuizBattleSettings.MaxOpenMatchesPerUser"/> rồi chèn chạy tuần tự cho CÙNG người dùng nên các yêu cầu song
/// song không cùng lọt qua trần. Cài bằng PostgreSQL <c>pg_advisory_xact_lock</c>, tự nhả khi giao dịch kết thúc; phải gọi
/// trong <c>IUnitOfWork.ExecuteInTransactionAsync</c>.
/// </summary>
public interface IQuizBattleUserLock
{
    Task LockAsync(Guid userId, CancellationToken cancellationToken = default);
}
