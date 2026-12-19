using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using TutorPlatform.Application.Auth.Common;
using TutorPlatform.Application.Bookings.Actions;
using TutorPlatform.Application.Common.Behaviors;
using TutorPlatform.Application.Payouts;

namespace TutorPlatform.Application;

public static class DependencyInjection
{
    /// <summary>Đăng ký dịch vụ của lớp Application: Mediator (handler + pipeline) và validator.</summary>
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        // Scoped: handler dùng DbContext (scoped) nên mediator và handler cùng vòng đời request.
        services.AddMediator(options =>
        {
            options.ServiceLifetime = ServiceLifetime.Scoped;
            options.Assemblies = [typeof(AssemblyReference)];
            options.PipelineBehaviors = [typeof(ValidationBehavior<,>)];
        });

        services.AddValidatorsFromAssembly(
            typeof(AssemblyReference).Assembly,
            ServiceLifetime.Scoped,
            includeInternalTypes: true,
            // Validator của đầu ra model (Study.Schemas) cần tham số số học dựng tay lúc chạy, không phải dịch vụ DI.
            filter: r => r.ValidatorType.Namespace != "TutorPlatform.Application.Ai.Study.Schemas"
        );

        services.AddScoped<EmailConfirmationSender>();
        services.AddScoped<BookingActionContext>();
        services.AddScoped<EscrowLedger>();
        services.AddScoped<Coupons.CouponRedeemer>();
        services.AddSingleton<Coupons.CouponAttemptLimiter>();
        services.AddScoped<Withdrawals.WithdrawalTransitions>();
        services.AddSingleton<Common.Jobs.JobFailureTracker>();
        services.AddScoped<Chat.Common.ConversationReader>();
        services.AddSingleton<Chat.ChatMessageRateLimiter>();
        services.AddSingleton<Chat.ChatReadRateLimiter>();
        services.AddSingleton<Chat.ChatTypingThrottle>();
        services.AddScoped<Notifications.INotificationService, Notifications.NotificationService>();
        services.AddScoped<Notifications.BookingNotifier>();
        services.AddScoped<Gamification.IGamificationService, Gamification.GamificationService>();
        services.AddScoped<Classroom.ClassroomAccess>();
        services.AddScoped<Classroom.WhiteboardSnapshots>();
        services.AddScoped<Classroom.ClassroomRoomGuard>();
        services.AddSingleton<Classroom.IWhiteboardStore, Classroom.WhiteboardStore>();
        services.AddSingleton<Classroom.ClassroomRateLimiter>();
        services.AddSingleton<Classroom.ILiveQuizStore, Classroom.LiveQuizStore>();
        services.AddSingleton<Classroom.IGuestInviteStore, Classroom.GuestInviteStore>();
        services.AddScoped<Classroom.GuestInviteGuard>();
        services.AddSingleton<Classroom.IClassroomQnaStore, Classroom.ClassroomQnaStore>();
        services.AddScoped<Classroom.ClassroomQnaService>();
        services.AddSingleton<Classroom.IClassroomPollStore, Classroom.ClassroomPollStore>();
        services.AddScoped<Classroom.ClassroomPollService>();
        services.AddScoped<Classroom.ClassroomQnaActorResolver>();
        services.AddScoped<Classroom.GuestQnaActorResolver>();
        services.TryAddSingleton<Classroom.ILectureChunkChannel, Classroom.LectureChunkChannel>();
        services.AddScoped<Classroom.LectureExcerpts>();
        services.AddSingleton<Classroom.ClassroomAvailabilityCache>();
        services.AddScoped<
            Classroom.IClassroomAvailability,
            Classroom.CachedClassroomAvailability
        >();
        services.AddScoped<Classroom.ClassroomSweeper>();

        // Quiz Battle: trạng thái phòng sống nằm trong bộ nhớ (singleton, chỉ đúng cho một instance).
        services.AddSingleton<QuizBattle.QuizBattleRateLimiter>();
        services.AddSingleton<
            QuizBattle.IQuizBattleMatchStore,
            QuizBattle.ScopedQuizBattleMatchStore
        >();
        services.AddSingleton<QuizBattle.QuizBattleEngine>();

        services.AddScoped<Ai.AiPreconditions>();
        services.AddScoped<Ai.Chat.PromptBuilder>();
        services.AddScoped<Ai.Chat.AssistantGenerator>();
        services.AddScoped<Ai.Safety.AiInputGuard>();
        services.AddScoped<Ai.Usage.AiQuotaService>();
        services.AddScoped<Ai.Documents.DocumentAccess>();
        services.AddScoped<Ai.Rag.RagService>();
        services.AddScoped<Ai.Structured.StructuredGenerator>();
        services.AddScoped<Ai.Homework.HomeworkHintsGenerator>();
        services.AddScoped<Ai.Study.SessionSourceCollector>();
        services.AddScoped<Ai.Study.StudyAccess>();
        services.AddScoped<Ai.Study.StudyContentService>();
        services.AddScoped<Ai.Study.SessionReviewBuilder>();
        services.AddScoped<Ai.Study.SessionReviewJobRunner>();
        // Bài ôn chạy nền (Đợt 8): hàng đợi + trạng thái việc trong bộ nhớ (một instance, mất khi khởi động lại).
        services.TryAddSingleton<Ai.Study.SessionReviewJobs>();
        services.TryAddSingleton<Ai.Homework.HomeworkProgressStore>();
        services.TryAddSingleton<Ai.Study.AutoSummaryBackoff>();
        services.AddScoped<Ai.Matching.NeedFilterExtractor>();
        services.AddScoped<Assignments.IAssignmentAiGrader, Assignments.AssignmentAiGrader>();

        return services;
    }
}
