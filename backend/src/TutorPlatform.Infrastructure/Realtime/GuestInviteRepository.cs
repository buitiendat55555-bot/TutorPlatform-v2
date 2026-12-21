using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using TutorPlatform.Application.Classroom;
using TutorPlatform.Domain.Classroom;
using TutorPlatform.Infrastructure.Persistence;

namespace TutorPlatform.Infrastructure.Realtime;

/// <summary>Cài <see cref="IGuestInviteRepository"/> trên bảng <c>guest_invites</c> (Đợt 17).</summary>
internal sealed class GuestInviteRepository(AppDbContext db) : IGuestInviteRepository
{
    public async Task SaveAsync(
        GuestInviteSnapshot invite,
        DateTimeOffset now,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(invite);
        await RevokeTrackedAsync(invite.SessionId, now, cancellationToken);
        // Mã trùng với lời mời cũ đã hết hạn (chưa thu hồi) của buổi khác ⇒ thu hồi bản cũ để giữ chỉ mục duy nhất.
        var stale = await db
            .GuestInvites.Where(i => i.Code == invite.Code && i.RevokedAt == null)
            .ToListAsync(cancellationToken);
        stale.ForEach(i => i.Revoke(now));
        db.GuestInvites.Add(
            new GuestInvite(
                invite.SessionId,
                invite.Code,
                invite.Title,
                invite.SubjectName,
                invite.TutorName,
                invite.ExpiresAt,
                invite.MaxGuests,
                now
            )
        );
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task RevokeAsync(
        Guid sessionId,
        DateTimeOffset now,
        CancellationToken cancellationToken
    )
    {
        await RevokeTrackedAsync(sessionId, now, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task AddGuestAsync(
        Guid sessionId,
        GuestSnapshot guest,
        DateTimeOffset now,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(guest);
        var invite = await db
            .GuestInvites.Where(i =>
                i.SessionId == sessionId && i.RevokedAt == null && i.ExpiresAt > now
            )
            .OrderByDescending(i => i.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);
        if (invite is null)
        {
            return;
        }

        db.GuestInviteGuests.Add(invite.AddGuest(guest.GuestId, guest.Name, guest.TokenHash, now));
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<GuestInviteSnapshot>> LoadActiveAsync(
        DateTimeOffset now,
        CancellationToken cancellationToken
    )
    {
        var invites = await db
            .GuestInvites.AsNoTracking()
            .Include(i => i.Guests)
            .Where(i => i.RevokedAt == null && i.ExpiresAt > now)
            .OrderBy(i => i.CreatedAt)
            .ToListAsync(cancellationToken);
        return
        [
            .. invites.Select(i => new GuestInviteSnapshot(
                i.SessionId,
                i.Code,
                i.Title,
                i.SubjectName,
                i.TutorName,
                i.ExpiresAt,
                i.MaxGuests,
                [
                    .. i
                        .Guests.OrderBy(g => g.JoinedAt)
                        .Select(g => new GuestSnapshot(g.Id, g.Name, g.TokenHash)),
                ]
            )),
        ];
    }

    private async Task RevokeTrackedAsync(
        Guid sessionId,
        DateTimeOffset now,
        CancellationToken cancellationToken
    )
    {
        var active = await db
            .GuestInvites.Where(i => i.SessionId == sessionId && i.RevokedAt == null)
            .ToListAsync(cancellationToken);
        active.ForEach(i => i.Revoke(now));
    }
}

/// <summary>
/// Lúc API khởi động: nạp lời mời khách còn hạn từ DB vào kho trong bộ nhớ (Đợt 17).
/// Kho (<see cref="IGuestInviteStore"/>) thuộc tầng Application nên lấy lúc chạy, không qua constructor:
/// dựng riêng <c>AddInfrastructure</c> (test DI) vẫn tạo được mọi hosted service.
/// </summary>
internal sealed partial class GuestInviteRestorer(
    IServiceScopeFactory scopes,
    TimeProvider time,
    ILogger<GuestInviteRestorer> logger
) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            var repository = scope.ServiceProvider.GetRequiredService<IGuestInviteRepository>();
            var store = scope.ServiceProvider.GetRequiredService<IGuestInviteStore>();
            var now = time.GetUtcNow();
            var invites = await repository.LoadActiveAsync(now, cancellationToken);
            foreach (var invite in invites)
            {
                store.Restore(invite, now);
            }

            LogRestored(invites.Count);
        }
#pragma warning disable CA1031 // CSDL chưa migrate/chưa sẵn sàng: API vẫn chạy, chỉ mất lời mời cũ.
        catch (Exception ex)
#pragma warning restore CA1031
        {
            LogRestoreFailed(ex);
        }
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "Nạp lại {Count} lời mời khách còn hạn."
    )]
    private partial void LogRestored(int count);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Không nạp được lời mời khách đã lưu.")]
    private partial void LogRestoreFailed(Exception ex);
}
