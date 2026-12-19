using System.Diagnostics;
using System.Threading.Channels;
using FluentValidation;
using Mediator;
using TutorPlatform.Application.Auth;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Application.Common.Results;
using TutorPlatform.Application.Notifications;
using TutorPlatform.Application.Resources;
using TutorPlatform.Domain.Notifications;

namespace TutorPlatform.Application.Ai.Study;

/// <summary>Bước của việc soạn bài ôn chạy nền (Đợt 8) — app hiện "đang đọc lời giảng → soạn thẻ → soạn quiz".</summary>
public enum SessionReviewStep
{
    /// <summary>Chờ tới lượt (máy chỉ soạn một bài ôn một lúc).</summary>
    Queued,

    /// <summary>Đang đọc lời giảng + tóm tắt đã gom.</summary>
    Reading,

    Flashcards,
    Quiz,
    Done,
    Failed,
}

/// <summary>
/// Trạng thái một việc soạn bài ôn. <see cref="QueuePosition"/>: số việc đứng trước (0 = đang chạy hoặc tới lượt).
/// <see cref="Review"/> có khi <see cref="Step"/> = Done; <see cref="ErrorCode"/>/<see cref="ErrorMessage"/> khi Failed.
/// </summary>
public sealed record SessionReviewJobDto(
    Guid Id,
    Guid SessionId,
    SessionReviewStep Step,
    int QueuePosition,
    SessionReviewDto? Review,
    string? ErrorCode,
    string? ErrorMessage,
    string Model,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    bool FastMode = false
);

/// <summary>
/// Hàng đợi + trạng thái việc soạn bài ôn trong BỘ NHỚ (singleton). Một worker nền đọc tuần tự (GPU chỉ chạy một model một lúc).
/// Giới hạn trung thực: API khởi động lại thì việc đang chờ/chạy mất (thẻ/quiz đã lưu vẫn còn trong "Nội dung ôn tập");
/// chỉ đúng với một instance API — giống Quiz Battle và hàng đợi chép lời giảng.
/// </summary>
public sealed class SessionReviewJobs(TimeProvider time)
{
    /// <summary>Tối đa việc đang chờ + đang chạy trên toàn máy (hơn ⇒ 503 ai.busy).</summary>
    public const int Capacity = 20;

    /// <summary>Tối đa việc đang chờ/chạy của MỘT người (khác buổi) — hơn ⇒ 409 ai.generation_in_progress.</summary>
    public const int PerUser = 2;

    /// <summary>Việc đã xong/lỗi được giữ để app đọc lại kết quả (kể cả khi rời màn rồi quay lại).</summary>
    public static readonly TimeSpan Retention = TimeSpan.FromHours(6);

    private readonly Lock _gate = new();
    private readonly Dictionary<Guid, Job> _jobs = [];
    private readonly Channel<Guid> _queue = Channel.CreateUnbounded<Guid>(
        new UnboundedChannelOptions { SingleReader = true }
    );
    private long _sequence;

    private sealed class Job
    {
        public required Guid Id { get; init; }
        public required SessionReviewPlan Plan { get; init; }
        public required string Model { get; init; }
        public bool FastMode { get; init; }
        public required long Sequence { get; init; }
        public required DateTimeOffset CreatedAt { get; init; }
        public DateTimeOffset UpdatedAt { get; set; }
        public SessionReviewStep Step { get; set; }
        public SessionReviewDto? Review { get; set; }
        public Error? Error { get; set; }

        public bool Active => Step is not (SessionReviewStep.Done or SessionReviewStep.Failed);
    }

    /// <summary>Việc đang chờ/chạy của người này cho buổi này (bấm lại thì trả việc cũ, không soạn hai lần).</summary>
    public SessionReviewJobDto? FindActive(Guid userId, Guid sessionId)
    {
        lock (_gate)
        {
            var job = _jobs.Values.FirstOrDefault(j =>
                j.Active && j.Plan.UserId == userId && j.Plan.SessionId == sessionId
            );
            return job is null ? null : ToDto(job);
        }
    }

    /// <param name="fastMode">Đợt 10: soạn bằng model 3B của chế độ demo nhanh — app ước lượng thời gian theo đúng chế độ.</param>
    public Result<SessionReviewJobDto> Enqueue(
        SessionReviewPlan plan,
        string model,
        bool fastMode = false
    )
    {
        ArgumentNullException.ThrowIfNull(plan);
        lock (_gate)
        {
            Prune();
            var active = _jobs.Values.Where(j => j.Active).ToList();
            if (
                active.FirstOrDefault(j =>
                    j.Plan.UserId == plan.UserId && j.Plan.SessionId == plan.SessionId
                ) is
                { } existing
            )
            {
                return ToDto(existing);
            }

            if (active.Count(j => j.Plan.UserId == plan.UserId) >= PerUser)
            {
                return AiErrors.GenerationInProgress;
            }

            if (active.Count >= Capacity)
            {
                return AiErrors.Busy;
            }

            var now = time.GetUtcNow();
            var job = new Job
            {
                Id = Guid.CreateVersion7(),
                Plan = plan,
                Model = model,
                FastMode = fastMode,
                Sequence = ++_sequence,
                CreatedAt = now,
                UpdatedAt = now,
                Step = SessionReviewStep.Queued,
            };
            _jobs[job.Id] = job;
            _queue.Writer.TryWrite(job.Id);
            return ToDto(job);
        }
    }

    /// <summary>Việc của người gọi (của người khác ⇒ <c>null</c>, endpoint trả 404 như không tồn tại).</summary>
    public SessionReviewJobDto? Find(Guid jobId, Guid userId)
    {
        lock (_gate)
        {
            return _jobs.TryGetValue(jobId, out var job) && job.Plan.UserId == userId
                ? ToDto(job)
                : null;
        }
    }

    /// <summary>Việc mới nhất của người gọi cho một buổi — app mở lại màn bài ôn thì nối tiếp tiến trình/kết quả.</summary>
    public SessionReviewJobDto? Latest(Guid userId, Guid sessionId)
    {
        lock (_gate)
        {
            Prune();
            var job = _jobs
                .Values.Where(j => j.Plan.UserId == userId && j.Plan.SessionId == sessionId)
                .MaxBy(j => j.Sequence);
            return job is null ? null : ToDto(job);
        }
    }

    public IAsyncEnumerable<Guid> ReadAllAsync(CancellationToken cancellationToken) =>
        _queue.Reader.ReadAllAsync(cancellationToken);

    /// <summary>Worker nhận việc: chuyển sang <see cref="SessionReviewStep.Reading"/>, trả kế hoạch (null nếu không còn).</summary>
    public SessionReviewPlan? Begin(Guid jobId)
    {
        lock (_gate)
        {
            if (!_jobs.TryGetValue(jobId, out var job) || job.Step != SessionReviewStep.Queued)
            {
                return null;
            }

            Set(job, SessionReviewStep.Reading);
            return job.Plan;
        }
    }

    public void Report(Guid jobId, SessionReviewStep step)
    {
        lock (_gate)
        {
            if (_jobs.TryGetValue(jobId, out var job) && job.Active)
            {
                Set(job, step);
            }
        }
    }

    public void Complete(Guid jobId, SessionReviewDto review)
    {
        lock (_gate)
        {
            if (_jobs.TryGetValue(jobId, out var job))
            {
                job.Review = review;
                Set(job, SessionReviewStep.Done);
            }
        }
    }

    /// <summary>Kế hoạch của việc (để báo lỗi trong scope mới khi việc sập).</summary>
    public SessionReviewPlan? PlanOf(Guid jobId)
    {
        lock (_gate)
        {
            return _jobs.TryGetValue(jobId, out var job) ? job.Plan : null;
        }
    }

    public void Fail(Guid jobId, Error error)
    {
        lock (_gate)
        {
            if (_jobs.TryGetValue(jobId, out var job))
            {
                job.Error = error;
                Set(job, SessionReviewStep.Failed);
            }
        }
    }

    private void Set(Job job, SessionReviewStep step)
    {
        job.Step = step;
        job.UpdatedAt = time.GetUtcNow();
    }

    private void Prune()
    {
        var cutoff = time.GetUtcNow() - Retention;
        foreach (
            var id in _jobs
                .Values.Where(j => !j.Active && j.UpdatedAt < cutoff)
                .Select(j => j.Id)
                .ToList()
        )
        {
            _jobs.Remove(id);
        }
    }

    private SessionReviewJobDto ToDto(Job job) =>
        new(
            job.Id,
            job.Plan.SessionId,
            job.Step,
            job.Step == SessionReviewStep.Queued
                ? _jobs.Values.Count(j => j.Active && j.Sequence < job.Sequence)
                : 0,
            job.Review,
            job.Error?.Code,
            job.Error?.Description,
            job.Model,
            job.CreatedAt,
            job.UpdatedAt,
            job.FastMode
        );
}

/// <summary>
/// Đợt 8 — bắt đầu soạn bài ôn CHẠY NỀN (thay vì giữ yêu cầu 1–3 phút): kiểm quyền + gom nguồn ngay (lỗi 404/409/400 trả
/// luôn), máy chạy mô hình không sẵn sàng ⇒ 503 ngay; rồi xếp hàng và trả 202 kèm trạng thái việc. Đang có việc cho buổi này
/// ⇒ trả lại việc đó. Xong/lỗi đều có thông báo (kể cả khi học viên đã rời màn hình).
/// </summary>
public sealed record StartSessionReviewJobCommand(Guid SessionId)
    : ICommand<Result<SessionReviewJobDto>>;

public sealed class StartSessionReviewJobCommandValidator
    : AbstractValidator<StartSessionReviewJobCommand>
{
    public StartSessionReviewJobCommandValidator() =>
        RuleFor(x => x.SessionId)
            .NotEqual(Guid.Empty)
            .WithMessage(Messages.AiReviewSessionRequired);
}

public sealed class StartSessionReviewJobCommandHandler(
    ICurrentUser currentUser,
    AiPreconditions preconditions,
    SessionReviewBuilder builder,
    SessionReviewJobs jobs,
    AiSettings settings
) : ICommandHandler<StartSessionReviewJobCommand, Result<SessionReviewJobDto>>
{
    public async ValueTask<Result<SessionReviewJobDto>> Handle(
        StartSessionReviewJobCommand command,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(command);
        if (currentUser.UserId is not { } userId)
        {
            return AuthErrors.Unauthenticated;
        }

        if (jobs.FindActive(userId, command.SessionId) is { } running)
        {
            return running;
        }

        if (await preconditions.CheckChatAsync(cancellationToken) is { } unavailable)
        {
            return unavailable;
        }

        var plan = await builder.PrepareAsync(userId, command.SessionId, cancellationToken);
        return plan.IsFailure
            ? plan.Error
            : jobs.Enqueue(
                plan.Value,
                settings.SessionReviewModel ?? settings.ChatModel,
                fastMode: settings.SessionReviewModel is not null
            );
    }
}

/// <summary>Trạng thái một việc soạn bài ôn của người gọi (của người khác hoặc đã hết hạn giữ ⇒ 404).</summary>
public sealed record GetSessionReviewJobQuery(Guid JobId) : IQuery<Result<SessionReviewJobDto>>;

public sealed class GetSessionReviewJobQueryHandler(
    ICurrentUser currentUser,
    SessionReviewJobs jobs
) : IQueryHandler<GetSessionReviewJobQuery, Result<SessionReviewJobDto>>
{
    public ValueTask<Result<SessionReviewJobDto>> Handle(
        GetSessionReviewJobQuery query,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(query);
        if (currentUser.UserId is not { } userId)
        {
            return ValueTask.FromResult<Result<SessionReviewJobDto>>(AuthErrors.Unauthenticated);
        }

        return ValueTask.FromResult<Result<SessionReviewJobDto>>(
            jobs.Find(query.JobId, userId) is { } job ? job : AiErrors.ReviewJobNotFound
        );
    }
}

/// <summary>Việc mới nhất của người gọi cho một buổi (chưa từng tạo hoặc đã hết hạn giữ ⇒ 404).</summary>
public sealed record GetLatestSessionReviewJobQuery(Guid SessionId)
    : IQuery<Result<SessionReviewJobDto>>;

public sealed class GetLatestSessionReviewJobQueryHandler(
    ICurrentUser currentUser,
    SessionReviewJobs jobs
) : IQueryHandler<GetLatestSessionReviewJobQuery, Result<SessionReviewJobDto>>
{
    public ValueTask<Result<SessionReviewJobDto>> Handle(
        GetLatestSessionReviewJobQuery query,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(query);
        if (currentUser.UserId is not { } userId)
        {
            return ValueTask.FromResult<Result<SessionReviewJobDto>>(AuthErrors.Unauthenticated);
        }

        return ValueTask.FromResult<Result<SessionReviewJobDto>>(
            jobs.Latest(userId, query.SessionId) is { } job ? job : AiErrors.ReviewJobNotFound
        );
    }
}

/// <summary>
/// Chạy một việc soạn bài ôn (worker nền gọi trong scope DI riêng): soạn thẻ → quiz, cập nhật bước, xong/lỗi thì tạo thông báo
/// cho học viên (realtime + push). Lỗi bất ngờ cũng đánh dấu việc lỗi trước khi ném lại cho worker ghi log.
/// </summary>
public sealed class SessionReviewJobRunner(
    SessionReviewJobs jobs,
    SessionReviewBuilder builder,
    INotificationService notifications,
    IAppDbContext db
)
{
    public async Task RunAsync(Guid jobId, CancellationToken cancellationToken)
    {
        if (jobs.Begin(jobId) is not { } plan)
        {
            return;
        }

        Result<SessionReviewDto> result;
        try
        {
            result = await builder.GenerateAsync(
                plan,
                step => jobs.Report(jobId, step),
                cancellationToken
            );
        }
        catch (OperationCanceledException)
        {
            jobs.Fail(jobId, AiErrors.Unavailable);
            throw;
        }
        catch (Exception)
        {
            // Chỉ đánh dấu lỗi rồi ném lại: lỗi có thể đến từ SaveChanges của chính DbContext này (còn giữ thực thể hỏng) nên
            // không lưu thông báo ở đây — worker gọi NotifyCrashedAsync trong scope DI mới (Đợt 9, code-review).
            jobs.Fail(jobId, AiErrors.Unavailable);
            throw;
        }

        if (result.IsSuccess)
        {
            jobs.Complete(jobId, result.Value);
            Notify(plan, ok: true, null);
        }
        else
        {
            jobs.Fail(jobId, result.Error);
            Notify(plan, ok: false, result.Error);
        }

        await db.SaveChangesAsync(CancellationToken.None);
    }

    /// <summary>Báo "chưa soạn được" cho việc vừa sập — gọi trên runner của một scope DI mới (DbContext sạch).</summary>
    public async Task NotifyCrashedAsync(Guid jobId)
    {
        if (jobs.PlanOf(jobId) is not { } plan)
        {
            return;
        }

        Notify(plan, ok: false, AiErrors.Unavailable);
        await db.SaveChangesAsync(CancellationToken.None);
    }

    private void Notify(SessionReviewPlan plan, bool ok, Error? error)
    {
        Debug.Assert(ok || error is not null);
        notifications.Notify(
            plan.UserId,
            ok ? NotificationType.SessionReviewReady : NotificationType.SessionReviewFailed,
            new NotificationArgs
            {
                SubjectName = plan.Topic,
                BookingId = plan.BookingId,
                SessionId = plan.SessionId,
                Reason = error?.Description,
            }
        );
    }
}
