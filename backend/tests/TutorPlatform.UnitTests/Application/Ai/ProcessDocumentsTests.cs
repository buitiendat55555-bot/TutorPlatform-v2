using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using TutorPlatform.Application.Ai;
using TutorPlatform.Application.Ai.Abstractions;
using TutorPlatform.Application.Ai.Documents;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Application.Notifications;
using TutorPlatform.Domain.Ai;

namespace TutorPlatform.UnitTests.Application.Ai;

/// <summary>Phân loại lỗi khi xử lý tài liệu nền (T1): chỉ lỗi ở bước embedding mới coi là Ollama sập.</summary>
public class ProcessDocumentsTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private readonly FakeTimeProvider _time = new();
    private readonly IAiAvailability _availability = Substitute.For<IAiAvailability>();
    private readonly IDocumentTextExtractor _extractor = Substitute.For<IDocumentTextExtractor>();
    private readonly IEmbeddingGenerator<string, Embedding<float>> _embeddings = Substitute.For<
        IEmbeddingGenerator<string, Embedding<float>>
    >();
    private readonly IFileStorage _storage = Substitute.For<IFileStorage>();
    private readonly LearningDocument _document;
    private readonly ProcessPendingDocumentsCommandHandler _handler;

    public ProcessDocumentsTests()
    {
        _document = LearningDocument.UploadFile(
            Guid.NewGuid(),
            null,
            DocumentKind.Pdf,
            "Tài liệu",
            "a.pdf",
            "application/pdf",
            10,
            new string('a', 64),
            "key",
            _time.GetUtcNow()
        );
        _document.BeginProcessing(_time.GetUtcNow());
        _availability
            .GetAsync(Arg.Any<CancellationToken>())
            .Returns(
                new AiAvailabilitySnapshot(
                    true,
                    true,
                    true,
                    true,
                    false,
                    "Fake",
                    "c",
                    "e",
                    _time.GetUtcNow()
                )
            );
        var db = Substitute.For<IAppDbContext>();
        var executor = Substitute.For<IQueryExecutor>();
        executor
            .FirstOrDefaultAsync(
                Arg.Any<IQueryable<LearningDocument>>(),
                Arg.Any<CancellationToken>()
            )
            .Returns(_document);
        var queue = Substitute.For<IDocumentClaimer>();
        queue
            .ClaimAsync(
                Arg.Any<int>(),
                Arg.Any<DateTimeOffset>(),
                Arg.Any<TimeSpan>(),
                Arg.Any<CancellationToken>()
            )
            .Returns([_document.Id]);
        _handler = new ProcessPendingDocumentsCommandHandler(
            db,
            executor,
            queue,
            _storage,
            _extractor,
            _embeddings,
            Substitute.For<IDocumentChunkStore>(),
            _availability,
            Substitute.For<INotificationService>(),
            new AiSettings(),
            _time,
            NullLogger<ProcessPendingDocumentsCommandHandler>.Instance
        );
    }

    [Fact]
    public async Task FileIoError_CountsAsDocumentFailure_NotOllamaDown()
    {
        _storage
            .OpenReadAsync("key", Arg.Any<CancellationToken>())
            .Returns<Task<Stream?>>(_ => throw new IOException("đĩa lỗi"));

        await _handler.Handle(new ProcessPendingDocumentsCommand(1), Ct);

        _availability.DidNotReceive().ReportConnectionFailure();
        _document.Attempts.ShouldBe(1);
        _document.Status.ShouldBe(DocumentStatus.Pending);
    }

    [Fact]
    public async Task ExtractorIoError_CountsAsDocumentFailure_NotOllamaDown()
    {
        _storage
            .OpenReadAsync("key", Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<Stream?>(new MemoryStream([1])));
        _extractor
            .ExtractAsync(
                Arg.Any<Stream>(),
                Arg.Any<DocumentKind>(),
                Arg.Any<ExtractionLimits>(),
                Arg.Any<CancellationToken>()
            )
            .Returns<Task<ExtractionResult>>(_ => throw new IOException("đọc lỗi"));

        await _handler.Handle(new ProcessPendingDocumentsCommand(1), Ct);

        _availability.DidNotReceive().ReportConnectionFailure();
        _document.Attempts.ShouldBe(1);
    }

    [Fact]
    public async Task EmbeddingConnectionError_DefersWithoutAttempt_AndReportsOllamaDown()
    {
        _storage
            .OpenReadAsync("key", Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<Stream?>(new MemoryStream([1])));
        _extractor
            .ExtractAsync(
                Arg.Any<Stream>(),
                Arg.Any<DocumentKind>(),
                Arg.Any<ExtractionLimits>(),
                Arg.Any<CancellationToken>()
            )
            .Returns(
                new ExtractionResult(
                    [
                        new ExtractedPage(
                            1,
                            null,
                            string.Join(
                                " ",
                                Enumerable.Repeat("Nội dung về đạo hàm của hàm số bậc hai.", 20)
                            )
                        ),
                    ],
                    1,
                    ExtractionFailure.None
                )
            );
        _embeddings
            .GenerateAsync(
                Arg.Any<IEnumerable<string>>(),
                Arg.Any<EmbeddingGenerationOptions?>(),
                Arg.Any<CancellationToken>()
            )
            .Returns<Task<GeneratedEmbeddings<Embedding<float>>>>(_ =>
                throw new HttpRequestException("tắt")
            );

        await _handler.Handle(new ProcessPendingDocumentsCommand(1), Ct);

        _availability.Received(1).ReportConnectionFailure();
        _document.Attempts.ShouldBe(0);
        _document.Status.ShouldBe(DocumentStatus.Pending);
    }
}
