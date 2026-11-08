using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Application.Common.Paging;

namespace TutorPlatform.UnitTests.Application.Common;

public class PagedResultTests
{
    [Theory]
    [InlineData(0, 20, 0)]
    [InlineData(1, 20, 1)]
    [InlineData(20, 20, 1)]
    [InlineData(21, 20, 2)]
    [InlineData(101, 10, 11)]
    public void TotalPages_IsCeilingOfTotalCountOverPageSize(int total, int pageSize, int expected)
    {
        var paged = new PagedResult<int>([], 1, pageSize, total);

        paged.TotalPages.ShouldBe(expected);
    }

    [Theory]
    [InlineData(int.MaxValue, 1, int.MaxValue)]
    [InlineData(int.MaxValue, 100, 21_474_837)]
    [InlineData(int.MaxValue, int.MaxValue, 1)]
    [InlineData(5, 0, 0)]
    public void TotalPages_LargeOrZeroInputs_DoesNotOverflowOrThrow(
        int total,
        int pageSize,
        int expected
    )
    {
        var paged = new PagedResult<int>([], 1, pageSize, total);

        paged.TotalPages.ShouldBe(expected);
    }

    [Theory]
    [InlineData(int.MinValue, int.MinValue, 1, 1)]
    [InlineData(int.MaxValue, int.MaxValue, int.MaxValue, PageRequest.MaxPageSize)]
    public void PageRequest_ExtremeValues_AreClamped(
        int page,
        int pageSize,
        int expectedPage,
        int expectedSize
    )
    {
        var request = new PageRequest(page, pageSize);

        request.Page.ShouldBe(expectedPage);
        request.PageSize.ShouldBe(expectedSize);
        request.Skip.ShouldBeGreaterThanOrEqualTo(0);
    }

    [Theory]
    [InlineData(1, 20, 1, 20)]
    [InlineData(0, 20, 1, 20)]
    [InlineData(-5, 20, 1, 20)]
    [InlineData(3, 0, 3, 1)]
    [InlineData(3, -1, 3, 1)]
    [InlineData(2, 500, 2, PageRequest.MaxPageSize)]
    public void PageRequest_ClampsValues(int page, int pageSize, int expectedPage, int expectedSize)
    {
        var request = new PageRequest(page, pageSize);

        request.Page.ShouldBe(expectedPage);
        request.PageSize.ShouldBe(expectedSize);
    }

    [Fact]
    public void PageRequest_Defaults()
    {
        var request = new PageRequest();

        request.Page.ShouldBe(1);
        request.PageSize.ShouldBe(PageRequest.DefaultPageSize);
        request.Skip.ShouldBe(0);
    }

    [Fact]
    public void PageRequest_Skip_DoesNotOverflow()
    {
        new PageRequest(3, 10).Skip.ShouldBe(20);
        new PageRequest(int.MaxValue, 100).Skip.ShouldBe(int.MaxValue);
    }

    [Fact]
    public async Task ToPagedResultAsync_CountsAndSlices()
    {
        var source = Enumerable.Range(1, 45).AsQueryable();

        var paged = await source.ToPagedResultAsync(
            new PageRequest(3, 20),
            new InMemoryQueryExecutor(),
            TestContext.Current.CancellationToken
        );

        paged.TotalCount.ShouldBe(45);
        paged.TotalPages.ShouldBe(3);
        paged.Page.ShouldBe(3);
        paged.PageSize.ShouldBe(20);
        paged.Items.ShouldBe([41, 42, 43, 44, 45]);
    }

    private sealed class InMemoryQueryExecutor : IQueryExecutor
    {
        public Task<List<T>> ToListAsync<T>(
            IQueryable<T> query,
            CancellationToken cancellationToken = default
        ) => Task.FromResult(query.ToList());

        public Task<int> CountAsync<T>(
            IQueryable<T> query,
            CancellationToken cancellationToken = default
        ) => Task.FromResult(query.Count());

        public Task<T?> FirstOrDefaultAsync<T>(
            IQueryable<T> query,
            CancellationToken cancellationToken = default
        ) => Task.FromResult(query.FirstOrDefault());

        public Task<bool> AnyAsync<T>(
            IQueryable<T> query,
            CancellationToken cancellationToken = default
        ) => Task.FromResult(query.Any());

        public Task<long> SumAsync(
            IQueryable<long> query,
            CancellationToken cancellationToken = default
        ) => Task.FromResult(query.Sum());
    }
}
