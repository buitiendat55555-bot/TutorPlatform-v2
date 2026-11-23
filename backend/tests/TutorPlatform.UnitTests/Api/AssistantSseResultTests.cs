using System.Runtime.CompilerServices;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using TutorPlatform.Api.Infrastructure;
using TutorPlatform.Application.Ai;
using TutorPlatform.Application.Ai.Abstractions;
using TutorPlatform.Application.Ai.Chat;
using TutorPlatform.Domain.Ai;

namespace TutorPlatform.UnitTests.Api;

/// <summary>Ghi SSE: nhả quyền sinh ngay khi client ngắt (C2), không rò luồng khi vỡ ống (C1, T5), Dispose không đua với MoveNext.</summary>
public class AssistantSseResultTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private sealed class Probe : IAiLease
    {
        public int Disposed;

        public void Dispose() => Interlocked.Increment(ref Disposed);
    }

    private sealed class ThrowingStream : MemoryStream
    {
        public override ValueTask WriteAsync(
            ReadOnlyMemory<byte> buffer,
            CancellationToken cancellationToken = default
        ) => buffer.Length == 0 ? ValueTask.CompletedTask : throw new IOException("broken pipe");

        public override Task FlushAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }

    private static DefaultHttpContext NewContext(Stream body, CancellationToken aborted)
    {
        var services = new ServiceCollection()
            .AddSingleton<IOptions<JsonOptions>>(Options.Create(new JsonOptions()))
            .BuildServiceProvider();
        var ctx = new DefaultHttpContext { RequestServices = services, RequestAborted = aborted };
        ctx.Response.Body = body;
        return ctx;
    }

    private static AiMetaEvent Meta() => new(null, null, null, AiMode.Hint, "p@1", "fake", false);

    private sealed class FlushRecordingStream : MemoryStream
    {
        public int Flushes;

        public override Task FlushAsync(CancellationToken cancellationToken)
        {
            Interlocked.Increment(ref Flushes);
            return Task.CompletedTask;
        }
    }

    [Fact]
    public async Task FirstDelta_IsWrittenAndFlushed_BeforeTheModelProducesTheNextToken()
    {
        // Không đệm ở lớp SSE (ADR 0020): delta đầu tới client ngay khi sinh ra, không đợi các delta sau hay lúc kết thúc.
        var body = new FlushRecordingStream();
        var release = new TaskCompletionSource();
        using var abort = new CancellationTokenSource();

        async IAsyncEnumerable<AiStreamEvent> Source([EnumeratorCancellation] CancellationToken ct)
        {
            yield return Meta();
            yield return new AiDeltaEvent("xin");
            await release.Task.WaitAsync(ct);
            yield return new AiDeltaEvent(" chào");
        }

        var run = new AssistantSseResult(new AssistantReply(Source, new Probe())).ExecuteAsync(
            NewContext(body, abort.Token)
        );

        var deadline = DateTime.UtcNow.AddSeconds(5);
        while (!Text(body).Contains("\"xin\"", StringComparison.Ordinal) || body.Flushes < 2)
        {
            DateTime.UtcNow.ShouldBeLessThan(deadline);
            await Task.Delay(10, Ct);
        }

        run.IsCompleted.ShouldBeFalse();
        release.SetResult();
        await abort.CancelAsync();
        await run.WaitAsync(TimeSpan.FromSeconds(5), Ct);

        static string Text(MemoryStream s)
        {
            lock (s)
            {
                return System.Text.Encoding.UTF8.GetString(s.ToArray());
            }
        }
    }

    [Fact]
    public async Task ClientAbort_ReleasesLease_BeforeStreamFinallyPersists_AndNoRaceOnDispose()
    {
        var lease = new Probe();
        var leaseDisposedWhenFinallyRan = -1;
        var pendingMoveNext = new TaskCompletionSource();
        using var abort = new CancellationTokenSource();

        async IAsyncEnumerable<AiStreamEvent> Source([EnumeratorCancellation] CancellationToken ct)
        {
            try
            {
                yield return Meta();
                pendingMoveNext.SetResult();
                // Mô phỏng đang chờ token từ Ollama khi client ngắt.
                await Task.Delay(Timeout.Infinite, ct);
                yield return new AiDeltaEvent("x");
            }
            finally
            {
                // Giống PersistAsync: chạy sau khi lease đã nhả.
                await Task.Delay(50, CancellationToken.None);
                leaseDisposedWhenFinallyRan = Volatile.Read(ref lease.Disposed);
            }
        }

        var reply = new AssistantReply(Source, lease);
        var ctx = NewContext(new MemoryStream(), abort.Token);
        var run = new AssistantSseResult(reply).ExecuteAsync(ctx);
        await pendingMoveNext.Task.WaitAsync(TimeSpan.FromSeconds(5), Ct);

        await abort.CancelAsync();
        await run.WaitAsync(TimeSpan.FromSeconds(5), Ct);

        leaseDisposedWhenFinallyRan.ShouldBeGreaterThan(0);
    }

    [Fact]
    public async Task BrokenPipeOnWrite_CancelsGenerator_ReleasesLease_AndDoesNotThrow()
    {
        var lease = new Probe();
        var sourceFinally = false;

        async IAsyncEnumerable<AiStreamEvent> Source([EnumeratorCancellation] CancellationToken ct)
        {
            try
            {
                yield return Meta();
                yield return new AiDeltaEvent("x");
            }
            finally
            {
                sourceFinally = true;
            }
        }

        var reply = new AssistantReply(Source, lease);
        // Client chưa "abort" theo RequestAborted nhưng ghi đã vỡ ống.
        var ctx = NewContext(new ThrowingStream(), CancellationToken.None);

        await new AssistantSseResult(reply).ExecuteAsync(ctx);

        sourceFinally.ShouldBeTrue();
        lease.Disposed.ShouldBeGreaterThan(0);
    }
}
