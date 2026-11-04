using System.Text.RegularExpressions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using TutorPlatform.Application.Common.Abstractions;

namespace TutorPlatform.Infrastructure.Files;

/// <summary>
/// <see cref="IFileStorage"/> trên đĩa cục bộ. Khoá dạng <c>{category}/{guid-32-hex}{ext}</c> do kho tự sinh; mọi khoá
/// nhận vào được kiểm tra đúng định dạng và đường dẫn đầy đủ phải nằm trong thư mục gốc (chặn path traversal).
/// Ghi vào file tạm rồi đổi tên để không bao giờ để lại file ghi dở dưới tên thật.
/// </summary>
public sealed partial class LocalFileStorage : IFileStorage
{
    private readonly string _root;

    public LocalFileStorage(IOptions<FileStorageOptions> options, IHostEnvironment environment)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(environment);
        var configured = options.Value.RootPath;
        if (string.IsNullOrWhiteSpace(configured))
        {
            throw new InvalidOperationException(
                $"Thiếu cấu hình '{FileStorageOptions.SectionName}:RootPath'."
            );
        }

        _root = Path.GetFullPath(
            Path.IsPathRooted(configured)
                ? configured
                : Path.Combine(environment.ContentRootPath, configured)
        );
    }

    /// <summary>Thư mục gốc tuyệt đối (để test/chẩn đoán).</summary>
    public string RootPath => _root;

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

        var key = $"{category}/{Guid.NewGuid():N}{extension.ToLowerInvariant()}";
        var path = FullPath(key);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);

        var tempPath = path + ".tmp";
        try
        {
            await using (
                var file = new FileStream(
                    tempPath,
                    FileMode.CreateNew,
                    FileAccess.Write,
                    FileShare.None,
                    bufferSize: 81920,
                    useAsync: true
                )
            )
            {
                await content.CopyToAsync(file, cancellationToken);
            }

            File.Move(tempPath, path);
        }
        catch
        {
            File.Delete(tempPath);
            throw;
        }

        return key;
    }

    public Task<Stream?> OpenReadAsync(string key, CancellationToken cancellationToken = default)
    {
        var path = FullPath(key);
        if (!File.Exists(path))
        {
            return Task.FromResult<Stream?>(null);
        }

        Stream stream = new FileStream(
            path,
            FileMode.Open,
            FileAccess.Read,
            FileShare.Read,
            bufferSize: 81920,
            useAsync: true
        );
        return Task.FromResult<Stream?>(stream);
    }

    public Task DeleteAsync(string key, CancellationToken cancellationToken = default)
    {
        File.Delete(FullPath(key));
        return Task.CompletedTask;
    }

    /// <summary>Đường dẫn tuyệt đối của khoá hợp lệ; khoá sai định dạng hoặc thoát khỏi thư mục gốc → exception.</summary>
    private string FullPath(string key)
    {
        if (key is null || !KeyRegex().IsMatch(key))
        {
            throw new ArgumentException("Khoá file không hợp lệ.", nameof(key));
        }

        var path = Path.GetFullPath(Path.Combine(_root, key));
        var rootWithSeparator = Path.EndsInDirectorySeparator(_root)
            ? _root
            : _root + Path.DirectorySeparatorChar;
        if (!path.StartsWith(rootWithSeparator, StringComparison.Ordinal))
        {
            throw new ArgumentException("Khoá file không hợp lệ.", nameof(key));
        }

        return path;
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
