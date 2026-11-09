using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.Extensions.Options;
using TutorPlatform.Application.Ai;
using TutorPlatform.Application.Ai.Chat;

namespace TutorPlatform.Api.Infrastructure;

/// <summary>
/// Ghi luồng trả lời của trợ giảng thành Server-Sent Events (<c>text/event-stream</c>) — hợp đồng ở <c>docs/ai-contract.md</c>.
/// Tự viết thay vì <c>TypedResults.ServerSentEvents</c> để chèn được comment <c>: ping</c> mỗi 15 giây khi chờ token đầu (giữ
/// kết nối qua proxy Render/Cloudflare) và để nhả quyền sinh chắc chắn khi response kết thúc. Client ngắt kết nối ⇒
/// <c>RequestAborted</c> ⇒ huỷ yêu cầu tới Ollama.
/// </summary>
public sealed class AssistantSseResult(AssistantReply stream) : IResult
{
    public static readonly TimeSpan PingInterval = TimeSpan.FromSeconds(15);

    public async Task ExecuteAsync(HttpContext httpContext)
    {
        ArgumentNullException.ThrowIfNull(httpContext);
        // Nhả quyền sinh kể cả khi ghi lỗi giữa chừng (Dispose idempotent).
        httpContext.Response.RegisterForDispose(stream);

        var response = httpContext.Response;
        response.StatusCode = StatusCodes.Status200OK;
        response.ContentType = "text/event-stream; charset=utf-8";
        response.Headers.CacheControl = "no-cache, no-store";
        response.Headers["X-Accel-Buffering"] = "no";
        var json = httpContext
            .RequestServices.GetRequiredService<IOptions<JsonOptions>>()
            .Value.SerializerOptions;
        var abort = httpContext.RequestAborted;
        var id = 0;

        // Token riêng cho generator: huỷ khi client ngắt HOẶC khi ghi sự kiện lỗi (vỡ ống) — để Ollama dừng sinh ngay.
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(abort);
        // Nhả quyền sinh ngay khi phát hiện huỷ (trước khi lưu tin dở) để "Dừng rồi hỏi lại" không bị 409. Vẫn an toàn:
        // token này cũng là token của yêu cầu HTTP tới Ollama, nên kết nối bị đóng và model dừng sinh cùng lúc.
        using var releaseOnStop = stop.Token.Register(stream.Dispose);
        IAsyncEnumerator<AiStreamEvent>? events = null;
        Task<bool>? next = null;
        CancellationTokenSource? ping = null;

        try
        {
            await response.StartAsync(abort);
            events = stream.ReadAsync(stop.Token).GetAsyncEnumerator(stop.Token);
            next = events.MoveNextAsync().AsTask();
            ping = new CancellationTokenSource();
            var delay = Task.Delay(PingInterval, ping.Token);
            while (true)
            {
                var finished = await Task.WhenAny(next, delay);
                if (finished != next)
                {
                    await WriteAsync(response, ": ping\n\n", abort);
                }
                else
                {
                    if (!await next)
                    {
                        break;
                    }

                    await WriteAsync(response, Format(events.Current, ++id, json), abort);
                    next = events.MoveNextAsync().AsTask();
                }

                // Mỗi lần ghi (sự kiện hay ping) đặt lại đồng hồ ping; huỷ hẹn giờ cũ để không tồn đọng.
                await ping.CancelAsync();
                ping.Dispose();
                ping = new CancellationTokenSource();
                delay = Task.Delay(PingInterval, ping.Token);
            }
        }
        catch (OperationCanceledException) when (abort.IsCancellationRequested)
        {
            // Client ngắt: bình thường, generator tự lưu phần dở (Cancelled).
        }
        catch (IOException)
        {
            // Vỡ ống khi ghi (client đã đi): coi như huỷ, không còn ai để báo lỗi.
        }
        catch (Exception) when (!abort.IsCancellationRequested && response.HasStarted)
        {
            // Lỗi bất ngờ giữa luồng: header đã gửi nên không đổi được mã trạng thái — báo bằng sự kiện error.
            try
            {
                await WriteAsync(
                    response,
                    Format(new AiErrorEvent("ai.internal"), ++id, json),
                    CancellationToken.None
                );
            }
            catch (IOException) { }
        }
        finally
        {
            if (ping is not null)
            {
                await ping.CancelAsync();
                ping.Dispose();
            }

            // Dừng generator rồi mới Dispose: một MoveNextAsync đang chạy mà bị DisposeAsync là lỗi (và để lại luồng sinh mồ côi).
            await stop.CancelAsync();
            if (next is not null)
            {
                try
                {
                    await next;
                }
                catch (Exception)
                {
                    // Đã xử lý ở generator (đổi trạng thái); ở đây chỉ chờ nó dừng.
                }
            }

            if (events is not null)
            {
                await events.DisposeAsync();
            }
        }
    }

    /// <summary>Định dạng một sự kiện SSE: <c>id</c>, <c>event</c>, <c>data</c> (JSON một dòng) + dòng trống.</summary>
    public static string Format(AiStreamEvent item, int id, JsonSerializerOptions options)
    {
        ArgumentNullException.ThrowIfNull(item);
        var data = JsonSerializer.Serialize(item, item.GetType(), options);
        return new StringBuilder()
            .Append("id: ")
            .Append(id)
            .Append('\n')
            .Append("event: ")
            .Append(item.Name)
            .Append('\n')
            .Append("data: ")
            .Append(data)
            .Append("\n\n")
            .ToString();
    }

    private static async Task WriteAsync(HttpResponse response, string text, CancellationToken ct)
    {
        await response.WriteAsync(text, Encoding.UTF8, ct);
        await response.Body.FlushAsync(ct);
    }
}
