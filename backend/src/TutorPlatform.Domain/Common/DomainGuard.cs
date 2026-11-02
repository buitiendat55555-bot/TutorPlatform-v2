using System.Text.RegularExpressions;

namespace TutorPlatform.Domain.Common;

/// <summary>Các kiểm tra bất biến dùng chung; vi phạm ném <see cref="DomainException"/>.</summary>
internal static partial class DomainGuard
{
    public static void NotEmpty(Guid value, string code, string message)
    {
        if (value == Guid.Empty)
        {
            throw new DomainException(code, message);
        }
    }

    /// <summary>Cắt khoảng trắng, bắt buộc có nội dung và không vượt <paramref name="maxLength"/>.</summary>
    public static string RequiredText(string? value, int maxLength, string code, string message)
    {
        var trimmed = value?.Trim();
        if (string.IsNullOrEmpty(trimmed) || trimmed.Length > maxLength)
        {
            throw new DomainException(code, message);
        }

        return trimmed;
    }

    /// <summary>Cắt khoảng trắng; rỗng thành <c>null</c>; không vượt <paramref name="maxLength"/>.</summary>
    public static string? OptionalText(string? value, int maxLength, string code, string message)
    {
        var trimmed = value?.Trim();
        if (string.IsNullOrEmpty(trimmed))
        {
            return null;
        }

        if (trimmed.Length > maxLength)
        {
            throw new DomainException(code, message);
        }

        return trimmed;
    }

    /// <summary>Slug: chữ thường không dấu, số, nối bằng một dấu gạch ngang (vd. <c>tieng-anh</c>).</summary>
    public static string Slug(string? value, int maxLength, string code, string message)
    {
        if (value is null || value.Length > maxLength || !SlugRegex().IsMatch(value))
        {
            throw new DomainException(code, message);
        }

        return value;
    }

    [GeneratedRegex("^[a-z0-9]+(?:-[a-z0-9]+)*$", RegexOptions.CultureInvariant)]
    private static partial Regex SlugRegex();
}
