using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Domain.Bookings;
using TutorPlatform.Domain.Catalog;
using TutorPlatform.Domain.Common;
using TutorPlatform.Domain.Reviews;
using TutorPlatform.Domain.Students;
using TutorPlatform.Domain.Tutors;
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

    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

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

    void IAppDbContext.Add<TEntity>(TEntity entity) => Add(entity);

    void IAppDbContext.Remove<TEntity>(TEntity entity) => Remove(entity);

    /// <summary>
    /// Lưu qua cổng của Application: vi phạm unique (PostgreSQL <c>23505</c>) → <see cref="UniqueConstraintViolationException"/>
    /// để handler trả 409 mà không biết Npgsql. Lời gọi trực tiếp <see cref="DbContext.SaveChangesAsync(CancellationToken)"/>
    /// (Identity, seed) giữ nguyên <see cref="DbUpdateException"/>.
    /// </summary>
    async Task<int> IAppDbContext.SaveChangesAsync(CancellationToken cancellationToken)
    {
        try
        {
            return await SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex)
            when (ex.InnerException
                    is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation } pg
            )
        {
            throw new UniqueConstraintViolationException(pg.ConstraintName, ex.Message, ex);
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
