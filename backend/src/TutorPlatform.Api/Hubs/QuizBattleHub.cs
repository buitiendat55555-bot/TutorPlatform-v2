using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using TutorPlatform.Application.Common.Realtime;
using TutorPlatform.Application.Common.Results;
using TutorPlatform.Application.QuizBattle;

namespace TutorPlatform.Api.Hubs;

/// <summary>
/// Quiz Battle (<c>/hubs/quiz-battle</c>): đấu trắc nghiệm 1-1 realtime, chỉ học viên. Hub chỉ là cổng vào: trận do
/// <see cref="QuizBattleEngine"/> điều khiển theo đồng hồ server; kiểm quyền (phải là người chơi của trận), hạn trả lời,
/// nộp trùng, giới hạn tần suất nằm ở engine. Phòng của kết nối do server ghi nhớ theo <c>ConnectionId</c> — client không
/// gửi <c>matchId</c> cho <c>Ready</c>/<c>SubmitAnswer</c>. Lỗi ⇒ <see cref="HubException"/> chỉ mang mã
/// (<c>quiz_battle.*</c>, <c>validation_failed</c>). Hợp đồng: <c>docs/realtime-contract.md</c> mục 4.
/// </summary>
[Authorize]
public sealed class QuizBattleHub(IPresenceTracker presence, QuizBattleEngine engine)
    : PresenceHub<IQuizBattleHubClient>(presence, RealtimeHub.QuizBattle)
{
    public const string Path = RealtimeHubPaths.QuizBattle;

    /// <summary>Vào phòng của trận (phải là người chơi của trận); trả ảnh chụp trạng thái, vào lại giữa trận vẫn chơi tiếp được.</summary>
    public async Task<MatchStateDto> JoinMatch(Guid matchId) =>
        Unwrap(
            await engine.JoinAsync(
                CurrentUserId,
                Context.ConnectionId,
                matchId,
                Context.ConnectionAborted
            )
        );

    /// <summary>Sẵn sàng; khi đủ hai người và cả hai sẵn sàng, trận bắt đầu (<c>MatchStarted</c>).</summary>
    public async Task Ready() =>
        Unwrap(
            await engine.ReadyAsync(CurrentUserId, Context.ConnectionId, Context.ConnectionAborted)
        );

    /// <summary>Nộp đáp án (chỉ lần đầu cho mỗi câu, trước hạn của server). Không trả đúng/sai — xem <c>QuestionResult</c>.</summary>
    public async Task<AnswerAckDto> SubmitAnswer(int questionIndex, int choice) =>
        Unwrap(
            await engine.SubmitAnswerAsync(
                CurrentUserId,
                Context.ConnectionId,
                questionIndex,
                choice
            )
        );

    /// <summary>Rời phòng (giữa trận tính như mất kết nối: quá hạn chờ nối lại thì xử thua).</summary>
    public async Task LeaveMatch()
    {
        if (await engine.DisconnectAsync(Context.ConnectionId) is { } matchId)
        {
            await Groups.RemoveFromGroupAsync(
                Context.ConnectionId,
                RealtimeGroups.QuizBattleMatch(matchId)
            );
        }
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        try
        {
            await engine.DisconnectAsync(Context.ConnectionId);
        }
        finally
        {
            // Lỗi khi rời phòng không được làm presence giữ kết nối "ma".
            await base.OnDisconnectedAsync(exception);
        }
    }

    private static T Unwrap<T>(Result<T> result) =>
        result.IsSuccess ? result.Value : throw new HubException(result.Error.Code);

    private static void Unwrap(Result result)
    {
        if (result.IsFailure)
        {
            throw new HubException(result.Error.Code);
        }
    }
}

/// <summary>Đẩy sự kiện phòng Quiz Battle bằng <see cref="IHubContext{THub}"/>; group = <see cref="RealtimeGroups.QuizBattleMatch"/>.</summary>
public sealed class SignalRQuizBattleBroadcaster(IHubContext<QuizBattleHub> hub)
    : IQuizBattleBroadcaster
{
    public Task AddToMatchAsync(
        string connectionId,
        Guid matchId,
        CancellationToken cancellationToken
    ) =>
        hub.Groups.AddToGroupAsync(
            connectionId,
            RealtimeGroups.QuizBattleMatch(matchId),
            cancellationToken
        );

    public Task SendAsync(
        Guid matchId,
        string eventName,
        object payload,
        CancellationToken cancellationToken
    ) =>
        hub
            .Clients.Group(RealtimeGroups.QuizBattleMatch(matchId))
            .SendAsync(eventName, payload, cancellationToken);
}
