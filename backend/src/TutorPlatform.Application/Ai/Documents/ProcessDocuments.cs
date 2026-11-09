using Mediator;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging;
using TutorPlatform.Application.Ai.Abstractions;
using TutorPlatform.Application.Ai.Rag;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Application.Notifications;
using TutorPlatform.Domain.Ai;
using TutorPlatform.Domain.Notifications;

namespace TutorPlatform.Application.Ai.Documents;

/// <summary>
/// Việc nền: nhận tối đa <paramref name="BatchSize"/> tài liệu <c>Pending</c> (đến hạn) rồi xử lý — trích văn bản, chia đoạn,
/// embedding (tiền tố <c>search_document:</c>), ghi đoạn thay thế toàn bộ (idempotent) — và báo người tải. Trả số tài liệu đã
/// động tới. Máy chạy mô hình tắt ⇒ giữ <c>Pending</c>, thử lại sau (không tính lần lỗi); lỗi tạm ⇒ thử lại có lùi, quá
/// <see cref="LearningDocument.MaxAttempts"/> lần ⇒ <c>Failed</c>.
/// </summary>
public sealed record ProcessPendingDocumentsCommand(int BatchSize = 3) : ICommand<int>;

public sealed partial class ProcessPendingDocumentsCommandHandler(
    IAppDbContext db,
    IQueryExecutor executor,
    IDocumentClaimer queue,
    IFileStorage storage,
    IDocumentTextExtractor extractor,
    IEmbeddingGenerator<string, Embedding<float>> embeddings,
    IDocumentChunkStore chunkStore,
    IAiAvailability availability,
    INotificationService notifications,
    AiSettings settings,
    TimeProvider time,
    ILogger<ProcessPendingDocumentsCommandHandler> logger
) : ICommandHandler<ProcessPendingDocumentsCommand, int>
{
    public async ValueTask<int> Handle(
        ProcessPendingDocumentsCommand command,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(command);
        var snapshot = await availability.GetAsync(cancellationToken);
        if (!snapshot.EmbeddingsAvailable)
        {
            // Không nhận việc khi chưa thể embedding: tài liệu vẫn Pending, không bị tính lỗi.
            return 0;
        }

        var ids = await queue.ClaimAsync(
            command.BatchSize,
            time.GetUtcNow(),
            settings.Documents.StaleProcessingAfter,
            cancellationToken
        );
        foreach (var id in ids)
        {
            await ProcessOneAsync(id, cancellationToken);
        }

        return ids.Count;
    }

    private async Task ProcessOneAsync(Guid id, CancellationToken cancellationToken)
    {
        var document = await executor.FirstOrDefaultAsync(
            db.LearningDocuments.Where(d => d.Id == id && d.Status == DocumentStatus.Processing),
            cancellationToken
        );
        if (document is null)
        {
            return;
        }

        var now = time.GetUtcNow();
        try
        {
            var pages = await LoadPagesAsync(document, cancellationToken);
            if (pages.Failure != ExtractionFailure.None)
            {
                Fail(document, FailureCode(pages.Failure), now);
                await db.SaveChangesAsync(cancellationToken);
                return;
            }

            var chunks = TextChunker.Chunk(
                pages.Pages,
                settings.Rag.ChunkChars,
                settings.Rag.OverlapChars
            );
            if (chunks.Count == 0)
            {
                Fail(document, "ai.document_no_text", now);
                await db.SaveChangesAsync(cancellationToken);
                return;
            }

            var stored = await EmbedAsync(document.Title, chunks, cancellationToken);
            await chunkStore.ReplaceAsync(
                document.Id,
                document.OwnerId,
                document.BookingId,
                stored,
                now,
                cancellationToken
            );
            document.MarkReady(pages.PageCount, stored.Count, now);
            notifications.Notify(
                document.OwnerId,
                NotificationType.DocumentProcessed,
                new NotificationArgs
                {
                    DocumentId = document.Id,
                    DocumentTitle = document.Title,
                    BookingId = document.BookingId,
                }
            );
            await db.SaveChangesAsync(cancellationToken);
            ProcessingLog.Ready(logger, document.Id, stored.Count);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex) when (IsConnectionFailure(ex))
        {
            availability.ReportConnectionFailure();
            document.DeferUntilAiAvailable(now, settings.Documents.AiUnavailableDelay);
            await SaveBestEffortAsync(CancellationToken.None);
            ProcessingLog.Deferred(logger, document.Id, ex.GetType().Name);
        }
#pragma warning disable CA1031 // Lỗi không lường trước của một tài liệu không được chặn cả lô: đếm lần lỗi rồi thử lại/đánh dấu lỗi.
        catch (Exception ex)
#pragma warning restore CA1031
        {
            document.RegisterFailure(
                now,
                settings.Documents.RetryBaseDelay,
                "ai.document_processing_failed"
            );
            if (document.Status == DocumentStatus.Failed)
            {
                NotifyFailed(document);
            }

            await SaveBestEffortAsync(CancellationToken.None);
            ProcessingLog.Failed(logger, document.Id, ex.GetType().Name, document.Attempts);
        }
    }

    private async Task SaveBestEffortAsync(CancellationToken cancellationToken)
    {
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
#pragma warning disable CA1031 // Không lưu được trạng thái: tài liệu Processing quá cũ sẽ được nhận lại.
        catch (Exception ex)
#pragma warning restore CA1031
        {
            ProcessingLog.StateNotSaved(logger, ex.GetType().Name);
        }
    }

    private async Task<ExtractionResult> LoadPagesAsync(
        LearningDocument document,
        CancellationToken cancellationToken
    )
    {
        if (document.Kind == DocumentKind.Note)
        {
            var text = DocumentText.Normalize(document.NoteText);
            return text.Length == 0
                ? ExtractionResult.Fail(ExtractionFailure.NoText)
                : new ExtractionResult(
                    [new ExtractedPage(null, null, text)],
                    1,
                    ExtractionFailure.None
                );
        }

        var stream = await storage.OpenReadAsync(document.StorageKey!, cancellationToken);
        if (stream is null)
        {
            return ExtractionResult.Fail(ExtractionFailure.Unreadable);
        }

        await using (stream)
        {
            return await extractor.ExtractAsync(
                stream,
                document.Kind,
                new ExtractionLimits(settings.Documents.MaxPages, settings.Documents.MaxChars),
                cancellationToken
            );
        }
    }

    private async Task<IReadOnlyList<ChunkToStore>> EmbedAsync(
        string title,
        IReadOnlyList<TextChunk> chunks,
        CancellationToken cancellationToken
    )
    {
        var result = new List<ChunkToStore>(chunks.Count);
        var batchSize = Math.Max(1, settings.Documents.EmbedBatchSize);
        for (var offset = 0; offset < chunks.Count; offset += batchSize)
        {
            var batch = chunks.Skip(offset).Take(batchSize).ToList();
            var generated = await embeddings.GenerateAsync(
                batch.Select(c => EmbeddingPrefixes.ForDocument(title, c.Text)).ToList(),
                cancellationToken: cancellationToken
            );
            if (generated.Count != batch.Count)
            {
                throw new InvalidOperationException("Số embedding trả về không khớp số đoạn.");
            }

            for (var i = 0; i < batch.Count; i++)
            {
                var vector = Normalize(generated[i].Vector.ToArray());
                if (vector.Length != settings.EmbeddingDimensions)
                {
                    throw new InvalidOperationException(
                        "Số chiều embedding không khớp cấu hình AI:EmbeddingDimensions."
                    );
                }

                result.Add(
                    new ChunkToStore(
                        batch[i],
                        InjectionHeuristics.IsSuspicious(batch[i].Text),
                        vector
                    )
                );
            }
        }

        return result;
    }

    /// <summary>Chuẩn hoá L2 (cosine không đổi, nhưng vector đơn vị ổn định hơn khi so sánh/đổi toán tử).</summary>
    private static float[] Normalize(float[] vector)
    {
        double sum = 0;
        foreach (var v in vector)
        {
            sum += (double)v * v;
        }

        if (sum <= 0)
        {
            return vector;
        }

        var norm = (float)Math.Sqrt(sum);
        for (var i = 0; i < vector.Length; i++)
        {
            vector[i] /= norm;
        }

        return vector;
    }

    private void Fail(LearningDocument document, string code, DateTimeOffset now)
    {
        document.MarkFailed(code, now);
        NotifyFailed(document);
    }

    private void NotifyFailed(LearningDocument document) =>
        notifications.Notify(
            document.OwnerId,
            NotificationType.DocumentFailed,
            new NotificationArgs
            {
                DocumentId = document.Id,
                DocumentTitle = document.Title,
                BookingId = document.BookingId,
            }
        );

    private static string FailureCode(ExtractionFailure failure) =>
        failure switch
        {
            ExtractionFailure.NoText => "ai.document_no_text",
            ExtractionFailure.TooManyPages => "ai.document_too_many_pages",
            ExtractionFailure.TooLong => "ai.document_too_long",
            _ => "ai.document_unreadable",
        };

    private static bool IsConnectionFailure(Exception ex)
    {
        for (var e = ex; e is not null; e = e.InnerException)
        {
            if (
                e
                is HttpRequestException
                    or System.Net.Sockets.SocketException
                    or IOException
                    or TimeoutException
                    or TaskCanceledException
            )
            {
                return true;
            }
        }

        return false;
    }

    private static partial class ProcessingLog
    {
        [LoggerMessage(
            Level = LogLevel.Information,
            Message = "Tài liệu {DocumentId} sẵn sàng với {ChunkCount} đoạn"
        )]
        public static partial void Ready(ILogger logger, Guid documentId, int chunkCount);

        [LoggerMessage(
            Level = LogLevel.Warning,
            Message = "Tài liệu {DocumentId} hoãn vì máy chạy mô hình không tới được ({ExceptionType})"
        )]
        public static partial void Deferred(ILogger logger, Guid documentId, string exceptionType);

        [LoggerMessage(
            Level = LogLevel.Warning,
            Message = "Tài liệu {DocumentId} xử lý lỗi ({ExceptionType}), lần lỗi {Attempts}"
        )]
        public static partial void Failed(
            ILogger logger,
            Guid documentId,
            string exceptionType,
            int attempts
        );

        [LoggerMessage(
            Level = LogLevel.Error,
            Message = "Không lưu được trạng thái tài liệu ({ExceptionType})"
        )]
        public static partial void StateNotSaved(ILogger logger, string exceptionType);
    }
}
