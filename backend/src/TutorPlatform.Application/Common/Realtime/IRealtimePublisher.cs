namespace TutorPlatform.Application.Common.Realtime;

/// <summary>
/// Phát sự kiện realtime từ use case (R2 "lưu trước, phát sau"). Lời gọi chỉ <b>xếp hàng</b> sự kiện; hạ tầng gửi qua
/// SignalR sau khi dữ liệu đã bền vững:
/// <list type="bullet">
/// <item>trong <c>IUnitOfWork.ExecuteInTransactionAsync</c>: sau khi giao dịch ngoài cùng commit; kết quả lỗi, rollback
/// hoặc exception ⇒ bỏ cả hàng đợi;</item>
/// <item>ngoài giao dịch: sau <c>IAppDbContext.SaveChangesAsync</c> thành công; lưu lỗi ⇒ bỏ hàng đợi.</item>
/// </list>
/// Sự kiện xếp hàng mà scope kết thúc trước khi lưu thì mất (không gửi). Payload là DTO tuần tự hoá JSON khi gửi; client
/// nhận kèm <c>id</c> để chống trùng. Lỗi gửi chỉ được ghi log (dữ liệu đã commit).
/// </summary>
public interface IRealtimePublisher
{
    /// <summary>Gửi tới mọi kết nối của <paramref name="userId"/> trên hub của <paramref name="realtimeEvent"/>.</summary>
    void ToUser(Guid userId, RealtimeEvent realtimeEvent, object payload);

    /// <summary>Gửi tới mọi kết nối của các người dùng (bỏ trùng).</summary>
    void ToUsers(IEnumerable<Guid> userIds, RealtimeEvent realtimeEvent, object payload);

    /// <summary>Gửi tới group (vd. <see cref="RealtimeGroups.Conversation"/>) trên hub của sự kiện.</summary>
    void ToGroup(string group, RealtimeEvent realtimeEvent, object payload);
}
