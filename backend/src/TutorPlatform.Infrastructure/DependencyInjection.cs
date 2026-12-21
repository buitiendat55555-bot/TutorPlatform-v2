using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using TutorPlatform.Application.Admin.Finance;
using TutorPlatform.Application.Bookings.Abstractions;
using TutorPlatform.Application.Chat.Abstractions;
using TutorPlatform.Application.Classroom;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Application.Common.Realtime;
using TutorPlatform.Application.Ledger;
using TutorPlatform.Application.Notifications;
using TutorPlatform.Application.Payments.Abstractions;
using TutorPlatform.Application.Tutors.Abstractions;
using TutorPlatform.Application.Users.Avatar;
using TutorPlatform.Application.Withdrawals.Abstractions;
using TutorPlatform.Infrastructure.Ai;
using TutorPlatform.Infrastructure.BackgroundJobs;
using TutorPlatform.Infrastructure.Files;
using TutorPlatform.Infrastructure.Identity;
using TutorPlatform.Infrastructure.Payments;
using TutorPlatform.Infrastructure.Persistence;
using TutorPlatform.Infrastructure.Persistence.Seeding;
using TutorPlatform.Infrastructure.Push;
using TutorPlatform.Infrastructure.Realtime;

namespace TutorPlatform.Infrastructure;

public static class DependencyInjection
{
    public const string ConnectionStringName = "Default";

    /// <summary>
    /// Đăng ký dịch vụ hạ tầng: EF Core (PostgreSQL + pgvector), truy vấn, đồng hồ hệ thống, Identity + JWT,
    /// phân quyền, email, lưu file cục bộ, danh bạ người dùng, seed dữ liệu.
    /// </summary>
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration
    )
    {
        ArgumentNullException.ThrowIfNull(configuration);

        services.TryAddSingleton(TimeProvider.System);
        services.TryAddSingleton<AuditableEntityInterceptor>();
        services.TryAddSingleton<PostCommitInterceptor>();

        // Cho phép host (vd. test) đăng ký DbContext theo cách riêng trước khi gọi hàm này.
        if (!services.Any(d => d.ServiceType == typeof(DbContextOptions<AppDbContext>)))
        {
            var connectionString = configuration.GetConnectionString(ConnectionStringName);
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new InvalidOperationException(
                    $"Thiếu chuỗi kết nối 'ConnectionStrings:{ConnectionStringName}'. Đặt bằng "
                        + "appsettings.Development.json, dotnet user-secrets hoặc biến môi trường "
                        + $"ConnectionStrings__{ConnectionStringName}."
                );
            }

            services.AddDbContext<AppDbContext>(
                (sp, options) =>
                    AppDbContextOptions
                        .Configure(options, connectionString)
                        .AddInterceptors(
                            sp.GetRequiredService<AuditableEntityInterceptor>(),
                            sp.GetRequiredService<PostCommitInterceptor>()
                        )
            );
        }

        services.AddScoped<IAppDbContext>(sp => sp.GetRequiredService<AppDbContext>());
        services.AddScoped<IQueryExecutor, EfQueryExecutor>();
        services.AddScoped<IUnitOfWork, EfUnitOfWork>();
        services.AddScoped<
            TutorPlatform.Application.Ai.Documents.IDocumentUserLock,
            DocumentUserLock
        >();
        services.AddScoped<
            TutorPlatform.Application.QuizBattle.IQuizBattleUserLock,
            QuizBattleUserLock
        >();
        services.AddScoped<IUserDirectory, UserDirectory>();
        services.AddScoped<IUserAvatars, UserAvatars>();
        services.AddScoped<ITutorProfileRepository, TutorProfileRepository>();
        services.AddScoped<IBookingRepository, BookingRepository>();
        services.AddScoped<
            TutorPlatform.Application.GroupClasses.IGroupClassRepository,
            GroupClassRepository
        >();
        services.AddScoped<IPaymentRepository, PaymentRepository>();
        services.AddScoped<TutorPlatform.Application.Coupons.ICouponRepository, CouponRepository>();
        services.AddScoped<ILedgerService, LedgerService>();
        services.AddScoped<IWithdrawalRepository, WithdrawalRepository>();
        services.AddScoped<IFinanceReadService, FinanceReadService>();
        services.AddScoped<IRealtimePublisher, RealtimePublisher>();
        services.AddScoped<IChatRepository, ChatRepository>();
        services.AddScoped<
            Application.Notifications.Abstractions.INotificationRepository,
            NotificationRepository
        >();
        services.AddScoped<INotificationDelivery, NotificationDelivery>();
        services.AddScoped<Application.Gamification.IGamificationStore, GamificationStore>();
        services.AddPush();
        services.TryAddSingleton(sp =>
            ChatSettingsFactory.Create(sp.GetRequiredService<IConfiguration>())
        );
        services.TryAddSingleton<IPresenceTracker>(sp =>
            RealtimeSettingsFactory.CreatePresenceTracker(sp.GetRequiredService<IConfiguration>())
        );
        services.TryAddSingleton(sp =>
            ClassroomSettingsFactory.Create(sp.GetRequiredService<IConfiguration>())
        );
        services.TryAddSingleton(sp =>
            QuizBattleSettingsFactory.Create(sp.GetRequiredService<IConfiguration>())
        );
        services.AddHostedService<ClassroomSettingsCheck>();
        services.AddScoped<
            TutorPlatform.Application.Classroom.IGuestInviteRepository,
            GuestInviteRepository
        >();
        services.AddHostedService<GuestInviteRestorer>();
        services.AddHostedService<FocusSettingsCheck>();
        services.TryAddSingleton(sp =>
            FocusSettingsFactory.Create(
                sp.GetRequiredService<IConfiguration>(),
                sp.GetService<Microsoft.Extensions.Hosting.IHostEnvironment>()
            )
        );
        services.AddPayments();
        services.TryAddSingleton(sp =>
            BookingSettingsFactory.Create(sp.GetRequiredService<IConfiguration>())
        );

        services
            .AddOptions<ReminderOptions>()
            .BindConfiguration(ReminderOptions.SectionName)
            .ValidateDataAnnotations()
            .Validate(
                o => o.HasValidDurations,
                "Reminders:Interval phải từ 10 giây tới 1 giờ và Reminders:LeadTime từ 1 giờ tới 7 ngày."
            )
            .ValidateOnStart();
        services.AddHostedService<BookingMaintenanceWorker>();
        // Hàng đợi khúc lời giảng dùng chung với Application (TryAdd: dựng riêng tầng Infrastructure vẫn đủ phụ thuộc).
        services.TryAddSingleton<ILectureChunkChannel, LectureChunkChannel>();
        services.AddHostedService<LectureTranscriptionWorker>();
        services.TryAddSingleton<Application.Ai.Study.SessionReviewJobs>();
        services.AddHostedService<SessionReviewWorker>();

        services.AddOptions<FileStorageOptions>().BindConfiguration(FileStorageOptions.SectionName);
        services.AddStorage();

        services.AddLocalAi(configuration);

        services.AddAuthInfrastructure();

        services.AddOptions<SeedOptions>().BindConfiguration(SeedOptions.SectionName);
        services.AddScoped<ReferenceDataSeeder>();
        services.AddScoped<AdminBootstrapSeeder>();
        services.AddScoped<DemoSeeder>();

        return services;
    }
}
