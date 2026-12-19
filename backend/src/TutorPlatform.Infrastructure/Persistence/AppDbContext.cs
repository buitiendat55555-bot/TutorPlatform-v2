using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Domain.Ai;
using TutorPlatform.Domain.Assignments;
using TutorPlatform.Domain.Blog;
using TutorPlatform.Domain.Bookings;
using TutorPlatform.Domain.Catalog;
using TutorPlatform.Domain.Chat;
using TutorPlatform.Domain.Classroom;
using TutorPlatform.Domain.Common;
using TutorPlatform.Domain.Coupons;
using TutorPlatform.Domain.Disputes;
using TutorPlatform.Domain.Focus;
using TutorPlatform.Domain.Gamification;
using TutorPlatform.Domain.GroupClasses;
using TutorPlatform.Domain.Ledger;
using TutorPlatform.Domain.Notifications;
using TutorPlatform.Domain.Payments;
using TutorPlatform.Domain.QuizBattle;
using TutorPlatform.Domain.Reviews;
using TutorPlatform.Domain.Students;
using TutorPlatform.Domain.Tutors;
using TutorPlatform.Domain.Withdrawals;
using TutorPlatform.Infrastructure.Identity;

namespace TutorPlatform.Infrastructure.Persistence;

/// <summary>
/// DbContext duy nhất của ứng dụng (Identity + miền). Tên bảng/cột snake_case; cấu hình chi tiết ở
/// <c>Persistence/Configurations</c>. Tuỳ chọn provider ở <see cref="AppDbContextOptions"/>.
/// </summary>
public class AppDbContext(DbContextOptions<AppDbContext> options)
    : IdentityDbContext<AppUser, AppRole, Guid>(options),
        IAppDbContext
{
    public DbSet<Subject> Subjects => Set<Subject>();

    public DbSet<GradeLevel> GradeLevels => Set<GradeLevel>();

    public DbSet<StudentProfile> StudentProfiles => Set<StudentProfile>();

    public DbSet<TutorProfile> TutorProfiles => Set<TutorProfile>();

    public DbSet<TutorSubject> TutorSubjects => Set<TutorSubject>();

    public DbSet<TutorCertificate> TutorCertificates => Set<TutorCertificate>();

    public DbSet<TutorAvailability> TutorAvailabilities => Set<TutorAvailability>();

    public DbSet<Booking> Bookings => Set<Booking>();

    public DbSet<BookingSession> BookingSessions => Set<BookingSession>();

    public DbSet<Review> Reviews => Set<Review>();

    public DbSet<Assignment> Assignments => Set<Assignment>();

    public DbSet<LedgerAccount> LedgerAccounts => Set<LedgerAccount>();

    public DbSet<Journal> Journals => Set<Journal>();

    public DbSet<LedgerEntry> LedgerEntries => Set<LedgerEntry>();

    public DbSet<Payment> Payments => Set<Payment>();

    public DbSet<Coupon> Coupons => Set<Coupon>();

    public DbSet<CouponRedemption> CouponRedemptions => Set<CouponRedemption>();

    public DbSet<BlogPost> BlogPosts => Set<BlogPost>();

    public DbSet<Withdrawal> Withdrawals => Set<Withdrawal>();

    public DbSet<SessionDispute> SessionDisputes => Set<SessionDispute>();

    public DbSet<Conversation> Conversations => Set<Conversation>();

    public DbSet<ConversationParticipant> ConversationParticipants =>
        Set<ConversationParticipant>();

    public DbSet<Message> Messages => Set<Message>();

    public DbSet<ChatAttachment> ChatAttachments => Set<ChatAttachment>();

    public DbSet<Notification> Notifications => Set<Notification>();

    public DbSet<DeviceToken> DeviceTokens => Set<DeviceToken>();

    public DbSet<WhiteboardSnapshot> WhiteboardSnapshots => Set<WhiteboardSnapshot>();
    public DbSet<GuestInvite> GuestInvites => Set<GuestInvite>();
    public DbSet<GuestInviteGuest> GuestInviteGuests => Set<GuestInviteGuest>();

    public DbSet<LectureSegment> LectureSegments => Set<LectureSegment>();

    public DbSet<GroupClass> GroupClasses => Set<GroupClass>();

    public DbSet<AiConversation> AiConversations => Set<AiConversation>();

    public DbSet<AiMessage> AiMessages => Set<AiMessage>();

    public DbSet<AiUsageDaily> AiUsageDaily => Set<AiUsageDaily>();

    public DbSet<LearningDocument> LearningDocuments => Set<LearningDocument>();

    public DbSet<DocumentChunk> DocumentChunks => Set<DocumentChunk>();

    public DbSet<StudyItem> StudyItems => Set<StudyItem>();

    public DbSet<QuizAttempt> QuizAttempts => Set<QuizAttempt>();

    public DbSet<XpEvent> XpEvents => Set<XpEvent>();

    public DbSet<UserBadge> UserBadges => Set<UserBadge>();

    public DbSet<FocusSession> FocusSessions => Set<FocusSession>();

    public DbSet<QuizBattleQuestion> QuizBattleQuestions => Set<QuizBattleQuestion>();

    public DbSet<QuizBattleMatch> QuizBattleMatches => Set<QuizBattleMatch>();

    public DbSet<QuizBattleParticipant> QuizBattleParticipants => Set<QuizBattleParticipant>();

    public DbSet<QuizBattleAnswer> QuizBattleAnswers => Set<QuizBattleAnswer>();

    public DbSet<TutorProfileEmbedding> TutorProfileEmbeddings => Set<TutorProfileEmbedding>();

    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    /// <summary>
    /// Việc chờ chạy sau khi dữ liệu của context này đã commit (vd. gửi SignalR) — <see cref="Realtime.PostCommitInterceptor"/>
    /// chạy/bỏ theo kết quả giao dịch.
    /// </summary>
    internal Realtime.PostCommitActions PostCommit { get; } = new();

    IQueryable<Subject> IAppDbContext.Subjects => Subjects;

    IQueryable<GradeLevel> IAppDbContext.GradeLevels => GradeLevels;

    IQueryable<StudentProfile> IAppDbContext.StudentProfiles => StudentProfiles;

    IQueryable<TutorProfile> IAppDbContext.TutorProfiles => TutorProfiles;

    IQueryable<TutorSubject> IAppDbContext.TutorSubjects => TutorSubjects;

    IQueryable<TutorCertificate> IAppDbContext.TutorCertificates => TutorCertificates;

    IQueryable<TutorAvailability> IAppDbContext.TutorAvailabilities => TutorAvailabilities;

    IQueryable<Booking> IAppDbContext.Bookings => Bookings;

    IQueryable<BookingSession> IAppDbContext.BookingSessions => BookingSessions;

    IQueryable<Review> IAppDbContext.Reviews => Reviews;

    IQueryable<Assignment> IAppDbContext.Assignments => Assignments;

    IQueryable<LedgerAccount> IAppDbContext.LedgerAccounts => LedgerAccounts;

    IQueryable<Journal> IAppDbContext.Journals => Journals;

    IQueryable<LedgerEntry> IAppDbContext.LedgerEntries => LedgerEntries;

    IQueryable<Payment> IAppDbContext.Payments => Payments;

    IQueryable<Coupon> IAppDbContext.Coupons => Coupons;

    IQueryable<CouponRedemption> IAppDbContext.CouponRedemptions => CouponRedemptions;

    IQueryable<BlogPost> IAppDbContext.BlogPosts => BlogPosts;

    IQueryable<Withdrawal> IAppDbContext.Withdrawals => Withdrawals;

    IQueryable<SessionDispute> IAppDbContext.SessionDisputes => SessionDisputes;

    IQueryable<Conversation> IAppDbContext.Conversations => Conversations;

    IQueryable<ConversationParticipant> IAppDbContext.ConversationParticipants =>
        ConversationParticipants;

    IQueryable<Message> IAppDbContext.Messages => Messages;

    IQueryable<ChatAttachment> IAppDbContext.ChatAttachments => ChatAttachments;

    IQueryable<Notification> IAppDbContext.Notifications => Notifications;

    IQueryable<DeviceToken> IAppDbContext.DeviceTokens => DeviceTokens;

    IQueryable<WhiteboardSnapshot> IAppDbContext.WhiteboardSnapshots => WhiteboardSnapshots;

    IQueryable<LectureSegment> IAppDbContext.LectureSegments => LectureSegments;

    IQueryable<GroupClass> IAppDbContext.GroupClasses => GroupClasses;

    IQueryable<AiConversation> IAppDbContext.AiConversations => AiConversations;

    IQueryable<AiMessage> IAppDbContext.AiMessages => AiMessages;

    IQueryable<LearningDocument> IAppDbContext.LearningDocuments => LearningDocuments;

    IQueryable<DocumentChunk> IAppDbContext.DocumentChunks => DocumentChunks;

    IQueryable<StudyItem> IAppDbContext.StudyItems => StudyItems;

    IQueryable<QuizAttempt> IAppDbContext.QuizAttempts => QuizAttempts;

    IQueryable<XpEvent> IAppDbContext.XpEvents => XpEvents;

    IQueryable<UserBadge> IAppDbContext.UserBadges => UserBadges;

    IQueryable<FocusSession> IAppDbContext.FocusSessions => FocusSessions;

    IQueryable<QuizBattleQuestion> IAppDbContext.QuizBattleQuestions => QuizBattleQuestions;

    IQueryable<QuizBattleMatch> IAppDbContext.QuizBattleMatches => QuizBattleMatches;

    IQueryable<QuizBattleParticipant> IAppDbContext.QuizBattleParticipants =>
        QuizBattleParticipants;

    IQueryable<QuizBattleAnswer> IAppDbContext.QuizBattleAnswers => QuizBattleAnswers;

    void IAppDbContext.Add<TEntity>(TEntity entity) => Add(entity);

    void IAppDbContext.Remove<TEntity>(TEntity entity) => Remove(entity);

    /// <summary>
    /// Lưu qua cổng của Application, dịch lỗi provider sang exception của Application (handler trả 409 mà không biết
    /// Npgsql): unique (<c>23505</c>) → <see cref="UniqueConstraintViolationException"/>, exclusion (<c>23P01</c>) →
    /// <see cref="ExclusionConstraintViolationException"/>, concurrency token lệch →
    /// <see cref="ConcurrencyConflictException"/>, deadlock/serialization (<c>40P01</c>/<c>40001</c>) →
    /// <see cref="TransientDatabaseConflictException"/>. Lời gọi trực tiếp
    /// <see cref="DbContext.SaveChangesAsync(CancellationToken)"/> (Identity, seed) giữ nguyên exception của EF.
    /// </summary>
    async Task<int> IAppDbContext.SaveChangesAsync(CancellationToken cancellationToken)
    {
        try
        {
            return await SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            throw new ConcurrencyConflictException(ex.Message, ex);
        }
        catch (DbUpdateException ex)
            when (ex.InnerException
                    is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation } pg
            )
        {
            throw new UniqueConstraintViolationException(pg.ConstraintName, ex.Message, ex);
        }
        catch (DbUpdateException ex)
            when (ex.InnerException
                    is PostgresException { SqlState: PostgresErrorCodes.ExclusionViolation } pg
            )
        {
            throw new ExclusionConstraintViolationException(pg.ConstraintName, ex.Message, ex);
        }
        catch (Exception ex) when (IsTransientConflict(ex))
        {
            throw new TransientDatabaseConflictException(ex.Message, ex);
        }
    }

    /// <summary>
    /// Deadlock/serialization failure khi lưu. Execution strategy mặc định của Npgsql (không thử lại) bọc lỗi tạm thời
    /// trong <see cref="InvalidOperationException"/> ("likely due to a transient failure") quanh
    /// <see cref="DbUpdateException"/>, nên phải xét cả hai dạng.
    /// </summary>
    private static bool IsTransientConflict(Exception ex)
    {
        var update = ex as DbUpdateException;
        if (
            update is null
            && ex is InvalidOperationException { InnerException: DbUpdateException inner }
        )
        {
            update = inner;
        }

        return update?.InnerException
            is PostgresException
            {
                SqlState: PostgresErrorCodes.DeadlockDetected
                    or PostgresErrorCodes.SerializationFailure
            };
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        TouchModifiedAggregates();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(
        bool acceptAllChangesOnSuccess,
        CancellationToken cancellationToken = default
    )
    {
        TouchModifiedAggregates();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    /// <summary>Đánh dấu gốc aggregate đã sửa khi chỉ tập con đổi (concurrency token xmin nằm ở gốc).</summary>
    private void TouchModifiedAggregates()
    {
        ChangeTracker.DetectChanges();
        TouchModifiedBookings();
        TouchModifiedTutorProfiles();
        TouchModifiedGroupClasses();
    }

    /// <summary>
    /// <see cref="GroupClass"/> là aggregate: thêm/đổi một chỗ cũng là sửa lớp. Đánh dấu lớp đã sửa để UPDATE
    /// <c>group_classes</c> chạy kèm kiểm tra <c>xmin</c> — hai học viên tranh chỗ cuối cùng thì bên đến sau nhận 409 thay vì
    /// vượt sức chứa.
    /// </summary>
    private void TouchModifiedGroupClasses()
    {
        var ids = ChangeTracker
            .Entries<GroupClassEnrollment>()
            .Where(e => e.State is EntityState.Added or EntityState.Modified)
            .Select(e => e.Entity.GroupClassId)
            .ToHashSet();
        if (ids.Count == 0)
        {
            return;
        }

        foreach (
            var entry in ChangeTracker
                .Entries<GroupClass>()
                .Where(e => e.State == EntityState.Unchanged && ids.Contains(e.Entity.Id))
        )
        {
            entry.Property(g => g.UpdatedAt).IsModified = true;
        }
    }

    /// <summary>
    /// <see cref="Booking"/> là aggregate: đổi một buổi học (hoàn thành, vắng mặt, huỷ) cũng là đổi booking. Đánh dấu
    /// booking cha đã sửa để câu UPDATE <c>bookings</c> luôn chạy kèm kiểm tra <c>xmin</c> — hai thao tác song song
    /// trên cùng booking (vd. huỷ và hoàn thành buổi) không ghi đè nhau mà bên đến sau nhận 409.
    /// </summary>
    private void TouchModifiedBookings()
    {
        var bookingIds = ChangeTracker
            .Entries<BookingSession>()
            .Where(e => e.State == EntityState.Modified)
            .Select(e => e.Entity.BookingId)
            .ToHashSet();
        if (bookingIds.Count == 0)
        {
            return;
        }

        foreach (
            var entry in ChangeTracker
                .Entries<Booking>()
                .Where(e => e.State == EntityState.Unchanged && bookingIds.Contains(e.Entity.Id))
        )
        {
            // AuditableEntityInterceptor gán giá trị thật cho UpdatedAt khi entry ở trạng thái Modified.
            entry.Property(b => b.UpdatedAt).IsModified = true;
        }
    }

    /// <summary>
    /// <see cref="TutorProfile"/> là aggregate: thêm/gỡ/sửa môn–cấp, bằng cấp, khung rảnh cũng là sửa hồ sơ. Đánh dấu hồ sơ
    /// cha đã sửa để UPDATE <c>tutor_profiles</c> chạy kèm kiểm tra <c>xmin</c> — hai lần thay lịch rảnh hay tải bằng
    /// song song không trộn dữ liệu/vượt giới hạn 10 bằng, bên đến sau nhận 409.
    /// </summary>
    private void TouchModifiedTutorProfiles()
    {
        var changed = new HashSet<Guid>();
        foreach (var entry in ChangeTracker.Entries())
        {
            if (
                entry.State
                is not (EntityState.Added or EntityState.Deleted or EntityState.Modified)
            )
            {
                continue;
            }

            switch (entry.Entity)
            {
                case TutorSubject s:
                    changed.Add(s.TutorProfileId);
                    break;
                case TutorCertificate c:
                    changed.Add(c.TutorProfileId);
                    break;
                case TutorAvailability a:
                    changed.Add(a.TutorProfileId);
                    break;
                default:
                    break;
            }
        }

        if (changed.Count == 0)
        {
            return;
        }

        foreach (
            var entry in ChangeTracker
                .Entries<TutorProfile>()
                .Where(e => e.State == EntityState.Unchanged && changed.Contains(e.Entity.Id))
        )
        {
            entry.Property(p => p.UpdatedAt).IsModified = true;
        }
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.HasPostgresExtension("vector");

        // Bảng Identity: bỏ tiền tố AspNet cho gọn; cột tự ra snake_case nhờ naming convention.
        builder.Entity<AppUser>().ToTable("users");
        builder.Entity<AppRole>().ToTable("roles");
        builder.Entity<IdentityUserRole<Guid>>().ToTable("user_roles");
        builder.Entity<IdentityUserClaim<Guid>>().ToTable("user_claims");
        builder.Entity<IdentityUserLogin<Guid>>().ToTable("user_logins");
        builder.Entity<IdentityUserToken<Guid>>().ToTable("user_tokens");
        builder.Entity<IdentityRoleClaim<Guid>>().ToTable("role_claims");

        builder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);

        // Id entity miền sinh ở client (UUID v7 trong constructor). Đánh dấu không sinh ở DB để EF coi
        // entity con mới gắn qua navigation là Added (INSERT) chứ không phải Modified (UPDATE).
        foreach (var entityType in builder.Model.GetEntityTypes())
        {
            if (typeof(Entity).IsAssignableFrom(entityType.ClrType))
            {
                builder
                    .Entity(entityType.ClrType)
                    .Property(nameof(Entity.Id))
                    .ValueGeneratedNever();
            }
        }
    }
}
