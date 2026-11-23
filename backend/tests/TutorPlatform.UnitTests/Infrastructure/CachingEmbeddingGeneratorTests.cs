using Microsoft.Extensions.AI;
using TutorPlatform.Infrastructure.Ai;

namespace TutorPlatform.UnitTests.Infrastructure;

/// <summary>Bộ nhớ đệm LRU embedding câu hỏi (ADR 0020): trúng đệm không gọi lại model, khoá theo model + văn bản.</summary>
public class CachingEmbeddingGeneratorTests
{
    private sealed class CountingGenerator : IEmbeddingGenerator<string, Embedding<float>>
    {
        public int Calls { get; private set; }

        public int Inputs { get; private set; }

        public EmbeddingGeneratorMetadata Metadata { get; } = new("test");

        public Task<GeneratedEmbeddings<Embedding<float>>> GenerateAsync(
            IEnumerable<string> values,
            EmbeddingGenerationOptions? options = null,
            CancellationToken cancellationToken = default
        )
        {
            Calls++;
            var list = values.ToList();
            Inputs += list.Count;
            return Task.FromResult(
                new GeneratedEmbeddings<Embedding<float>>(
                    list.Select(v => new Embedding<float>(new float[] { v.Length, 1f })).ToList()
                )
            );
        }

        public object? GetService(Type serviceType, object? serviceKey = null) => null;

        public void Dispose() { }
    }

    [Fact]
    public async Task SameQuestion_SecondCallIsServedFromCache()
    {
        var inner = new CountingGenerator();
        using var cache = new CachingEmbeddingGenerator(inner, "m", 8);

        var first = await cache.GenerateAsync(
            ["search_query: a"],
            null,
            TestContext.Current.CancellationToken
        );
        var second = await cache.GenerateAsync(
            ["search_query: a"],
            null,
            TestContext.Current.CancellationToken
        );

        inner.Calls.ShouldBe(1);
        cache.Hits.ShouldBe(1);
        second[0].Vector.ToArray().ShouldBe(first[0].Vector.ToArray());
    }

    [Fact]
    public async Task DifferentText_IsNotConfused()
    {
        var inner = new CountingGenerator();
        using var cache = new CachingEmbeddingGenerator(inner, "m", 8);

        var a = await cache.GenerateAsync(["abc"], null, TestContext.Current.CancellationToken);
        var b = await cache.GenerateAsync(["abcdef"], null, TestContext.Current.CancellationToken);

        inner.Calls.ShouldBe(2);
        a[0].Vector.ToArray().ShouldNotBe(b[0].Vector.ToArray());
    }

    [Fact]
    public async Task DifferentModel_UsesDifferentKey()
    {
        // Hai generator khác model có bộ đệm riêng; kiểm khoá bằng cách đổi modelId trên cùng inner.
        var inner = new CountingGenerator();
        using var one = new CachingEmbeddingGenerator(inner, "model-1", 8);
        using var two = new CachingEmbeddingGenerator(inner, "model-2", 8);

        await one.GenerateAsync(["x"], null, TestContext.Current.CancellationToken);
        await two.GenerateAsync(["x"], null, TestContext.Current.CancellationToken);

        inner.Calls.ShouldBe(2);
    }

    [Fact]
    public async Task Eviction_DropsLeastRecentlyUsed()
    {
        var inner = new CountingGenerator();
        using var cache = new CachingEmbeddingGenerator(inner, "m", 2);

        await cache.GenerateAsync(["a"], null, TestContext.Current.CancellationToken);
        await cache.GenerateAsync(["b"], null, TestContext.Current.CancellationToken);
        await cache.GenerateAsync(["a"], null, TestContext.Current.CancellationToken); // a gần đây nhất
        await cache.GenerateAsync(["c"], null, TestContext.Current.CancellationToken); // đẩy b ra
        cache.Count.ShouldBe(2);
        var before = inner.Calls;

        await cache.GenerateAsync(["a"], null, TestContext.Current.CancellationToken);
        inner.Calls.ShouldBe(before);
        await cache.GenerateAsync(["b"], null, TestContext.Current.CancellationToken);
        inner.Calls.ShouldBe(before + 1);
    }

    [Fact]
    public async Task Batch_GoesStraightToModel_AndIsNotCached()
    {
        var inner = new CountingGenerator();
        using var cache = new CachingEmbeddingGenerator(inner, "m", 8);

        await cache.GenerateAsync(["a", "b"], null, TestContext.Current.CancellationToken);
        await cache.GenerateAsync(["a", "b"], null, TestContext.Current.CancellationToken);

        inner.Calls.ShouldBe(2);
        cache.Count.ShouldBe(0);
    }

    [Fact]
    public async Task MutatingReturnedVector_DoesNotCorruptCache()
    {
        var inner = new CountingGenerator();
        using var cache = new CachingEmbeddingGenerator(inner, "m", 8);

        var first = await cache.GenerateAsync(["abc"], null, TestContext.Current.CancellationToken);
        var expected = first[0].Vector.ToArray();
        var hit = await cache.GenerateAsync(["abc"], null, TestContext.Current.CancellationToken);
        hit[0].Vector.ToArray()[0] = 999f;

        var again = await cache.GenerateAsync(["abc"], null, TestContext.Current.CancellationToken);
        again[0].Vector.ToArray().ShouldBe(expected);
    }

    [Fact]
    public async Task CapacityZero_DisablesCache()
    {
        var inner = new CountingGenerator();
        using var cache = new CachingEmbeddingGenerator(inner, "m", 0);

        await cache.GenerateAsync(["a"], null, TestContext.Current.CancellationToken);
        await cache.GenerateAsync(["a"], null, TestContext.Current.CancellationToken);

        inner.Calls.ShouldBe(2);
    }
}
