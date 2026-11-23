using Microsoft.Extensions.AI;
using TutorPlatform.Application.Ai.Abstractions;
using TutorPlatform.Application.Ai.Documents;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Application.Common.Results;
using TutorPlatform.Domain.Ai;

namespace TutorPlatform.Application.Ai.Rag;

/// <summary>
/// Truy xuất ngữ cảnh cho một câu hỏi. THỨ TỰ BẢO MẬT: (1) tính tập tài liệu được phép của người hỏi trong SQL
/// (<see cref="DocumentAccess.Readable"/>) giao với phạm vi hội thoại/tài liệu người dùng chọn; (2) embed câu hỏi
/// (<c>search_query:</c>); (3) chỉ tìm vector TRONG tập đó (<see cref="IRagRetriever"/>) — không bao giờ tìm toàn cục rồi lọc sau.
/// </summary>
public sealed class RagService(
    IQueryExecutor executor,
    DocumentAccess access,
    IEmbeddingGenerator<string, Embedding<float>> embeddings,
    IRagRetriever retriever,
    IAiAvailability availability,
    AiSettings settings
)
{
    /// <summary>Số tài liệu tối đa đưa vào một truy vấn.</summary>
    public const int MaxScopeDocuments = 500;

    /// <summary>
    /// Giữ các đoạn đầu (đã xếp theo độ liên quan) cho tới khi tổng ký tự chạm trần; luôn giữ ít nhất đoạn đầu. Prefill của model
    /// tỉ lệ với số token vào nên đây là đòn bẩy chính cho TTFT (ADR 0020). <paramref name="maxChars"/> &lt;= 0: không giới hạn.
    /// </summary>
    public static IReadOnlyList<RetrievedChunk> FitBudget(
        IReadOnlyList<RetrievedChunk> chunks,
        int maxChars
    )
    {
        ArgumentNullException.ThrowIfNull(chunks);
        if (maxChars <= 0 || chunks.Count <= 1)
        {
            return chunks;
        }

        var kept = new List<RetrievedChunk>(chunks.Count);
        var total = 0;
        foreach (var chunk in chunks)
        {
            if (kept.Count > 0 && total + chunk.Content.Length > maxChars)
            {
                break;
            }

            kept.Add(chunk);
            total += chunk.Content.Length;
        }

        return kept;
    }

    public async Task<Result<RagResult>> RetrieveAsync(
        Guid userId,
        AiConversation conversation,
        string question,
        IReadOnlyCollection<Guid>? documentIds,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(conversation);
        var readable = access.Readable(userId);
        var requested = documentIds?.Distinct().Take(MaxScopeDocuments).ToList();

        IQueryable<LearningDocument> scope;
        if (requested is { Count: > 0 })
        {
            // Tài liệu được chỉ định mà mình không đọc được ⇒ 404 (không tiết lộ có tồn tại hay không).
            var found = await executor.CountAsync(
                readable.Where(d => requested.Contains(d.Id)),
                cancellationToken
            );
            if (found != requested.Count)
            {
                return AiErrors.DocumentNotFound;
            }

            scope = readable.Where(d => requested.Contains(d.Id));
        }
        else if (conversation.BookingId is { } bookingId)
        {
            scope = readable.Where(d =>
                d.BookingId == bookingId || (d.BookingId == null && d.OwnerId == userId)
            );
        }
        else
        {
            // Hội thoại không gắn buổi học: chỉ tài liệu của chính mình. Tài liệu buổi học cần hội thoại gắn booking hoặc documentIds.
            scope = readable.Where(d => d.OwnerId == userId);
        }

        var allowed = await executor.ToListAsync(
            scope
                .Where(d => d.Status == DocumentStatus.Ready && d.ChunkCount > 0)
                .OrderByDescending(d => d.CreatedAt)
                .Select(d => d.Id)
                .Take(MaxScopeDocuments),
            cancellationToken
        );
        if (allowed.Count == 0)
        {
            return RagResult.None;
        }

        float[] vector;
        try
        {
            var generated = await embeddings.GenerateAsync(
                [EmbeddingPrefixes.ForQuery(question)],
                cancellationToken: cancellationToken
            );
            vector = generated[0].Vector.ToArray();
        }
        catch (Exception ex)
            when (ex
                    is HttpRequestException
                        or IOException
                        or TimeoutException
                        or TaskCanceledException
                && !cancellationToken.IsCancellationRequested
            )
        {
            availability.ReportConnectionFailure();
            return AiErrors.Unavailable;
        }

        if (vector.Length != settings.EmbeddingDimensions)
        {
            return AiErrors.Unavailable;
        }

        var chunks = await retriever.SearchAsync(
            allowed,
            vector,
            question,
            new RagSearchOptions(
                settings.Rag.Hybrid
                    ? Math.Max(settings.Rag.Candidates, settings.Rag.TopK)
                    : settings.Rag.TopK,
                settings.Rag.Candidates,
                settings.Rag.MaxDistance,
                settings.Rag.Hybrid
            ),
            cancellationToken
        );
        if (settings.Rag.Hybrid)
        {
            chunks = chunks
                .Where(c => LexicalGate.Overlaps(question, c.Content))
                .Take(settings.Rag.TopK)
                .ToList();
        }

        return new RagResult(true, FitBudget(chunks, settings.Rag.MaxContextChars));
    }
}
