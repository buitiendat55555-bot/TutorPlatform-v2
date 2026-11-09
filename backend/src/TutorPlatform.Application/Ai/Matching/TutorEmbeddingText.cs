using System.Security.Cryptography;
using System.Text;
using TutorPlatform.Domain.Tutors;

namespace TutorPlatform.Application.Ai.Matching;

/// <summary>Dữ liệu CÔNG KHAI của hồ sơ gia sư dùng làm văn bản nguồn cho embedding (không email, số điện thoại, họ tên).</summary>
public sealed record TutorEmbeddingSource(
    string? Bio,
    int YearsOfExperience,
    TeachingMode TeachingMode,
    string? Area,
    IReadOnlyList<(string Subject, string Grade)> Subjects
);

/// <summary>
/// Dựng văn bản nguồn của hồ sơ để embedding (A15) và băm SHA-256 của nó: văn bản không đổi thì không embed lại. Chỉ dùng
/// giới thiệu, môn + cấp, hình thức, khu vực, kinh nghiệm — những gì trang hồ sơ công khai đã hiển thị.
/// </summary>
public static class TutorEmbeddingText
{
    /// <summary>Giới hạn phần giới thiệu đưa vào embedding (ký tự).</summary>
    public const int MaxBioChars = 1800;

    public static string Build(TutorEmbeddingSource source)
    {
        ArgumentNullException.ThrowIfNull(source);
        var sb = new StringBuilder();
        var subjects = source
            .Subjects.OrderBy(s => s.Subject, StringComparer.Ordinal)
            .ThenBy(s => s.Grade, StringComparer.Ordinal)
            .Select(s => $"{s.Subject} {s.Grade}")
            .ToList();
        if (subjects.Count > 0)
        {
            sb.Append("Gia sư dạy: ").Append(string.Join("; ", subjects)).Append(".\n");
        }

        sb.Append("Hình thức dạy: ")
            .Append(
                source.TeachingMode switch
                {
                    TeachingMode.Online => "trực tuyến (online)",
                    TeachingMode.Offline => "trực tiếp tại nhà (offline)",
                    _ => "cả trực tuyến (online) và trực tiếp (offline)",
                }
            )
            .Append(".\n");
        if (!string.IsNullOrWhiteSpace(source.Area))
        {
            sb.Append("Khu vực: ").Append(source.Area.Trim()).Append(".\n");
        }

        if (source.YearsOfExperience > 0)
        {
            sb.Append("Kinh nghiệm: ").Append(source.YearsOfExperience).Append(" năm.\n");
        }

        if (!string.IsNullOrWhiteSpace(source.Bio))
        {
            // Giới thiệu do gia sư tự viết có thể chứa email/số điện thoại: che trước khi vào văn bản gửi model.
            var bio = Safety.PiiMasker.Mask(source.Bio.Trim());
            sb.Append("Giới thiệu: ")
                .Append(bio.Length <= MaxBioChars ? bio : bio[..MaxBioChars]);
        }

        return sb.ToString().TrimEnd();
    }

    /// <summary>SHA-256 (hex thường, 64 ký tự) của văn bản nguồn.</summary>
    public static string Hash(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(text)));
    }
}
