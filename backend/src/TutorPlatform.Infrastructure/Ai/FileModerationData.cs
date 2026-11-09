using Microsoft.Extensions.Options;
using TutorPlatform.Application.Ai.Safety;

namespace TutorPlatform.Infrastructure.Ai;

/// <summary>
/// Nạp danh sách kiểm duyệt từ <c>ai/moderation</c> (<c>blocklist-vi.txt</c>, <c>selfharm-vi.txt</c>; mỗi dòng một cụm, dòng
/// bắt đầu bằng <c>#</c> là ghi chú). Thiếu file ⇒ ném lỗi (app dừng khi khởi động, xem <see cref="AiStartupCheck"/>).
/// </summary>
public sealed class FileModerationData : IModerationData
{
    public const string BlocklistFile = "blocklist-vi.txt";
    public const string SelfHarmFile = "selfharm-vi.txt";

    public FileModerationData(IOptions<AiOptions> options)
    {
        ArgumentNullException.ThrowIfNull(options);
        var directory = AiPaths.Resolve(options.Value.ModerationPath);
        Blocked = Load(directory, BlocklistFile);
        SelfHarm = Load(directory, SelfHarmFile);
    }

    public Blocklist Blocked { get; }

    public Blocklist SelfHarm { get; }

    private static Blocklist Load(string directory, string fileName)
    {
        var path = Path.Combine(directory, fileName);
        if (!File.Exists(path))
        {
            throw new FileNotFoundException($"Thiếu file kiểm duyệt '{path}'.", path);
        }

        var list = new Blocklist(File.ReadAllLines(path));
        if (list.Count == 0)
        {
            throw new InvalidOperationException($"File kiểm duyệt '{path}' rỗng.");
        }

        return list;
    }
}
