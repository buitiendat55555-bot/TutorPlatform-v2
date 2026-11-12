using System.Globalization;

namespace TutorPlatform.Application.Ai;

/// <summary>Điền tham số vào mẫu thông điệp (resx) theo culture bất biến.</summary>
internal static class AiText
{
    public static string Format(string template, params object?[] args) =>
        string.Format(CultureInfo.InvariantCulture, template, args);
}
