using TutorPlatform.Application.Ai.Chat;

namespace TutorPlatform.Application.Ai.Safety;

/// <summary>
/// Lọc đầu ra theo luồng: giữ lại 40 ký tự cuối chưa gửi (để cụm bị chặn bị cắt ngang giữa hai đoạn vẫn bị phát hiện) và
/// quét danh sách chặn trên cửa sổ trượt 200 ký tự. Bị chặn thì <see cref="TryAppend"/> trả <c>false</c> (dừng sinh).
/// </summary>
public sealed class AiOutputGuard(Blocklist blocklist, string replacement) : IOutputFilter
{
    public const int HoldBack = 40;
    public const int WindowChars = 200;

    private string _held = string.Empty;
    private string _window = string.Empty;

    public string Replacement => replacement;

    public bool TryAppend(string text, out string safeText)
    {
        ArgumentNullException.ThrowIfNull(text);
        safeText = string.Empty;
        var window = _window + text;
        _window = window.Length > WindowChars ? window[^WindowChars..] : window;
        if (blocklist.Contains(_window))
        {
            _held = string.Empty;
            return false;
        }

        _held += text;
        if (_held.Length > HoldBack)
        {
            var cut = _held.Length - HoldBack;
            // Không cắt giữa cặp thay thế (surrogate).
            if (cut > 0 && char.IsHighSurrogate(_held[cut - 1]))
            {
                cut--;
            }

            safeText = _held[..cut];
            _held = _held[cut..];
        }

        return true;
    }

    public string Flush(out bool blocked)
    {
        blocked = false;
        var rest = _held;
        _held = string.Empty;
        return rest;
    }
}
