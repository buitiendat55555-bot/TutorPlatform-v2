using TutorPlatform.Application.Common.Realtime;

namespace TutorPlatform.Infrastructure.Realtime;

/// <summary>
/// Gửi thật tới client (lớp Api cài bằng <c>IHubContext</c> của từng hub — Infrastructure không biết lớp hub).
/// Chỉ <see cref="PostCommitActions"/> gọi, sau khi dữ liệu đã commit.
/// </summary>
public interface IRealtimeTransport
{
    Task SendToUsersAsync(
        RealtimeHub hub,
        IReadOnlyList<string> userIds,
        string method,
        object payload,
        CancellationToken cancellationToken
    );

    Task SendToGroupAsync(
        RealtimeHub hub,
        string group,
        string method,
        object payload,
        CancellationToken cancellationToken
    );
}
