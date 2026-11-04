using System.Text.Json;

namespace TutorPlatform.Application.Common.Results;

/// <summary>
/// Chuẩn hoá đường dẫn trường (tên property C# của FluentValidation/Identity) thành camelCase như body JSON:
/// <c>Email</c> → <c>email</c>, <c>Items[0].ProductName</c> → <c>items[0].productName</c>.
/// </summary>
internal static class FieldPath
{
    public static string ToCamelCase(string path)
    {
        if (string.IsNullOrEmpty(path))
        {
            return path;
        }

        var segments = path.Split('.');
        for (var i = 0; i < segments.Length; i++)
        {
            var segment = segments[i];
            var indexer = segment.IndexOf('[', StringComparison.Ordinal);
            var name = indexer < 0 ? segment : segment[..indexer];
            var rest = indexer < 0 ? string.Empty : segment[indexer..];
            segments[i] = JsonNamingPolicy.CamelCase.ConvertName(name) + rest;
        }

        return string.Join('.', segments);
    }
}
