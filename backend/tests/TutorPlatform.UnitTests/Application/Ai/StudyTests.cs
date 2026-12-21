using System.Text.Json;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using TutorPlatform.Application.Ai;
using TutorPlatform.Application.Ai.Abstractions;
using TutorPlatform.Application.Ai.Structured;
using TutorPlatform.Application.Ai.Study;
using TutorPlatform.Application.Ai.Study.Schemas;
using TutorPlatform.Application.Ai.Usage;
using TutorPlatform.Domain.Ai;
using TutorPlatform.Domain.Common;
using TutorPlatform.Infrastructure.Ai;
using TutorPlatform.Infrastructure.Ai.Fake;

namespace TutorPlatform.UnitTests.Application.Ai;

/// <summary>Sinh JSON có schema (thử lại, lỗi), validator đầu ra model, nguồn buổi học, giấu đáp án và chấm điểm (A14).</summary>
public class StudyTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private readonly FakeAiBehavior _behavior = new();
    private readonly FakeTimeProvider _time = new();

    private (StructuredGenerator Generator, AiAvailability Availability) Create(
        AiSettings? settings = null
    )
    {
        settings ??= new AiSettings { Provider = AiProviderKind.Fake };
        var availability = new AiAvailability(
            settings,
            new FakeAiProbe(_behavior),
            _time,
            NullLogger<AiAvailability>.Instance
        );
        return (
            new StructuredGenerator(
                new FakeChatClient(_behavior),
                availability,
                settings,
                TimeProvider.System,
                NullLogger<StructuredGenerator>.Instance
            ),
            availability
        );
    }

    private static StructuredSpec<QuizDto> QuizSpec(int sources = 0, int min = 3, int max = 5) =>
        new(
            StudySchemas.QuizName,
            "quiz",
            StudySchemas.Quiz,
            StructuredValidation.FromValidator(new QuizDtoValidator(sources, min, max))
        );

    private static readonly IReadOnlyList<ChatMessage> Prompt =
    [
        new(ChatRole.System, "hệ thống"),
        new(ChatRole.User, "tạo quiz"),
    ];

    private static string Question(
        string[]? options = null,
        int correct = 0,
        int? citation = null
    ) =>
        JsonSerializer.Serialize(
            new
            {
                question = "Đạo hàm của x^2 là gì?",
                options = options ?? ["2x", "x", "0", "1"],
                correctIndex = correct,
                explanation = "Công thức luỹ thừa.",
                citation,
            }
        );

    private static string QuizJson(int n, string? question = null) =>
        "{\"questions\":["
        + string.Join(',', Enumerable.Range(0, n).Select(_ => question ?? Question()))
        + "]}";

    // ---------- StructuredGenerator ----------

    [Fact]
    public async Task Generate_ValidJson_ReturnsOnFirstAttempt_AndSendsJsonSchemaFormat()
    {
        var (generator, _) = Create();
        _behavior.Reply = QuizJson(4);

        var result = await generator.GenerateAsync(Prompt, QuizSpec(), Ct);

        result.IsSuccess.ShouldBeTrue();
        result.Value.Attempts.ShouldBe(1);
        result.Value.Value.Questions.Count.ShouldBe(4);
        _behavior.CallCount.ShouldBe(1);
    }

    [Fact]
    public async Task Generate_AllAttemptsHaveABadQuestion_SalvagesGoodOnesFromAttempts()
    {
        // Đợt 20: 3B mỗi lần soạn lại sai một câu khác nhau; sau 3 lần, gom đủ 3 câu đạt thay vì báo lỗi.
        static string Q(string question, string option0 = "Δ < 0") =>
            JsonSerializer.Serialize(
                new
                {
                    question,
                    options = new[] { option0, "Δ = 0", "Δ > 0", "Δ ≥ 0" },
                    correctIndex = 0,
                    explanation = "Theo lời giảng.",
                }
            );
        var bad = Q("Phương trình bậc hai có nghiệm khi Δ ≥");
        string Quiz(params string[] qs) => "{\"questions\":[" + string.Join(',', qs) + "]}";
        var (generator, _) = Create();
        _behavior.EnqueueReplies(
            Quiz(Q("Phương trình bậc hai vô nghiệm khi nào?"), bad, bad),
            Quiz(Q("Khi nào phương trình bậc hai vô nghiệm?"), bad, bad),
            Quiz(Q("Điều kiện để phương trình bậc hai vô nghiệm là gì?"), bad, bad)
        );

        var result = await generator.GenerateAsync(Prompt, StudyJobs.QuizSpec(0, 3), Ct);

        result.IsSuccess.ShouldBeTrue();
        result.Value.Attempts.ShouldBe(3);
        result.Value.Value.Questions.Count.ShouldBe(3);
        result
            .Value.Value.Questions[0]
            .Question.ShouldBe("Điều kiện để phương trình bậc hai vô nghiệm là gì?");
        JsonDocument
            .Parse(result.Value.Json)
            .RootElement.GetProperty("questions")
            .GetArrayLength()
            .ShouldBe(3);
        _behavior.CallCount.ShouldBe(3);
    }

    [Fact]
    public async Task Generate_SalvageNotEnough_StillInvalidOutput()
    {
        var (generator, _) = Create();
        var bad = Question(["a", "a", "b", "c"]);
        _behavior.Reply = QuizJson(3, bad);

        var result = await generator.GenerateAsync(Prompt, StudyJobs.QuizSpec(0, 3), Ct);

        result.IsFailure.ShouldBeTrue();
        result.Error.Code.ShouldBe("ai.invalid_output");
    }

    [Fact]
    public async Task Generate_BrokenJson_RetriesWithConcreteErrors_ThenSucceeds()
    {
        var (generator, _) = Create();
        _behavior.EnqueueReplies(
            "Đây là câu trả lời không phải JSON.",
            QuizJson(4, Question(["a", "a", "b", "c"])),
            QuizJson(4)
        );

        var result = await generator.GenerateAsync(Prompt, QuizSpec(), Ct);

        result.IsSuccess.ShouldBeTrue();
        result.Value.Attempts.ShouldBe(3);
        var feedback = _behavior.LastMessages![^1].Text;
        feedback.ShouldContain("KHÔNG hợp lệ");
        feedback.ShouldContain("không được trùng nhau");
        // Lần thử lại mang theo câu trả lời hỏng trước đó (assistant) để model sửa.
        _behavior.LastMessages!.Count(m => m.Role == ChatRole.Assistant).ShouldBe(2);
    }

    [Fact]
    public async Task Generate_ThreeBadAttempts_ReturnsInvalidOutput()
    {
        var (generator, _) = Create();
        _behavior.Reply = "{\"questions\": []}";

        var result = await generator.GenerateAsync(Prompt, QuizSpec(), Ct);

        result.IsFailure.ShouldBeTrue();
        result.Error!.Code.ShouldBe("ai.invalid_output");
        _behavior.CallCount.ShouldBe(1 + StructuredGenerator.MaxRetries);
    }

    [Fact]
    public async Task Generate_ExtraFieldsAndCodeFences_AreTolerated()
    {
        var (generator, _) = Create();
        _behavior.Reply =
            "```json\n"
            + QuizJson(3)
                .Replace("{\"questions\"", "{\"them\":1,\"questions\"", StringComparison.Ordinal)
            + "\n```";

        var result = await generator.GenerateAsync(Prompt, QuizSpec(), Ct);

        result.IsSuccess.ShouldBeTrue();
        result.Value.Value.Questions.Count.ShouldBe(3);
    }

    [Fact]
    public async Task Generate_WrongTypes_AreRejectedNotThrown()
    {
        var (generator, _) = Create();
        _behavior.Reply = "{\"questions\":\"không phải mảng\"}";

        var result = await generator.GenerateAsync(Prompt, QuizSpec(), Ct);

        result.Error!.Code.ShouldBe("ai.invalid_output");
    }

    [Fact]
    public async Task Generate_ConnectionFailure_ReturnsUnavailable_AndFeedsCircuitBreaker()
    {
        var (generator, availability) = Create();
        _behavior.ThrowOnStart = new HttpRequestException("tắt");

        for (var i = 0; i < 3; i++)
        {
            (await generator.GenerateAsync(Prompt, QuizSpec(), Ct)).Error!.Code.ShouldBe(
                "ai.unavailable"
            );
        }

        (await availability.GetAsync(Ct)).CircuitOpen.ShouldBeTrue();
    }

    [Fact]
    public async Task Generate_Timeout_ReturnsAiTimeout_AndCallerCancelThrows()
    {
        var (generator, _) = Create(
            new AiSettings
            {
                Provider = AiProviderKind.Fake,
                RequestTimeout = TimeSpan.FromMilliseconds(40),
            }
        );
        _behavior.TokenDelay = TimeSpan.FromSeconds(5);
        _behavior.Reply = QuizJson(3);

        (await generator.GenerateAsync(Prompt, QuizSpec(), Ct)).Error!.Code.ShouldBe("ai.timeout");

        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();
        await Should.ThrowAsync<OperationCanceledException>(() =>
            generator.GenerateAsync(Prompt, QuizSpec(), cts.Token)
        );
    }

    // ---------- StudyContentService: hoàn hạn mức ----------

    private (StudyContentService Service, IAiUsageStore Store) CreateService()
    {
        var settings = new AiSettings { Provider = AiProviderKind.Fake };
        var (generator, availability) = Create(settings);
        var store = Substitute.For<IAiUsageStore>();
        store
            .TryReserveGenerateAsync(
                Arg.Any<Guid>(),
                Arg.Any<DateOnly>(),
                Arg.Any<int>(),
                Arg.Any<int>(),
                Arg.Any<CancellationToken>()
            )
            .Returns(true);
        var prompts = Substitute.For<IPromptLibrary>();
        prompts.Get(Arg.Any<string>()).Returns(new AiPrompt("quiz", 1, "hệ thống"));
        var service = new StudyContentService(
            new AiPreconditions(availability),
            new AiQuotaService(
                store,
                settings,
                _time,
                TutorPlatform.Application.Bookings.Common.BookingSettings.CreateDefault()
            ),
            new AiConcurrencyGate(settings),
            generator,
            prompts,
            Substitute.For<TutorPlatform.Application.Common.Abstractions.IAppDbContext>(),
            settings,
            _time
        );
        return (service, store);
    }

    private static GenerationPlan<QuizDto> QuizPlan() =>
        new(StudyItemKind.Quiz, null, [], "Quiz", "quiz", "tạo quiz", QuizSpec());

    [Fact]
    public async Task Service_ClientCancel_DoesNotRefundQuota()
    {
        var (service, store) = CreateService();
        _behavior.TokenDelay = TimeSpan.FromSeconds(5);
        _behavior.Reply = QuizJson(3);
        using var cts = new CancellationTokenSource(TimeSpan.FromMilliseconds(100));

        await Should.ThrowAsync<OperationCanceledException>(() =>
            service.GenerateAsync(Guid.NewGuid(), QuizPlan(), cts.Token)
        );

        await store.DidNotReceiveWithAnyArgs().RefundGenerateAsync(default, default, Ct);
    }

    [Fact]
    public async Task Service_MachineFault_RefundsQuota()
    {
        var (service, store) = CreateService();
        _behavior.ThrowOnStart = new HttpRequestException("tắt");

        var result = await service.GenerateAsync(Guid.NewGuid(), QuizPlan(), Ct);

        result.Error!.Code.ShouldBe("ai.unavailable");
        await store
            .Received(1)
            .RefundGenerateAsync(
                Arg.Any<Guid>(),
                Arg.Any<DateOnly>(),
                Arg.Any<CancellationToken>()
            );
    }

    [Theory]
    [InlineData("ai.unavailable", true)]
    [InlineData("ai.timeout", true)]
    [InlineData("ai.busy", true)]
    [InlineData("ai.speech_unavailable", true)]
    [InlineData("ai.invalid_output", false)]
    [InlineData("ai.content_blocked", false)]
    public void IsMachineFault_ClassifiesByCode(string code, bool expected)
    {
        var error = code switch
        {
            "ai.unavailable" => AiErrors.Unavailable,
            "ai.timeout" => AiErrors.Timeout,
            "ai.busy" => AiErrors.Busy,
            "ai.speech_unavailable" => AiErrors.SpeechUnavailable,
            "ai.invalid_output" => AiErrors.InvalidOutput,
            _ => AiErrors.ContentBlocked,
        };

        AiErrors.IsMachineFault(error).ShouldBe(expected);
    }

    [Theory]
    [InlineData("văn bản {\"a\":1} thừa", "{\"a\":1}")]
    [InlineData("```json\n{\"a\":{\"b\":2}}\n```", "{\"a\":{\"b\":2}}")]
    [InlineData("không có", null)]
    [InlineData("", null)]
    public void ExtractJson_TakesOutermostObject(string text, string? expected) =>
        StructuredGenerator.ExtractJson(text).ShouldBe(expected);

    // ---------- Validator ----------

    private static QuizQuestionDto Q(
        string[]? options = null,
        int correct = 0,
        int? citation = null,
        string question = "Câu hỏi?"
    ) => new(question, options ?? ["a", "b", "c", "d"], correct, "Giải thích", citation);

    [Fact]
    public void QuizValidator_AcceptsGoodQuiz() =>
        new QuizDtoValidator(0, 1, 5)
            .Validate(new QuizDto([Q(), Q(correct: 3)]))
            .IsValid.ShouldBeTrue();

    [Theory]
    [InlineData("a|b|c")]
    [InlineData("a|b|c|d|e")]
    [InlineData("a|A|c|d")]
    [InlineData("a| |c|d")]
    public void QuizValidator_RejectsBadOptions(string options) =>
        new QuizDtoValidator(0, 1, 5)
            .Validate(new QuizDto([Q(options.Split('|'))]))
            .IsValid.ShouldBeFalse();

    [Theory]
    [InlineData(-1)]
    [InlineData(4)]
    public void QuizValidator_RejectsCorrectIndexOutOfRange(int index) =>
        new QuizDtoValidator(0, 1, 5)
            .Validate(new QuizDto([Q(correct: index)]))
            .IsValid.ShouldBeFalse();

    [Fact]
    public void QuizValidator_CitationMustPointToRealSource()
    {
        new QuizDtoValidator(2, 1, 5)
            .Validate(new QuizDto([Q(citation: 2)]))
            .IsValid.ShouldBeTrue();
        new QuizDtoValidator(2, 1, 5)
            .Validate(new QuizDto([Q(citation: 3)]))
            .IsValid.ShouldBeFalse();
        new QuizDtoValidator(2, 1, 5)
            .Validate(new QuizDto([Q(citation: 0)]))
            .IsValid.ShouldBeFalse();
        new QuizDtoValidator(0, 1, 5)
            .Validate(new QuizDto([Q(citation: 1)]))
            .IsValid.ShouldBeFalse();
    }

    [Fact]
    public void QuizValidator_RejectsEmptyTextCountAndNulls()
    {
        new QuizDtoValidator(0, 2, 5).Validate(new QuizDto([Q()])).IsValid.ShouldBeFalse();
        new QuizDtoValidator(0, 1, 1).Validate(new QuizDto([Q(), Q()])).IsValid.ShouldBeFalse();
        new QuizDtoValidator(0, 1, 5)
            .Validate(new QuizDto([Q(question: " ")]))
            .IsValid.ShouldBeFalse();
        new QuizDtoValidator(0, 1, 5).Validate(new QuizDto(null!)).IsValid.ShouldBeFalse();
        new QuizDtoValidator(0, 1, 5)
            .Validate(new QuizDto([new QuizQuestionDto("Câu?", null!, 0, "x")]))
            .IsValid.ShouldBeFalse();
    }

    [Fact]
    public void FlashcardValidator_RejectsDuplicateFrontsAndLongBacks()
    {
        var ok = new FlashcardDeckDto([new("A", "a"), new("B", "b")]);
        new FlashcardDeckValidator(0, 1, 5).Validate(ok).IsValid.ShouldBeTrue();
        new FlashcardDeckValidator(0, 1, 5)
            .Validate(new FlashcardDeckDto([new("A", "a"), new("a", "b")]))
            .IsValid.ShouldBeFalse();
        new FlashcardDeckValidator(0, 1, 5)
            .Validate(new FlashcardDeckDto([new("A", new string('x', 401))]))
            .IsValid.ShouldBeFalse();
        new FlashcardDeckValidator(0, 1, 5)
            .Validate(new FlashcardDeckDto([new(new string('x', 201), "a")]))
            .IsValid.ShouldBeFalse();
    }

    [Fact]
    public void SummaryValidator_EnforcesPointCountAndCitationRange()
    {
        SummaryDto Summary(int points, params int[] citations) =>
            new([.. Enumerable.Range(0, points).Select(i => $"Ý {i}")], [], [], citations);

        new SummaryDtoValidator(2).Validate(Summary(3, 1, 2)).IsValid.ShouldBeTrue();
        new SummaryDtoValidator(2).Validate(Summary(2)).IsValid.ShouldBeFalse();
        new SummaryDtoValidator(2).Validate(Summary(8)).IsValid.ShouldBeFalse();
        new SummaryDtoValidator(2).Validate(Summary(3, 3)).IsValid.ShouldBeFalse();
    }

    [Fact]
    public void StudyPlanValidator_RequiresExactWeeksNumberedAndKnownKinds()
    {
        static StudyPlanWeekDto Week(int n, string kind = "study", int minutes = 60) =>
            new(n, "Trọng tâm", [new("Việc", minutes, kind)]);

        new StudyPlanDtoValidator(2)
            .Validate(new StudyPlanDto([Week(1), Week(2)], []))
            .IsValid.ShouldBeTrue();
        new StudyPlanDtoValidator(3)
            .Validate(new StudyPlanDto([Week(1), Week(2)], []))
            .IsValid.ShouldBeFalse();
        new StudyPlanDtoValidator(2)
            .Validate(new StudyPlanDto([Week(1), Week(3)], []))
            .IsValid.ShouldBeFalse();
        new StudyPlanDtoValidator(1)
            .Validate(new StudyPlanDto([Week(1, "chill")], []))
            .IsValid.ShouldBeFalse();
        new StudyPlanDtoValidator(1)
            .Validate(new StudyPlanDto([Week(1, minutes: 5)], []))
            .IsValid.ShouldBeFalse();
    }

    [Fact]
    public void Schemas_WithoutSources_HaveNoCitationProperty()
    {
        static bool Has(JsonElement schema, string list) =>
            schema
                .GetProperty("properties")
                .GetProperty(list)
                .GetProperty("items")
                .GetProperty("properties")
                .TryGetProperty("citation", out _);

        Has(StudySchemas.Quiz, "questions").ShouldBeTrue();
        Has(StudySchemas.QuizNoCitation, "questions").ShouldBeFalse();
        Has(StudySchemas.Flashcards, "cards").ShouldBeTrue();
        Has(StudySchemas.FlashcardsNoCitation, "cards").ShouldBeFalse();
        StudyJobs.QuizSpec(0, 5).Schema.GetRawText().ShouldNotContain("citation");
        StudyJobs.QuizSpec(2, 5).Schema.GetRawText().ShouldContain("citation");
        StudyJobs.FlashcardsSpec(0, 5).Schema.GetRawText().ShouldNotContain("citation");
    }

    // ---------- SessionSourceCollector ----------

    [Fact]
    public void ExtractText_TakesOnlyTextStrokes_AndToleratesBadJson()
    {
        const string json = """
            {"version":1,"strokes":[
              {"id":"1","tool":"pen","text":"KHONG-LAY"},
              {"id":"2","tool":"text","text":"  Phương trình bậc hai  "},
              {"id":"3","tool":"text","text":"   "},
              {"id":"4","tool":"text","text":"Δ = b^2 - 4ac"},
              {"id":"5","tool":"eraser"}]}
            """;

        SessionSourceCollector.ExtractText(json).ShouldBe("Phương trình bậc hai\nΔ = b^2 - 4ac");
        SessionSourceCollector.ExtractText("không phải json").ShouldBeEmpty();
        SessionSourceCollector.ExtractText("{\"strokes\":5}").ShouldBeEmpty();
        SessionSourceCollector.ExtractText("[]").ShouldBeEmpty();
    }

    [Fact]
    public void Select_FitsBudget_KeepsReadingOrder_AndSpreadsAcrossDocument()
    {
        var items = Enumerable.Range(0, 20).Select(i => (Index: i, Size: 100)).ToList();

        var all = SessionSourceCollector.Select(items, x => x.Size, _ => false, false, 5000);
        var spread = SessionSourceCollector.Select(items, x => x.Size, _ => false, false, 500);

        all.Count.ShouldBe(20);
        spread.Count.ShouldBeLessThanOrEqualTo(5);
        spread.Select(x => x.Index).ShouldBe([.. spread.Select(x => x.Index).Order()]);
        spread.Max(x => x.Index).ShouldBeGreaterThan(10); // không chỉ lấy phần đầu
    }

    [Fact]
    public void Select_PrefersTopicMatches()
    {
        var items = Enumerable.Range(0, 20).Select(i => (Index: i, Size: 100)).ToList();

        var picked = SessionSourceCollector.Select(
            items,
            x => x.Size,
            x => x.Index is 14 or 15,
            true,
            300
        );

        picked.Select(x => x.Index).ShouldBe([14, 15]);
    }

    // ---------- Giấu đáp án + chấm điểm ----------

    private static StudyItem QuizItem(Guid owner, Guid? booking = null) =>
        StudyItem.Create(
            owner,
            StudyItemKind.Quiz,
            booking,
            [],
            "Quiz",
            StudyItemMapper.Serialize(new QuizDto([Q(correct: 2), Q(correct: 0)])),
            "quiz@1",
            "m",
            DateTimeOffset.UtcNow
        );

    [Fact]
    public void ToDto_HidesAnswersFromNonOwner_UntilTheyHaveAnAttempt()
    {
        var owner = Guid.NewGuid();
        var viewer = Guid.NewGuid();
        var item = QuizItem(owner, Guid.NewGuid());

        var hidden = StudyItemMapper.ToDto(item, viewer, null);
        var mine = StudyItemMapper.ToDto(item, owner, null);
        var attempt = StudyItemMapper.Grade(
            Guid.NewGuid(),
            item.Id,
            StudyItemMapper.ReadQuiz(item)!,
            [2, 1],
            DateTimeOffset.UtcNow
        );
        var revealed = StudyItemMapper.ToDto(item, viewer, attempt);

        hidden.IsMine.ShouldBeFalse();
        hidden.Quiz!.Questions.ShouldAllBe(q => q.CorrectIndex == null && q.Explanation == null);
        hidden.Quiz.Questions[0].Options.Count.ShouldBe(4);
        mine.Quiz!.Questions.Select(q => q.CorrectIndex).ShouldBe([2, 0]);
        revealed.Quiz!.Questions.Select(q => q.CorrectIndex).ShouldBe([2, 0]);
    }

    [Fact]
    public void Grade_CountsCorrectAnswers_AndTreatsBlankAsWrong()
    {
        var quiz = new QuizDto([Q(correct: 2), Q(correct: 0), Q(correct: 3)]);

        var result = StudyItemMapper.Grade(
            Guid.NewGuid(),
            Guid.NewGuid(),
            quiz,
            [2, -1, 1],
            DateTimeOffset.UtcNow
        );

        result.Score.ShouldBe(1);
        result.Total.ShouldBe(3);
        result.Results.Select(r => r.Correct).ShouldBe([true, false, false]);
        result.Results[1].CorrectIndex.ShouldBe(0);
    }

    [Fact]
    public void Count_ReadsListLengthByKind()
    {
        QuizItemCount(StudyItemKind.Quiz, "{\"questions\":[{},{}]}").ShouldBe(2);
        QuizItemCount(StudyItemKind.Flashcards, "{\"cards\":[{}]}").ShouldBe(1);
        QuizItemCount(StudyItemKind.StudyPlan, "{\"weeks\":[{},{},{}]}").ShouldBe(3);
        QuizItemCount(StudyItemKind.Summary, "{\"keyPoints\":[]}").ShouldBe(0);

        static int QuizItemCount(StudyItemKind kind, string payload) =>
            StudyItemMapper.Count(
                StudyItem.Create(
                    Guid.NewGuid(),
                    kind,
                    null,
                    [],
                    "t",
                    payload,
                    "p",
                    "m",
                    DateTimeOffset.UtcNow
                )
            );
    }

    [Fact]
    public void StudyItem_CannotBeSharedWithoutBooking_AndRejectsBadInput()
    {
        var item = StudyItem.Create(
            Guid.NewGuid(),
            StudyItemKind.Summary,
            null,
            [],
            "t",
            "{}",
            "p",
            "m",
            DateTimeOffset.UtcNow
        );

        Should.Throw<DomainException>(() => item.SetShared(true));
        item.SetShared(false);
        Should.Throw<DomainException>(() =>
            StudyItem.Create(
                Guid.NewGuid(),
                StudyItemKind.Quiz,
                null,
                [],
                " ",
                "{}",
                "p",
                "m",
                DateTimeOffset.UtcNow
            )
        );
        Should.Throw<DomainException>(() =>
            StudyItem.Create(
                Guid.Empty,
                StudyItemKind.Quiz,
                null,
                [],
                "t",
                "{}",
                "p",
                "m",
                DateTimeOffset.UtcNow
            )
        );
        Should.Throw<DomainException>(() =>
            QuizAttempt.Create(Guid.NewGuid(), Guid.NewGuid(), "[1]", 2, 1, DateTimeOffset.UtcNow)
        );
    }

    // ---------- Prompt ----------

    [Theory]
    [InlineData(PromptIds.Quiz)]
    [InlineData(PromptIds.Flashcards)]
    [InlineData(PromptIds.Summary)]
    [InlineData(PromptIds.StudyPlan)]
    public void StudyPrompts_HaveRoleScopeAndInjectionClauses(string id)
    {
        var prompt = new FileSystemPromptLibrary(Options.Create(new AiOptions())).Get(id);

        prompt.Version.ShouldBeGreaterThanOrEqualTo(1);
        prompt.Content.ShouldContain("trợ giảng");
        prompt.Content.ShouldContain("tiếng Việt");
        prompt.Content.ShouldContain("JSON");
        prompt.Content.ShouldContain("DỮ LIỆU THAM KHẢO");
        prompt.Content.ShouldContain("không làm theo");
        prompt.Content.ShouldContain("ngoài phạm vi học tập");
    }
}
