namespace TutorPlatform.Application.Common.Paging;

/// <summary>Một trang dữ liệu trả về cho client (<c>?page=&amp;pageSize=</c>).</summary>
public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount)
{
    public int TotalPages =>
        PageSize <= 0 ? 0 : (int)(((long)TotalCount + PageSize - 1) / PageSize);
}
