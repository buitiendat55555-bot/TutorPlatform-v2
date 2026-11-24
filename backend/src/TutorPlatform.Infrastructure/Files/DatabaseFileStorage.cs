using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Infrastructure.Persistence;

namespace TutorPlatform.Infrastructure.Files;

/// <summary>
/// <see cref="IFileStorage"/> lưu tệp trong bảng <c>stored_files</c> (bytea). Dành cho host có đĩa tạm (Render Free) khi chưa có
/// dịch vụ lưu trữ ngoài: tệp không mất khi API khởi động lại. Kích thước đã bị chặn ở tầng ứng dụng (ảnh/tài liệu ≤ vài MB).
/// Singleton nên mỗi thao tác mở một scope DbContext riêng.
/// </summary>
public sealed partial class DatabaseFileStorage(IServiceScopeFactory scopes, TimeProvider time)
    : IFileStorage
{
    public async Task<string> SaveAsync(
        string category,
        Stream content,
        string extension,
        CancellationToken cancellationToken = default
    )
    {
        ArgumentNullException.ThrowIfNull(content);
        if (category is null || !CategoryRegex().IsMatch(category))
        {
            throw new ArgumentException("Nhóm file không hợp lệ.", nameof(category));
        }

        if (extension is null || !ExtensionRegex().IsMatch(extension))
        {
            throw new ArgumentException("Phần mở rộng không hợp lệ.", nameof(extension));
        }

        using var buffer = new MemoryStream();
        await content.CopyToAsync(buffer, cancellationToken);
        var key = $"{category}/{Guid.NewGuid():N}{extension.ToLowerInvariant()}";
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.Set<StoredFile>()
            .Add(
                new StoredFile
                {
                    Key = key,
                    Content = buffer.ToArray(),
                    CreatedAt = time.GetUtcNow(),
                }
            );
        await db.SaveChangesAsync(cancellationToken);
        return key;
    }

    public async Task<Stream?> OpenReadAsync(
        string key,
        CancellationToken cancellationToken = default
    )
    {
        Validate(key);
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var bytes = await db.Set<StoredFile>()
            .AsNoTracking()
            .Where(f => f.Key == key)
            .Select(f => f.Content)
            .FirstOrDefaultAsync(cancellationToken);
        return bytes is null ? null : new MemoryStream(bytes, writable: false);
    }

    public async Task DeleteAsync(string key, CancellationToken cancellationToken = default)
    {
        Validate(key);
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Set<StoredFile>().Where(f => f.Key == key).ExecuteDeleteAsync(cancellationToken);
    }

    private static void Validate(string key)
    {
        if (key is null || !KeyRegex().IsMatch(key))
        {
            throw new ArgumentException("Khoá file không hợp lệ.", nameof(key));
        }
    }

    [GeneratedRegex("^[a-z0-9]+(?:-[a-z0-9]+)*$", RegexOptions.CultureInvariant)]
    private static partial Regex CategoryRegex();

    [GeneratedRegex(@"^\.[A-Za-z0-9]{1,10}$", RegexOptions.CultureInvariant)]
    private static partial Regex ExtensionRegex();

    [GeneratedRegex(
        @"^[a-z0-9]+(?:-[a-z0-9]+)*/[0-9a-f]{32}\.[a-z0-9]{1,10}$",
        RegexOptions.CultureInvariant
    )]
    private static partial Regex KeyRegex();
}
