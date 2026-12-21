using Microsoft.EntityFrameworkCore;
using TutorPlatform.Application.Users.Avatar;

namespace TutorPlatform.Infrastructure.Persistence.Seeding;

public sealed partial class DemoSeeder
{
    /// <summary>Tiền tố tài nguyên nhúng của ảnh đại diện gia sư demo (<c>Persistence/Seeding/Avatars/*.png</c>).</summary>
    public const string AvatarResourcePrefix = "DemoAvatars.";

    /// <summary>
    /// Đợt 17: gia sư demo chưa có ảnh đại diện thì gán ảnh chân dung vẽ tay nhúng sẵn (sinh từ chính
    /// <c>SketchAvatarPainter</c> của app bằng <c>mobile/tool/render_demo_avatars_test.dart</c>) — web và app hiện cùng
    /// một hình. Lưu qua <see cref="Application.Common.Abstractions.IFileStorage"/> như ảnh người dùng tải lên.
    /// Không đè ảnh đã có (người dùng tự đổi ảnh thì giữ).
    /// </summary>
    private async Task<int> SeedTutorAvatarsAsync(CancellationToken cancellationToken)
    {
        var assembly = typeof(DemoSeeder).Assembly;
        var assigned = 0;
        foreach (var seed in SeedData.Tutors)
        {
            var name = seed.Email[..seed.Email.IndexOf('@', StringComparison.Ordinal)];
            await using var resource = assembly.GetManifestResourceStream(
                $"{AvatarResourcePrefix}{name}.png"
            );
            if (resource is null)
            {
                continue;
            }

            var normalized = seed.Email.ToUpperInvariant();
            var user = await db.Users.FirstOrDefaultAsync(
                u => u.NormalizedEmail == normalized,
                cancellationToken
            );
            if (user is null || !string.IsNullOrEmpty(user.AvatarKey))
            {
                continue;
            }

            user.AvatarKey = await fileStorage.SaveAsync(
                UploadMyAvatarCommandHandler.StorageCategory,
                resource,
                ".png",
                cancellationToken
            );
            assigned++;
        }

        if (assigned > 0)
        {
            await db.SaveChangesAsync(cancellationToken);
        }

        return assigned;
    }

    [Microsoft.Extensions.Logging.LoggerMessage(
        Level = Microsoft.Extensions.Logging.LogLevel.Information,
        Message = "Seed demo: gán {Count} ảnh đại diện cho gia sư demo."
    )]
    private partial void LogAvatarsSeeded(int count);
}
