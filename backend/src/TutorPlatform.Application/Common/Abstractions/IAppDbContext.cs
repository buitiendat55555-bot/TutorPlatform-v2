using TutorPlatform.Domain.Ai;
using TutorPlatform.Domain.Assignments;
using TutorPlatform.Domain.Blog;
using TutorPlatform.Domain.Bookings;
using TutorPlatform.Domain.Catalog;
using TutorPlatform.Domain.Chat;
using TutorPlatform.Domain.Classroom;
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

namespace TutorPlatform.Application.Common.Abstractions;

/// <summary>
/// Cổng truy cập dữ liệu cho use case. Chỉ lộ <see cref="IQueryable{T}"/> theo từng tập entity (bổ sung khi
/// có entity mới), thêm/xoá và lưu — không lộ kiểu của EF Core. Truy vấn async đi qua <see cref="IQueryExecutor"/>.
/// </summary>
public interface IAppDbContext
{
    IQueryable<Subject> Subjects { get; }

    IQueryable<GradeLevel> GradeLevels { get; }

    IQueryable<StudentProfile> StudentProfiles { get; }

    IQueryable<TutorProfile> TutorProfiles { get; }

    /// <summary>Chỉ để truy vấn/lọc; thêm/xoá đi qua <see cref="TutorProfile.AddSubject"/>.</summary>
    IQueryable<TutorSubject> TutorSubjects { get; }

    /// <summary>Chỉ để truy vấn; thêm/xoá qua <see cref="TutorProfile.AddCertificate"/>.</summary>
    IQueryable<TutorCertificate> TutorCertificates { get; }

    /// <summary>Chỉ để truy vấn; thay qua <see cref="TutorProfile.ReplaceAvailability"/>.</summary>
    IQueryable<TutorAvailability> TutorAvailabilities { get; }

    IQueryable<Booking> Bookings { get; }

    /// <summary>Chỉ để truy vấn (vd. kiểm trùng lịch); đổi trạng thái qua <see cref="Booking"/>.</summary>
    IQueryable<BookingSession> BookingSessions { get; }

    IQueryable<Review> Reviews { get; }

    /// <summary>Bài tập (kèm bài nộp); đổi trạng thái qua <see cref="Assignment"/>.</summary>
    IQueryable<Assignment> Assignments { get; }

    /// <summary>Chỉ để truy vấn; số dư chỉ đổi qua <c>ILedgerService</c>.</summary>
    IQueryable<LedgerAccount> LedgerAccounts { get; }

    /// <summary>Chỉ để truy vấn; ghi qua <c>ILedgerService</c>.</summary>
    IQueryable<Journal> Journals { get; }

    /// <summary>Chỉ để truy vấn (bất biến).</summary>
    IQueryable<LedgerEntry> LedgerEntries { get; }

    IQueryable<Payment> Payments { get; }

    /// <summary>Chỉ để truy vấn; đổi/khoá qua <c>ICouponRepository</c> và <c>CouponRedeemer</c>.</summary>
    IQueryable<Coupon> Coupons { get; }

    IQueryable<CouponRedemption> CouponRedemptions { get; }

    /// <summary>Bài blog; đổi qua <see cref="BlogPost"/> (theo dõi thay đổi), thêm/xoá qua Add/Remove.</summary>
    IQueryable<BlogPost> BlogPosts { get; }

    IQueryable<Withdrawal> Withdrawals { get; }

    IQueryable<SessionDispute> SessionDisputes { get; }

    IQueryable<Conversation> Conversations { get; }

    /// <summary>Chỉ để truy vấn; thêm qua <see cref="Conversation.Start"/>, đổi mốc đọc qua <see cref="Conversation.MarkRead"/>.</summary>
    IQueryable<ConversationParticipant> ConversationParticipants { get; }

    /// <summary>Tạo qua <see cref="Conversation.PostMessage"/> rồi <c>Add</c>.</summary>
    IQueryable<Message> Messages { get; }

    IQueryable<ChatAttachment> ChatAttachments { get; }

    IQueryable<Notification> Notifications { get; }

    /// <summary>Token push FCM của thiết bị; ghi qua command đăng ký/gỡ token.</summary>
    IQueryable<DeviceToken> DeviceTokens { get; }

    IQueryable<WhiteboardSnapshot> WhiteboardSnapshots { get; }

    /// <summary>Buổi học nhóm (Đợt 3).</summary>
    IQueryable<GroupClass> GroupClasses { get; }

    /// <summary>Lời giảng đã chép thành chữ (Đợt 2).</summary>
    IQueryable<LectureSegment> LectureSegments { get; }

    /// <summary>Cuộc trò chuyện với trợ giảng AI; chỉ chủ sở hữu truy cập (use case luôn lọc theo owner).</summary>
    IQueryable<AiConversation> AiConversations { get; }

    IQueryable<AiMessage> AiMessages { get; }

    /// <summary>Tài liệu học (nguồn RAG); use case luôn lọc theo quyền (chủ sở hữu hoặc thành viên buổi học).</summary>
    IQueryable<LearningDocument> LearningDocuments { get; }

    /// <summary>Chỉ để truy vấn; ghi đoạn + embedding qua <c>IDocumentChunkStore</c>.</summary>
    IQueryable<DocumentChunk> DocumentChunks { get; }

    /// <summary>Nội dung học tập do AI sinh; use case luôn lọc theo quyền (chủ sở hữu hoặc thành viên buổi học được chia sẻ).</summary>
    IQueryable<StudyItem> StudyItems { get; }

    IQueryable<QuizAttempt> QuizAttempts { get; }

    /// <summary>Chỉ để truy vấn; ghi qua <c>IGamificationStore</c> (INSERT ... ON CONFLICT DO NOTHING).</summary>
    IQueryable<XpEvent> XpEvents { get; }

    /// <summary>Chỉ để truy vấn; ghi qua <c>IGamificationStore</c>.</summary>
    IQueryable<UserBadge> UserBadges { get; }

    /// <summary>Phiên tập trung 25 phút (Pomodoro + cây) của học viên.</summary>
    IQueryable<FocusSession> FocusSessions { get; }

    /// <summary>Ngân hàng câu hỏi Quiz Battle (admin CRUD; trận chọn câu từ các câu IsActive).</summary>
    IQueryable<QuizBattleQuestion> QuizBattleQuestions { get; }

    IQueryable<QuizBattleMatch> QuizBattleMatches { get; }

    IQueryable<QuizBattleParticipant> QuizBattleParticipants { get; }

    IQueryable<QuizBattleAnswer> QuizBattleAnswers { get; }

    void Add<TEntity>(TEntity entity)
        where TEntity : class;

    void Remove<TEntity>(TEntity entity)
        where TEntity : class;

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
