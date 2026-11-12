using Mediator;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging;
using TutorPlatform.Application.Ai.Abstractions;
using TutorPlatform.Application.Ai.Rag;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Domain.Tutors;

namespace TutorPlatform.Application.Ai.Matching;

/// <summary>
/// Việc nền (A15): nhận tối đa <paramref name="BatchSize"/> hồ sơ đang <c>embedding_stale</c>. Hồ sơ không còn <c>Approved</c> thì
/// xoá embedding; còn lại dựng văn bản công khai, băm, và chỉ embed lại khi băm hoặc model đổi. Máy chạy mô hình tắt thì không nhận
/// việc (cờ giữ nguyên); lỗi giữa chừng thì đặt lại cờ để lần sau thử lại. Trả số hồ sơ đã động tới.
/// </summary>
public sealed record SyncTutorEmbeddingsCommand(int BatchSize = 20) : ICommand<int>;

public sealed partial class SyncTutorEmbeddingsCommandHandler(
    IAppDbContext db,
    IQueryExecutor executor,
    ITutorEmbeddingStore store,
    IEmbeddingGenerator<string, Embedding<float>> embeddings,
    IAiAvailability availability,
    AiSettings settings,
    TimeProvider time,
    ILogger<SyncTutorEmbeddingsCommandHandler> logger
) : ICommandHandler<SyncTutorEmbeddingsCommand, int>
{
    private static readonly TimeSpan LeaseDuration = TimeSpan.FromMinutes(5);

    public async ValueTask<int> Handle(
        SyncTutorEmbeddingsCommand command,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(command);
        var snapshot = await availability.GetAsync(cancellationToken);
        if (!snapshot.EmbeddingsAvailable)
        {
            return 0;
        }

        var now = time.GetUtcNow();
        // Lease tròn giây (timestamptz so sánh bằng nhau tuyệt đối); tiến trình chết thì hết lease là hồ sơ được nhận lại.
        var leaseUntil = new DateTimeOffset(
            (now + LeaseDuration).UtcDateTime.Ticks
                / TimeSpan.TicksPerSecond
                * TimeSpan.TicksPerSecond,
            TimeSpan.Zero
        );
        var ids = await store.ClaimStaleAsync(
            command.BatchSize,
            now,
            leaseUntil,
            cancellationToken
        );
        for (var i = 0; i < ids.Count; i++)
        {
            try
            {
                await SyncOneAsync(ids[i], cancellationToken);
                // Chỉ xoá cờ stale SAU khi đã ghi xong; hồ sơ bị sửa giữa chừng (mất lease) vẫn stale cho vòng sau.
                await store.CompleteAsync(ids[i], leaseUntil, cancellationToken);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                await store.ReleaseAsync([.. ids.Skip(i)], CancellationToken.None);
                throw;
            }
            catch (Exception ex)
            {
                // Lỗi mạng làm cả lô dừng; lỗi khác chỉ hồ sơ này thử lại (vòng sau).
                var network = AiFailure.IsConnectionFailure(ex);
                if (network)
                {
                    availability.ReportConnectionFailure();
                }

                await store.ReleaseAsync(
                    network ? [.. ids.Skip(i)] : [ids[i]],
                    CancellationToken.None
                );
                SyncLog.Failed(logger, ids[i], ex.GetType().Name);
                if (network)
                {
                    break;
                }
            }
        }

        return ids.Count;
    }

    private async Task SyncOneAsync(Guid id, CancellationToken cancellationToken)
    {
        var profile = await executor.FirstOrDefaultAsync(
            db.TutorProfiles.Where(p => p.Id == id),
            cancellationToken
        );
        if (profile is null)
        {
            return;
        }

        if (profile.Status != TutorStatus.Approved)
        {
            await store.DeleteAsync(id, cancellationToken);
            return;
        }

        var subjects = await executor.ToListAsync(
            from ts in db.TutorSubjects
            where ts.TutorProfileId == id
            join s in db.Subjects on ts.SubjectId equals s.Id
            join g in db.GradeLevels on ts.GradeLevelId equals g.Id
            select new { Subject = s.Name, Grade = g.Name },
            cancellationToken
        );
        var text = TutorEmbeddingText.Build(
            new TutorEmbeddingSource(
                profile.Bio,
                profile.YearsOfExperience,
                profile.TeachingMode,
                profile.Area,
                [.. subjects.Select(s => (s.Subject, s.Grade))]
            )
        );
        var hash = TutorEmbeddingText.Hash(text);
        var stored = await store.GetAsync(id, cancellationToken);
        if (stored?.ContentHash == hash && stored.Model == settings.EmbeddingModel)
        {
            return;
        }

        var generated = await embeddings.GenerateAsync(
            [EmbeddingPrefixes.Document + text],
            cancellationToken: cancellationToken
        );
        var vector = generated[0].Vector.ToArray();
        if (vector.Length != settings.EmbeddingDimensions)
        {
            throw new InvalidOperationException("Số chiều embedding không khớp cấu hình.");
        }

        await store.UpsertAsync(
            id,
            hash,
            settings.EmbeddingModel,
            vector,
            time.GetUtcNow(),
            cancellationToken
        );
    }

    private static partial class SyncLog
    {
        [LoggerMessage(
            Level = LogLevel.Warning,
            Message = "Đồng bộ embedding gia sư {TutorProfileId} lỗi ({ExceptionType}), sẽ thử lại"
        )]
        public static partial void Failed(
            ILogger logger,
            Guid tutorProfileId,
            string exceptionType
        );
    }
}
