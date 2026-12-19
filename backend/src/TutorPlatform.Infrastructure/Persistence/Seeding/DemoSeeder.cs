using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using TutorPlatform.Application.Bookings.Common;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Application.Common.Results;
using TutorPlatform.Application.Gamification;
using TutorPlatform.Application.Ledger;
using TutorPlatform.Application.Payouts;
using TutorPlatform.Application.Wallet;
using TutorPlatform.Domain.Bookings;
using TutorPlatform.Domain.Disputes;
using TutorPlatform.Domain.Ledger;
using TutorPlatform.Domain.Payments;
using TutorPlatform.Domain.Reviews;
using TutorPlatform.Domain.Students;
using TutorPlatform.Domain.Tutors;
using TutorPlatform.Domain.Users;
using TutorPlatform.Domain.Withdrawals;
using TutorPlatform.Infrastructure.Identity;

namespace TutorPlatform.Infrastructure.Persistence.Seeding;

/// <summary>
/// Tài khoản demo (chỉ khi <c>Seed:Demo=true</c>): 1 admin, học viên và gia sư mẫu trong <see cref="SeedData"/>, tất
/// cả đã xác nhận email. Idempotent theo email; tài khoản đã có thì chỉ bổ sung hồ sơ còn thiếu, không đổi mật khẩu
/// hay vai trò (email trùng nhưng khác vai trò → bỏ qua, tránh cấp quyền Admin cho tài khoản người khác đã đăng ký).
/// Thiếu mật khẩu → cảnh báo và bỏ qua phần tương ứng. Không bao giờ ghi mật khẩu vào log.
/// </summary>
public sealed partial class DemoSeeder(
    AppDbContext db,
    UserManager<AppUser> userManager,
    IOptions<SeedOptions> options,
    TimeProvider timeProvider,
    IUnitOfWork unitOfWork,
    ILedgerService ledger,
    EscrowLedger escrow,
    WalletSettings walletSettings,
    PayoutSettings payoutSettings,
    BookingSettings bookingSettings,
    IGamificationService gamification,
    IFileStorage fileStorage,
    ILogger<DemoSeeder> logger
)
{
    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        var settings = options.Value;

        await SeedCouponsAsync(cancellationToken);

        if (string.IsNullOrWhiteSpace(settings.AdminPassword))
        {
            LogMissingPassword("Seed:AdminPassword", "admin demo");
        }
        else
        {
            await EnsureUserAsync(
                settings.AdminEmail,
                SeedData.AdminFullName,
                Roles.Admin,
                settings.AdminPassword
            );
        }

        await SeedBlogAsync(settings.AdminEmail, cancellationToken);

        if (string.IsNullOrWhiteSpace(settings.DemoPassword))
        {
            LogMissingPassword("Seed:DemoPassword", "học viên và gia sư demo");
            return;
        }

        var subjects = await db.Subjects.ToDictionaryAsync(
            s => s.Slug,
            s => s.Id,
            cancellationToken
        );
        var grades = await db.GradeLevels.ToDictionaryAsync(
            g => g.Slug,
            g => g.Id,
            cancellationToken
        );

        var students = 0;
        foreach (var seed in SeedData.Students)
        {
            var user = await EnsureUserAsync(
                seed.Email,
                seed.FullName,
                Roles.Student,
                settings.DemoPassword
            );
            if (
                user is not null
                && !await db.StudentProfiles.AnyAsync(p => p.UserId == user.Id, cancellationToken)
            )
            {
                db.StudentProfiles.Add(StudentProfile.Create(user.Id));
                students++;
            }
        }

        var tutors = 0;
        foreach (var seed in SeedData.Tutors)
        {
            var user = await EnsureUserAsync(
                seed.Email,
                seed.FullName,
                Roles.Tutor,
                settings.DemoPassword
            );
            if (
                user is null
                || await db.TutorProfiles.AnyAsync(p => p.UserId == user.Id, cancellationToken)
            )
            {
                continue;
            }

            db.TutorProfiles.Add(CreateTutorProfile(user.Id, seed, subjects, grades));
            tutors++;
        }

        await db.SaveChangesAsync(cancellationToken);
        LogSeeded(students, tutors);
        var avatars = await SeedTutorAvatarsAsync(cancellationToken);
        LogAvatarsSeeded(avatars);

        await SeedBookingDataAsync(cancellationToken);
    }

    /// <summary>
    /// Phần giai đoạn 2 (qua Domain API, thời gian tương đối theo <see cref="TimeProvider"/>):
    /// <list type="number">
    /// <item>Gia sư demo chưa có lịch rảnh/video giới thiệu thì bổ sung (nâng cấp được CSDL seed từ giai đoạn 1).</item>
    /// <item>Lịch đặt mẫu (<see cref="SeedData.Bookings"/>) chỉ tạo khi giữa học viên và gia sư demo chưa có lịch nào.</item>
    /// <item>Tiền (GD3): payment + journal Deposit cho lịch đã trả, giải ngân buổi đã hết cửa sổ khiếu nại
    /// (<see cref="SeedLedgerAsync"/>), một yêu cầu rút tiền chờ duyệt (<see cref="SeedWithdrawalAsync"/>) — sổ cái qua
    /// kiểm tra toàn vẹn sau seed.</item>
    /// <item>Điểm đánh giá của gia sư demo luôn tính lại từ bảng đánh giá (D8) — nhất quán kể cả khi lần chạy trước dừng
    /// giữa chừng.</item>
    /// <item>Realtime (GD4): hội thoại, tin nhắn và thông báo mẫu — xem <c>DemoSeeder.Realtime.cs</c>.</item>
    /// </list>
    /// </summary>
    private async Task SeedBookingDataAsync(CancellationToken cancellationToken)
    {
        var emails = SeedData
            .Tutors.Select(t => t.Email)
            .Concat(SeedData.Students.Select(s => s.Email))
            .ToList();
        var userIds = await db
            .Users.Where(u => u.Email != null && emails.Contains(u.Email))
            .ToDictionaryAsync(u => u.Email!, u => u.Id, cancellationToken);

        var tutorUserIds = SeedData
            .Tutors.Where(t => userIds.ContainsKey(t.Email))
            .Select(t => userIds[t.Email])
            .ToList();
        var tutors = await db
            .TutorProfiles.Include(t => t.Subjects)
            .Include(t => t.Availability)
            .Where(t => tutorUserIds.Contains(t.UserId))
            .ToDictionaryAsync(t => t.UserId, cancellationToken);
        if (tutors.Count == 0)
        {
            return;
        }

        foreach (var seed in SeedData.Tutors)
        {
            if (
                !userIds.TryGetValue(seed.Email, out var userId)
                || !tutors.TryGetValue(userId, out var profile)
            )
            {
                continue;
            }

            if (profile.Availability.Count == 0)
            {
                profile.ReplaceAvailability(seed.Availability.Select(a => (a.Day, a.Start, a.End)));
            }

            if (profile.IntroVideoUrl is null && seed.IntroVideoUrl is not null)
            {
                profile.SetIntroVideo(seed.IntroVideoUrl);
            }
        }

        await db.SaveChangesAsync(cancellationToken);

        var studentUserIds = await db
            .StudentProfiles.Where(p => userIds.Values.Contains(p.UserId))
            .Select(p => p.UserId)
            .ToListAsync(cancellationToken);
        var tutorProfileIds = tutors.Values.Select(t => t.Id).ToList();
        if (studentUserIds.Count > 0)
        {
            await CreateBookingsAsync(userIds, studentUserIds, tutors, cancellationToken);
        }

        await SeedLedgerAsync(studentUserIds, tutorProfileIds, cancellationToken);
        await SeedWithdrawalAsync(userIds, cancellationToken);
        await RecalculateRatingsAsync(tutors.Values, cancellationToken);
        await SeedRealtimeDataAsync(userIds, cancellationToken);
        await SeedAssignmentsAsync(userIds, cancellationToken);
        await SeedGroupClassesAsync(userIds, cancellationToken);
        await SeedGamificationAsync(userIds, cancellationToken);
        await SeedAiAsync(userIds, cancellationToken);
        await SeedLessonDataAsync(userIds, cancellationToken);
    }

    /// <summary>
    /// Tiền của lịch demo (GD3), qua <see cref="ILedgerService"/>/<see cref="EscrowLedger"/> và Domain API như luồng thật,
    /// mỗi lịch một giao dịch. Idempotent theo dữ liệu, không theo cờ:
    /// <list type="number">
    /// <item>Lịch đã trả (<see cref="Booking.PaidAt"/>) mà chưa có journal nạp tiền (Deposit/WalletPayment) nào ⇒ tạo
    /// payment cổng giả lập <c>Succeeded</c> + journal Deposit (GatewayClearing → Escrow học viên) bằng tổng tiền các buổi
    /// đã giữ — cũng sửa được CSDL seed trước Task 7 (đã <c>MarkPaid</c> mà chưa ghi sổ).</item>
    /// <item>Buổi <see cref="PayoutStatus.ReleasePending"/> đã hết cửa sổ khiếu nại ⇒ giải ngân (journal Release: gia sư
    /// nhận phần sau phí, nền tảng nhận phí) — như job giải ngân. Buổi bị khiếu nại thì giữ nguyên.</item>
    /// </list>
    /// </summary>
    private async Task SeedLedgerAsync(
        List<Guid> studentUserIds,
        List<Guid> tutorProfileIds,
        CancellationToken cancellationToken
    )
    {
        var now = timeProvider.GetUtcNow();
        var bookings = await db
            .Bookings.AsNoTracking()
            .Include(b => b.Sessions)
            .Where(b =>
                studentUserIds.Contains(b.StudentId)
                && tutorProfileIds.Contains(b.TutorProfileId)
                && b.PaidAt != null
            )
            .ToListAsync(cancellationToken);
        var fundedBookingIds = await db
            .Journals.Where(j =>
                j.BookingId != null
                && (j.Type == JournalType.Deposit || j.Type == JournalType.WalletPayment)
            )
            .Select(j => j.BookingId!.Value)
            .ToListAsync(cancellationToken);
        var disputedSessionIds = await db
            .SessionDisputes.Where(d => d.Status == DisputeStatus.Open)
            .Select(d => d.SessionId)
            .ToListAsync(cancellationToken);

        // Đợt 12: ghi sổ theo đúng thứ tự thời gian (trả tiền lúc PaidAt, giải ngân lúc ReleaseAfter) rồi ghi ngày đó
        // vào journal — lịch sử ví sắp theo ngày journal, "số dư sau" mới khớp; trước đây mọi dòng mang giờ chạy seed.
        var events = new List<(DateTimeOffset At, Guid BookingId, Guid? SessionId)>();
        foreach (var booking in bookings)
        {
            var held = booking
                .Sessions.Where(s => s.PayoutStatus != PayoutStatus.Unpaid)
                .Sum(s => s.Amount);
            if (!fundedBookingIds.Contains(booking.Id) && held > 0)
            {
                events.Add((booking.PaidAt!.Value, booking.Id, null));
            }

            events.AddRange(
                booking
                    .Sessions.Where(s =>
                        s.PayoutStatus == PayoutStatus.ReleasePending
                        && s.ReleaseAfter <= now
                        && !disputedSessionIds.Contains(s.Id)
                    )
                    .Select(s => (s.ReleaseAfter!.Value, booking.Id, (Guid?)s.Id))
            );
        }

        int deposits = 0,
            releases = 0;
        foreach (
            var (at, bookingId, sessionId) in events
                .OrderBy(e => e.At)
                .ThenBy(e => e.SessionId is not null)
        )
        {
            var result = await unitOfWork.ExecuteInTransactionAsync(
                ct => SeedLedgerEventAsync(bookingId, sessionId, at < now ? at : now, ct),
                cancellationToken
            );
            if (result.IsFailure)
            {
                throw new InvalidOperationException(
                    $"Seed demo: không ghi sổ được lịch {bookingId} ({result.Error!.Code})."
                );
            }

            if (sessionId is null)
            {
                deposits++;
            }
            else
            {
                releases++;
            }
        }

        LogLedgerSeeded(deposits, releases);
    }

    /// <summary>
    /// Một sự kiện sổ cái của lịch mẫu: <paramref name="sessionId"/> null ⇒ nạp tiền (payment cổng giả lập
    /// <c>Succeeded</c> + journal Deposit GatewayClearing → Escrow học viên bằng tổng tiền các buổi đã giữ), có ⇒ giải
    /// ngân buổi đó như job giải ngân. Journal vừa ghi được đặt ngày <paramref name="at"/>.
    /// </summary>
    private async Task<Result> SeedLedgerEventAsync(
        Guid bookingId,
        Guid? sessionId,
        DateTimeOffset at,
        CancellationToken cancellationToken
    )
    {
        var now = timeProvider.GetUtcNow();
        var booking = await db
            .Bookings.Include(b => b.Sessions)
            .SingleAsync(b => b.Id == bookingId, cancellationToken);

        if (sessionId is null)
        {
            var held = booking
                .Sessions.Where(s => s.PayoutStatus != PayoutStatus.Unpaid)
                .Sum(s => s.Amount);
            var paidAt = booking.PaidAt!.Value;
            var payment = Payment.Create(
                booking.Id,
                booking.StudentId,
                PaymentProvider.Simulated,
                held,
                paidAt,
                TimeSpan.FromMinutes(15)
            );
            payment.MarkSucceeded($"DEMO{paidAt:yyyyMMddHHmmss}", "00", paidAt);
            db.Payments.Add(payment);
            var posted = await ledger.PostAsync(
                JournalType.Deposit,
                [
                    new LedgerLine(LedgerAccountKey.GatewayClearing, -held),
                    new LedgerLine(LedgerAccountKey.Escrow(booking.StudentId), held),
                ],
                new JournalReferences(BookingId: booking.Id, PaymentId: payment.Id),
                cancellationToken: cancellationToken
            );
            if (posted.IsFailure)
            {
                return Result.Failure(posted.Error!);
            }

            await BackdateJournalAsync(posted.Value, at, cancellationToken);
            return Result.Success();
        }

        var session = booking.Sessions.Single(s => s.Id == sessionId);
        var postedFrom = now.AddSeconds(-1);
        booking.ReleaseSessionPayout(session.Id, now);
        await db.SaveChangesAsync(cancellationToken);
        var released = await escrow.ReleaseAsync(booking, session, cancellationToken);
        if (released.IsFailure)
        {
            return released;
        }

        // Journal giải ngân vừa ghi: journal cùng lịch đã ghi trước đó đều đã được lùi ngày về trước giờ seed.
        var journalId = await db
            .Journals.Where(j =>
                j.BookingId == booking.Id
                && j.Type == JournalType.Release
                && j.CreatedAt >= postedFrom
            )
            .OrderByDescending(j => j.CreatedAt)
            .Select(j => j.Id)
            .FirstAsync(cancellationToken);
        await BackdateJournalAsync(journalId, at, cancellationToken);
        return Result.Success();
    }

    private Task<int> BackdateJournalAsync(
        Guid journalId,
        DateTimeOffset at,
        CancellationToken cancellationToken
    ) =>
        db
            .Journals.Where(j => j.Id == journalId)
            .ExecuteUpdateAsync(
                s => s.SetProperty(j => j.CreatedAt, at.ToUniversalTime()),
                cancellationToken
            );

    /// <summary>
    /// Yêu cầu rút tiền <c>Requested</c> của gia sư demo (<see cref="SeedData.Withdrawal"/>) như handler tạo yêu cầu rút:
    /// <c>Withdrawal.Create</c> + journal WithdrawalRequest (Available → WithdrawalHold) trong một giao dịch. Chỉ tạo khi
    /// tài khoản chưa từng có yêu cầu rút nào và đủ số dư (đã có tiền giải ngân).
    /// </summary>
    private async Task SeedWithdrawalAsync(
        Dictionary<string, Guid> userIds,
        CancellationToken cancellationToken
    )
    {
        var seed = SeedData.Withdrawal;
        if (
            !userIds.TryGetValue(seed.Email, out var userId)
            || await db.Withdrawals.AnyAsync(w => w.UserId == userId, cancellationToken)
            || await ledger.GetBalanceAsync(LedgerAccountKey.Available(userId), cancellationToken)
                < seed.Amount
        )
        {
            return;
        }

        var result = await unitOfWork.ExecuteInTransactionAsync(
            async ct =>
            {
                var withdrawal = Withdrawal.Create(
                    userId,
                    seed.Amount,
                    seed.BankName,
                    seed.BankAccount,
                    seed.AccountHolder,
                    walletSettings.MinWithdrawal,
                    timeProvider.GetUtcNow()
                );
                db.Withdrawals.Add(withdrawal);
                var posted = await ledger.PostAsync(
                    JournalType.WithdrawalRequest,
                    [
                        new LedgerLine(LedgerAccountKey.Available(userId), -withdrawal.Amount),
                        new LedgerLine(LedgerAccountKey.WithdrawalHold(userId), withdrawal.Amount),
                    ],
                    new JournalReferences(WithdrawalId: withdrawal.Id),
                    cancellationToken: ct
                );
                return posted.IsSuccess ? Result.Success() : Result.Failure(posted.Error!);
            },
            cancellationToken
        );
        if (result.IsFailure)
        {
            throw new InvalidOperationException(
                $"Seed demo: không tạo được yêu cầu rút tiền mẫu ({result.Error!.Code})."
            );
        }

        LogWithdrawalSeeded(seed.Email);
    }

    private async Task CreateBookingsAsync(
        Dictionary<string, Guid> userIds,
        List<Guid> studentUserIds,
        Dictionary<Guid, TutorProfile> tutors,
        CancellationToken cancellationToken
    )
    {
        var timeZone = TimeZoneInfo.FindSystemTimeZoneById(BookingPolicy.TimeZoneId);
        var now = timeProvider.GetUtcNow();
        var today = TimeZoneInfo.ConvertTime(now, timeZone).Date;
        var subjects = await db.Subjects.ToDictionaryAsync(
            s => s.Slug,
            s => s.Id,
            cancellationToken
        );
        var grades = await db.GradeLevels.ToDictionaryAsync(
            g => g.Slug,
            g => g.Id,
            cancellationToken
        );

        var created = 0;
        // Lịch đã diễn ra: ngày đặt thật (trước buổi đầu). AuditableEntityInterceptor ghi CreatedAt = giờ seed khi
        // thêm, nên cập nhật lại sau khi lưu (Đợt 12: chi tiết lịch từng hiện "Đặt lúc" sau ngày học).
        var pastBookedAt = new List<(Booking Booking, DateTimeOffset BookedAt)>();
        var pastReviewedAt = new List<(Review Review, DateTimeOffset ReviewedAt)>();
        // Đợt 17: buổi 1-1 "sắp diễn ra" bắt đầu ĐÚNG sau Seed:SoonStartInMinutes phút (như lớp nhóm). Domain chỉ cho đặt
        // ở mốc 30 phút (quy tắc đặt lịch của người dùng thật) nên seed tạo ở mốc rồi dời giờ buổi sau khi lưu.
        var soonExact = new List<(Booking Booking, DateTimeOffset StartsAt)>();
        var reviews = 0;
        foreach (var seed in SeedData.Bookings)
        {
            if (
                !userIds.TryGetValue(seed.StudentEmail, out var studentId)
                || !studentUserIds.Contains(studentId)
                || !userIds.TryGetValue(seed.TutorEmail, out var tutorUserId)
                || !tutors.TryGetValue(tutorUserId, out var tutor)
                || tutor.Status != TutorStatus.Approved
            )
            {
                continue;
            }

            // Idempotent theo (học viên, gia sư, môn, cấp, hình thức): mỗi bộ này trong SeedData chỉ có một lịch mẫu.
            var subjectId = subjects[seed.Teaching.SubjectSlug];
            var gradeId = grades[seed.Teaching.GradeLevelSlug];
            if (
                await db.Bookings.AnyAsync(
                    b =>
                        b.StudentId == studentId
                        && b.TutorProfileId == tutor.Id
                        && b.SubjectId == subjectId
                        && b.GradeLevelId == gradeId
                        && b.Mode == seed.Mode,
                    cancellationToken
                )
            )
            {
                continue;
            }

            DateTimeOffset firstStart;
            if (seed.StartInMinutes is { } seedSoon)
            {
                var exactStart = SoonExactStart(now, options.Value.SoonStartInMinutes);
                var slot = SoonBookingStart(
                    now,
                    options.Value.SoonStartInMinutes ?? seedSoon,
                    exactStart,
                    seed.DurationMinutes,
                    timeZone,
                    (from, to) => tutor.IsAvailable(from, to, timeZone)
                );
                if (slot is not { } soonStart)
                {
                    var local = TimeZoneInfo.ConvertTime(
                        exactStart ?? now.AddMinutes(options.Value.SoonStartInMinutes ?? seedSoon),
                        timeZone
                    );
                    LogSoonBookingSkipped(
                        seed.TutorEmail,
                        local.ToString("HH:mm", System.Globalization.CultureInfo.InvariantCulture)
                    );
                    continue;
                }

                firstStart = soonStart;
            }
            else
            {
                firstStart = FirstSlotStart(
                    tutor,
                    today.AddDays(seed.StartDayOffset),
                    seed.DurationMinutes,
                    timeZone
                );
            }

            // Lịch trong quá khứ: "đặt" 3 ngày trước buổi đầu để qua được quy tắc đặt trước (D3).
            var bookedAt =
                seed.StartInMinutes is not null ? firstStart.AddHours(-3)
                : firstStart < now ? firstStart.AddDays(-3)
                : now;
            var booking = Booking.Create(
                studentId,
                tutor,
                subjectId,
                gradeId,
                seed.Mode,
                firstStart,
                seed.DurationMinutes,
                seed.Weeks,
                bookedAt,
                timeZone
            );

            // Từ GD3 lịch phải trả trước khi gia sư xác nhận (P1): mọi lịch mẫu coi như đã trả lúc đặt. Payment và
            // journal Deposit tương ứng do SeedLedgerAsync ghi (cùng mọi CSDL seed trước Task 7).
            booking.MarkPaid(bookedAt, payoutSettings.PlatformFeePercent);
            if (seed.Outcome != DemoBookingOutcome.Pending)
            {
                booking.Confirm(bookedAt);
            }

            if (seed.Outcome == DemoBookingOutcome.Completed)
            {
                foreach (var session in booking.Sessions.ToList())
                {
                    booking.CompleteSession(session.Id, session.EndsAt.AddMinutes(30));
                }
            }

            db.Bookings.Add(booking);
            created++;
            if (
                seed.StartInMinutes is not null
                && SoonExactStart(now, options.Value.SoonStartInMinutes) is { } exactSoon
            )
            {
                soonExact.Add((booking, exactSoon));
            }
            if (firstStart < now)
            {
                pastBookedAt.Add((booking, bookedAt));
            }

            if (seed.Outcome == DemoBookingOutcome.Disputed)
            {
                // Hoàn thành "vừa xong" để còn trong cửa sổ khiếu nại 24 giờ (P10).
                var session = booking.Sessions.Single();
                booking.CompleteSession(session.Id, now);
                db.SessionDisputes.Add(
                    SessionDispute.Open(booking, session.Id, studentId, seed.Comment, now)
                );
                continue;
            }

            if (seed.Outcome == DemoBookingOutcome.Completed && seed.Rating is { } rating)
            {
                var review = Review.Create(booking, studentId, rating, seed.Comment);
                db.Reviews.Add(review);
                // Đánh giá viết một giờ sau buổi cuối (interceptor cũng ghi đè CreatedAt thành giờ seed).
                pastReviewedAt.Add((review, booking.Sessions.Max(s => s.EndsAt).AddHours(1)));
                reviews++;
            }
        }

        await db.SaveChangesAsync(cancellationToken);
        foreach (var (past, bookedAt) in pastBookedAt)
        {
            await db
                .Bookings.Where(b => b.Id == past.Id)
                .ExecuteUpdateAsync(
                    s => s.SetProperty(b => b.CreatedAt, bookedAt),
                    cancellationToken
                );
            // Booking có khoá đồng thời: nạp lại để các bước seed sau không lưu bằng phiên bản cũ.
            await db.Entry(past).ReloadAsync(cancellationToken);
        }

        foreach (var (review, reviewedAt) in pastReviewedAt)
        {
            await db
                .Reviews.Where(r => r.Id == review.Id)
                .ExecuteUpdateAsync(
                    s => s.SetProperty(r => r.CreatedAt, reviewedAt),
                    cancellationToken
                );
            await db.Entry(review).ReloadAsync(cancellationToken);
        }

        foreach (var (soonBooking, startsAt) in soonExact)
        {
            var session = soonBooking.Sessions.Single();
            var duration = session.EndsAt - session.StartsAt;
            await db
                .BookingSessions.Where(x => x.Id == session.Id)
                .ExecuteUpdateAsync(
                    s =>
                        s.SetProperty(x => x.StartsAt, startsAt)
                            .SetProperty(x => x.EndsAt, startsAt + duration),
                    cancellationToken
                );
            await db.Entry(session).ReloadAsync(cancellationToken);
        }

        LogBookingsSeeded(created, reviews);
    }

    /// <summary>
    /// Mốc 30 phút để tạo lịch 1-1 "sắp diễn ra" qua domain (quy tắc đặt lịch chỉ nhận mốc 30 phút), hoặc <c>null</c>
    /// khi không xếp được. Không có giờ chính xác: mốc làm tròn lên của <c>now + soonMinutes</c>, phải nằm trong lịch
    /// rảnh. Có giờ chính xác (<c>Seed:SoonStartInMinutes</c>): thử mốc ngay sau rồi mốc ngay trước giờ đó (buổi sau
    /// khi lưu được dời sang giờ chính xác, lệch dưới 30 phút); hai mốc đó đều không hợp lệ thì lùi dần từng mốc 30 phút
    /// (tối đa một ngày) tới mốc đầu tiên còn rảnh — buổi vẫn được dời sang giờ chính xác sau khi lưu.
    /// Đợt 18: trước đây chỉ thử mốc làm tròn lên và đòi giờ chính xác cũng nằm trong lịch rảnh, nên
    /// <c>--reset</c> sau khoảng 22:00 (giáo viên rảnh tới 23:30) mất buổi 1-1 — kịch bản demo buổi tối hỏng ở bước
    /// "Vào lớp". Đợt 19: buổi ở giờ chính xác được phép vắt qua nửa đêm (kéo sang ngày hôm sau) — chỉ seed demo dời
    /// giờ sau khi lưu, quy tắc đặt lịch của người dùng thật không đổi — nên <c>--reset</c> giờ nào cũng có buổi 1-1.
    /// </summary>
    public static DateTimeOffset? SoonBookingStart(
        DateTimeOffset now,
        int soonMinutes,
        DateTimeOffset? exactStart,
        int durationMinutes,
        TimeZoneInfo timeZone,
        Func<DateTimeOffset, DateTimeOffset, bool> isAvailable
    )
    {
        ArgumentNullException.ThrowIfNull(timeZone);
        ArgumentNullException.ThrowIfNull(isAvailable);
        var step = TimeSpan.FromMinutes(30).Ticks;
        var duration = TimeSpan.FromMinutes(durationMinutes);
        var target = exactStart ?? now.AddMinutes(soonMinutes);
        var ceiling = new DateTimeOffset((target.UtcTicks + step - 1) / step * step, TimeSpan.Zero);
        if (exactStart is not { } exact)
        {
            return isAvailable(ceiling, ceiling + duration) ? ceiling : null;
        }

        var floor = new DateTimeOffset(exact.UtcTicks / step * step, TimeSpan.Zero);
        if (isAvailable(ceiling, ceiling + duration))
        {
            return ceiling;
        }

        // Lùi từ mốc ngay trước giờ chính xác, tối đa 48 mốc (một ngày): lịch rảnh hằng tuần nào có chỗ cũng gặp.
        for (var i = 0; i < 48; i++)
        {
            var candidate = floor.AddMinutes(-30 * i);
            if (isAvailable(candidate, candidate + duration))
            {
                return candidate;
            }
        }

        return null;
    }

    /// <summary>
    /// Giờ bắt đầu chính xác của buổi 1-1 "sắp diễn ra" khi có <c>Seed:SoonStartInMinutes</c> (làm tròn lên phút, như
    /// lớp nhóm); không có thì <c>null</c> (giữ mốc 30 phút).
    /// </summary>
    public static DateTimeOffset? SoonExactStart(DateTimeOffset now, int? overrideMinutes) =>
        overrideMinutes is { } minutes ? DemoGroupClassStart(now, minutes) : null;

    /// <summary>Điểm trung bình + số đánh giá tính lại bằng aggregate trên bảng đánh giá (như handler đánh giá — D8).</summary>
    private async Task RecalculateRatingsAsync(
        IEnumerable<TutorProfile> tutors,
        CancellationToken cancellationToken
    )
    {
        var list = tutors.ToList();
        var ids = list.Select(t => t.Id).ToList();
        var stats = await db
            .Reviews.Where(r => ids.Contains(r.TutorProfileId))
            .GroupBy(r => r.TutorProfileId)
            .Select(g => new
            {
                TutorProfileId = g.Key,
                Count = g.Count(),
                Average = g.Average(r => (decimal)r.Rating),
            })
            .ToDictionaryAsync(s => s.TutorProfileId, cancellationToken);

        foreach (var tutor in list)
        {
            var stat = stats.GetValueOrDefault(tutor.Id);
            tutor.ApplyRating(stat?.Average ?? 0m, stat?.Count ?? 0);
        }

        await db.SaveChangesAsync(cancellationToken);
    }

    /// <summary>Đầu khung rảnh sớm nhất của ngày <paramref name="localDate"/> (giờ địa phương) đủ dài cho buổi học.</summary>
    private static DateTimeOffset FirstSlotStart(
        TutorProfile tutor,
        DateTime localDate,
        int durationMinutes,
        TimeZoneInfo timeZone
    )
    {
        var slot =
            tutor
                .Availability.Where(a =>
                    a.DayOfWeek == localDate.DayOfWeek
                    && (a.EndTime - a.StartTime) >= TimeSpan.FromMinutes(durationMinutes)
                )
                .OrderBy(a => a.StartTime)
                .FirstOrDefault()
            ?? throw new InvalidOperationException(
                $"Gia sư demo không có khung rảnh {durationMinutes} phút vào {localDate.DayOfWeek}."
            );
        var local = localDate.Add(slot.StartTime.ToTimeSpan());
        return new DateTimeOffset(local, timeZone.GetUtcOffset(local)).ToUniversalTime();
    }

    private static TutorProfile CreateTutorProfile(
        Guid userId,
        DemoTutorSeed seed,
        Dictionary<string, Guid> subjects,
        Dictionary<string, Guid> grades
    )
    {
        var profile = TutorProfile.Create(
            userId,
            seed.HourlyRate,
            seed.TeachingMode,
            seed.Bio,
            seed.YearsOfExperience,
            seed.Area
        );

        foreach (var teaching in seed.Teaches)
        {
            if (
                !subjects.TryGetValue(teaching.SubjectSlug, out var subjectId)
                || !grades.TryGetValue(teaching.GradeLevelSlug, out var gradeId)
            )
            {
                throw new InvalidOperationException(
                    $"Thiếu môn \"{teaching.SubjectSlug}\" hoặc cấp học \"{teaching.GradeLevelSlug}\" cho dữ liệu "
                        + "demo. Bật Seed:ReferenceData để seed danh mục trước."
                );
            }

            profile.AddSubject(subjectId, gradeId);
        }

        if (seed.Approved)
        {
            profile.Approve();
        }

        return profile;
    }

    /// <summary>Tài khoản theo email (tạo mới nếu chưa có); <c>null</c> nếu email đã thuộc tài khoản khác vai trò.</summary>
    private async Task<AppUser?> EnsureUserAsync(
        string email,
        string fullName,
        string role,
        string password
    )
    {
        var existing = await userManager.FindByEmailAsync(email);
        if (existing is not null)
        {
            if (await userManager.IsInRoleAsync(existing, role))
            {
                return existing;
            }

            LogRoleMismatch(email, role);
            return null;
        }

        var user = new AppUser
        {
            UserName = email,
            Email = email,
            FullName = fullName,
            EmailConfirmed = true,
        };

        // Chỉ ghi mã lỗi Identity (vd. PasswordTooShort), không ghi mật khẩu.
        EnsureSucceeded(await userManager.CreateAsync(user, password), email);
        EnsureSucceeded(await userManager.AddToRoleAsync(user, role), email);
        LogUserCreated(email, role);
        return user;
    }

    private static void EnsureSucceeded(IdentityResult result, string email)
    {
        if (!result.Succeeded)
        {
            throw new InvalidOperationException(
                $"Không tạo được tài khoản seed {email}: "
                    + string.Join("; ", result.Errors.Select(e => e.Code))
                    + ". Kiểm tra mật khẩu seed có đạt chính sách (>= 8 ký tự, có chữ và số)."
            );
        }
    }

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "Seed demo: chưa đặt {Setting} nên bỏ qua {Part}. Đặt bằng dotnet user-secrets (không có mật khẩu mặc định)."
    )]
    private partial void LogMissingPassword(string setting, string part);

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "Seed demo: email {Email} đã thuộc tài khoản không có vai trò {Role} nên bỏ qua, không đổi vai trò."
    )]
    private partial void LogRoleMismatch(string email, string role);

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "Seed demo: tạo tài khoản {Email} ({Role})."
    )]
    private partial void LogUserCreated(string email, string role);

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "Seed demo: thêm {Students} hồ sơ học viên, {Tutors} hồ sơ gia sư."
    )]
    private partial void LogSeeded(int students, int tutors);

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "Seed demo: thêm {Bookings} lịch đặt mẫu, {Reviews} đánh giá."
    )]
    private partial void LogBookingsSeeded(int bookings, int reviews);

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "Seed demo: ghi sổ {Deposits} khoản thanh toán lịch mẫu, giải ngân {Releases} buổi."
    )]
    private partial void LogLedgerSeeded(int deposits, int releases);

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "Seed demo: tạo yêu cầu rút tiền chờ duyệt cho {Email}."
    )]
    private partial void LogWithdrawalSeeded(string email);

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "Seed demo: bỏ qua lịch \"sắp diễn ra\" của {Email} vì giờ {LocalTime} nằm ngoài lịch rảnh; chạy lại seed vào giờ khác."
    )]
    private partial void LogSoonBookingSkipped(string email, string localTime);
}
