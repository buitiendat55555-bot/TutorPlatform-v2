using System.Globalization;
using TutorPlatform.Application.Common.Realtime;
using TutorPlatform.Infrastructure.Persistence;

namespace TutorPlatform.Infrastructure.Realtime;

/// <summary>
/// <see cref="IRealtimePublisher"/> xếp việc gửi vào <see cref="PostCommitActions"/> của <see cref="AppDbContext"/> trong
/// scope — gửi sau commit/lưu thành công, bỏ khi rollback (xem <see cref="PostCommitInterceptor"/>).
/// </summary>
public sealed class RealtimePublisher(AppDbContext dbContext, IRealtimeTransport transport)
    : IRealtimePublisher
{
    public void ToUser(Guid userId, RealtimeEvent realtimeEvent, object payload) =>
        ToUsers([userId], realtimeEvent, payload);

    public void ToUsers(IEnumerable<Guid> userIds, RealtimeEvent realtimeEvent, object payload)
    {
        ArgumentNullException.ThrowIfNull(userIds);
        ArgumentNullException.ThrowIfNull(realtimeEvent);
        ArgumentNullException.ThrowIfNull(payload);

        // Định danh SignalR = chuỗi claim "sub" (Guid dạng "D", như token phát ra).
        var ids = userIds
            .Where(id => id != Guid.Empty)
            .Distinct()
            .Select(id => id.ToString("D", CultureInfo.InvariantCulture))
            .ToArray();
        if (ids.Length == 0)
        {
            return;
        }

        dbContext.PostCommit.Enqueue(ct =>
            transport.SendToUsersAsync(realtimeEvent.Hub, ids, realtimeEvent.Name, payload, ct)
        );
    }

    public void ToGroup(string group, RealtimeEvent realtimeEvent, object payload)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(group);
        ArgumentNullException.ThrowIfNull(realtimeEvent);
        ArgumentNullException.ThrowIfNull(payload);

        dbContext.PostCommit.Enqueue(ct =>
            transport.SendToGroupAsync(realtimeEvent.Hub, group, realtimeEvent.Name, payload, ct)
        );
    }
}
