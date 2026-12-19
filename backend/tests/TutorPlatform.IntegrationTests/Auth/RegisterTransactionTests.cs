using System.Net;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Domain.Blog;
using TutorPlatform.Domain.Bookings;
using TutorPlatform.Domain.Catalog;
using TutorPlatform.Domain.Chat;
using TutorPlatform.Domain.Classroom;
using TutorPlatform.Domain.Coupons;
using TutorPlatform.Domain.Disputes;
using TutorPlatform.Domain.Ledger;
using TutorPlatform.Domain.Notifications;
using TutorPlatform.Domain.Payments;
using TutorPlatform.Domain.Reviews;
using TutorPlatform.Domain.Students;
using TutorPlatform.Domain.Tutors;
using TutorPlatform.Domain.Withdrawals;
using TutorPlatform.Infrastructure.Persistence;
using TutorPlatform.IntegrationTests.Infrastructure;

namespace TutorPlatform.IntegrationTests.Auth;

/// <summary>Tài khoản và hồ sơ học viên tạo trong cùng giao dịch: lỗi khi lưu hồ sơ thì tài khoản cũng không còn.</summary>
public class RegisterTransactionTests(ApiFactory factory) : DatabaseTest(factory)
{
    private const string Email = "rollback@example.com";

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task ProfileSaveFails_RollsBackUser_AndSendsNoEmail()
    {
        await using var failing = Factory.WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<IAppDbContext>();
                services.AddScoped<IAppDbContext>(sp => new FailingSaveDbContext(
                    sp.GetRequiredService<AppDbContext>()
                ));
            })
        );
        var api = new AuthApi(Factory, failing.CreateClient());

        using var response = await api.RegisterAsync(Email);

        response.StatusCode.ShouldBe(HttpStatusCode.InternalServerError);
        await using var scope = Factory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        (await db.Users.AnyAsync(u => u.Email == Email, Ct)).ShouldBeFalse();
        (await db.Set<StudentProfile>().AnyAsync(Ct)).ShouldBeFalse();
        Factory.Emails.Messages.ShouldBeEmpty();
    }

    [Fact]
    public async Task WithoutFailure_SameRequest_CreatesUserAndProfile()
    {
        // Đối chứng: cùng request với IAppDbContext thật thì cả hai bản ghi đều được lưu.
        using var response = await new AuthApi(Factory, Factory.CreateClient()).RegisterAsync(
            Email
        );

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        await using var scope = Factory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        (await db.Users.AnyAsync(u => u.Email == Email, Ct)).ShouldBeTrue();
        (await db.Set<StudentProfile>().CountAsync(Ct)).ShouldBe(1);
    }

    /// <summary>Giả lập lỗi CSDL khi lưu hồ sơ học viên (sau khi UserManager đã ghi tài khoản trong giao dịch).</summary>
    private sealed class FailingSaveDbContext(AppDbContext inner) : IAppDbContext
    {
        public IQueryable<Subject> Subjects => inner.Subjects;

        public IQueryable<GradeLevel> GradeLevels => inner.GradeLevels;

        public IQueryable<StudentProfile> StudentProfiles => inner.StudentProfiles;

        public IQueryable<TutorProfile> TutorProfiles => inner.TutorProfiles;

        public IQueryable<TutorSubject> TutorSubjects => inner.TutorSubjects;

        public IQueryable<TutorCertificate> TutorCertificates => inner.TutorCertificates;

        public IQueryable<TutorAvailability> TutorAvailabilities => inner.TutorAvailabilities;

        public IQueryable<Booking> Bookings => inner.Bookings;

        public IQueryable<BookingSession> BookingSessions => inner.BookingSessions;

        public IQueryable<Review> Reviews => inner.Reviews;

        public IQueryable<TutorPlatform.Domain.Assignments.Assignment> Assignments =>
            inner.Assignments;

        public IQueryable<LedgerAccount> LedgerAccounts => inner.LedgerAccounts;

        public IQueryable<Journal> Journals => inner.Journals;

        public IQueryable<LedgerEntry> LedgerEntries => inner.LedgerEntries;

        public IQueryable<Payment> Payments => inner.Payments;

        public IQueryable<Coupon> Coupons => inner.Coupons;

        public IQueryable<CouponRedemption> CouponRedemptions => inner.CouponRedemptions;

        public IQueryable<BlogPost> BlogPosts => inner.BlogPosts;

        public IQueryable<Withdrawal> Withdrawals => inner.Withdrawals;

        public IQueryable<SessionDispute> SessionDisputes => inner.SessionDisputes;

        public IQueryable<Conversation> Conversations => inner.Conversations;

        public IQueryable<ConversationParticipant> ConversationParticipants =>
            inner.ConversationParticipants;

        public IQueryable<Message> Messages => inner.Messages;

        public IQueryable<ChatAttachment> ChatAttachments => inner.ChatAttachments;

        public IQueryable<Notification> Notifications => inner.Notifications;

        public IQueryable<DeviceToken> DeviceTokens => inner.DeviceTokens;

        public IQueryable<WhiteboardSnapshot> WhiteboardSnapshots => inner.WhiteboardSnapshots;

        public IQueryable<LectureSegment> LectureSegments => inner.LectureSegments;
        public IQueryable<TutorPlatform.Domain.GroupClasses.GroupClass> GroupClasses =>
            inner.GroupClasses;

        public IQueryable<TutorPlatform.Domain.Ai.AiConversation> AiConversations =>
            inner.AiConversations;

        public IQueryable<TutorPlatform.Domain.Ai.AiMessage> AiMessages => inner.AiMessages;

        public IQueryable<TutorPlatform.Domain.Ai.LearningDocument> LearningDocuments =>
            inner.LearningDocuments;

        public IQueryable<TutorPlatform.Domain.Ai.DocumentChunk> DocumentChunks =>
            inner.DocumentChunks;

        public IQueryable<TutorPlatform.Domain.Ai.StudyItem> StudyItems => inner.StudyItems;

        public IQueryable<TutorPlatform.Domain.Ai.QuizAttempt> QuizAttempts => inner.QuizAttempts;

        public IQueryable<TutorPlatform.Domain.Gamification.XpEvent> XpEvents => inner.XpEvents;

        public IQueryable<TutorPlatform.Domain.Gamification.UserBadge> UserBadges =>
            inner.UserBadges;

        public IQueryable<TutorPlatform.Domain.Focus.FocusSession> FocusSessions =>
            inner.FocusSessions;

        public IQueryable<TutorPlatform.Domain.QuizBattle.QuizBattleQuestion> QuizBattleQuestions =>
            inner.QuizBattleQuestions;

        public IQueryable<TutorPlatform.Domain.QuizBattle.QuizBattleMatch> QuizBattleMatches =>
            inner.QuizBattleMatches;

        public IQueryable<TutorPlatform.Domain.QuizBattle.QuizBattleParticipant> QuizBattleParticipants =>
            inner.QuizBattleParticipants;

        public IQueryable<TutorPlatform.Domain.QuizBattle.QuizBattleAnswer> QuizBattleAnswers =>
            inner.QuizBattleAnswers;

        public void Add<TEntity>(TEntity entity)
            where TEntity : class => inner.Add(entity);

        public void Remove<TEntity>(TEntity entity)
            where TEntity : class => inner.Remove(entity);

        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) =>
            throw new DbUpdateException("Lỗi giả lập khi lưu hồ sơ học viên.");
    }
}
