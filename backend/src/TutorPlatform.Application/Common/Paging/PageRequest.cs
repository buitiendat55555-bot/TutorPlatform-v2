namespace TutorPlatform.Application.Common.Paging;

/// <summary>Tham số phân trang đã chuẩn hoá: <c>Page</c> ≥ 1, <c>PageSize</c> trong 1..<see cref="MaxPageSize"/>.</summary>
public sealed record PageRequest
{
    public const int DefaultPageSize = 20;
    public const int MaxPageSize = 100;

    public PageRequest(int page = 1, int pageSize = DefaultPageSize)
    {
        Page = Math.Max(1, page);
        PageSize = Math.Clamp(pageSize, 1, MaxPageSize);
    }

    public int Page { get; }

    public int PageSize { get; }

    /// <summary>Số bản ghi bỏ qua; kẹp ở <see cref="int.MaxValue"/> để không tràn số khi page quá lớn.</summary>
    public int Skip => (int)Math.Min((long)(Page - 1) * PageSize, int.MaxValue);
}
