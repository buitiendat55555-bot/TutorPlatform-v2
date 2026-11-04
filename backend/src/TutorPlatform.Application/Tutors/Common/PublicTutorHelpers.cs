using TutorPlatform.Application.Common.Abstractions;

namespace TutorPlatform.Application.Tutors.Common;

/// <summary>Rút gọn phần giới thiệu cho thẻ kết quả tìm kiếm.</summary>
public static class TutorBio
{
    /// <summary>Độ dài tối đa (ký tự, chưa tính dấu "…") của giới thiệu rút gọn.</summary>
    public const int SummaryLength = 200;

    /// <summary>
    /// Giữ nguyên nếu ≤ <see cref="SummaryLength"/>; dài hơn thì cắt ở khoảng trắng gần nhất (không cắt đôi từ khi
    /// được) và thêm "…".
    /// </summary>
    public static string? Summarize(string? bio)
    {
        if (string.IsNullOrWhiteSpace(bio))
        {
            return null;
        }

        var text = bio.Trim();
        if (text.Length <= SummaryLength)
        {
            return text;
        }

        var cut = text[..SummaryLength];
        var lastSpace = cut.LastIndexOf(' ');
        if (lastSpace >= SummaryLength / 2)
        {
            cut = cut[..lastSpace];
        }

        return cut.TrimEnd() + "…";
    }
}

/// <summary>
/// Che bớt họ tên người đánh giá trên trang công khai: giữ nguyên họ (từ đầu), các từ sau chỉ còn chữ cái đầu kèm dấu
/// chấm — "Nguyễn Văn An" → "Nguyễn V. A.", "Trần Bình" → "Trần B.", "An" → "A.".
/// </summary>
public static class DisplayName
{
    public static string Abbreviate(string? fullName)
    {
        var words = (fullName ?? string.Empty).Split(
            (char[]?)null,
            StringSplitOptions.RemoveEmptyEntries
        );
        if (words.Length == 0)
        {
            return string.Empty;
        }

        if (words.Length == 1)
        {
            return Initial(words[0]);
        }

        return string.Join(' ', [words[0], .. words.Skip(1).Select(Initial)]);
    }

    private static string Initial(string word)
    {
        // Ký tự đầu có thể là cặp surrogate hoặc tổ hợp dấu — lấy trọn "phần tử văn bản" đầu tiên.
        var first = System.Globalization.StringInfo.GetNextTextElementLength(word);
        return word[..first].ToUpperInvariant() + ".";
    }
}

/// <summary>Đọc môn/cấp của nhiều hồ sơ trong một truy vấn (tránh N+1), kèm tên để hiển thị.</summary>
internal static class TutorSubjectLookup
{
    public static async Task<Dictionary<Guid, IReadOnlyList<TutorSubjectDto>>> LoadAsync(
        IAppDbContext db,
        IQueryExecutor executor,
        IReadOnlyCollection<Guid> tutorProfileIds,
        CancellationToken cancellationToken
    )
    {
        if (tutorProfileIds.Count == 0)
        {
            return [];
        }

        var ids = tutorProfileIds.ToList();
        var rows = await executor.ToListAsync(
            from ts in db.TutorSubjects
            where ids.Contains(ts.TutorProfileId)
            join s in db.Subjects on ts.SubjectId equals s.Id
            join g in db.GradeLevels on ts.GradeLevelId equals g.Id
            select new
            {
                ts.TutorProfileId,
                s.Id,
                s.Name,
                GradeId = g.Id,
                GradeName = g.Name,
                g.SortOrder,
            },
            cancellationToken
        );

        // Cùng thứ tự như hồ sơ của gia sư/admin: tên môn (ordinal), rồi thứ tự cấp học.
        return rows.GroupBy(r => r.TutorProfileId)
            .ToDictionary(
                g => g.Key,
                g =>
                    (IReadOnlyList<TutorSubjectDto>)
                        g.OrderBy(r => r.Name, StringComparer.Ordinal)
                            .ThenBy(r => r.SortOrder)
                            .Select(r => new TutorSubjectDto(r.Id, r.Name, r.GradeId, r.GradeName))
                            .ToList()
            );
    }
}
