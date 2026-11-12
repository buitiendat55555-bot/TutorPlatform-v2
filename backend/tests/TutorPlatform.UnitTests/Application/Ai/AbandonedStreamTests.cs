using TutorPlatform.Application.Ai.Chat;
using TutorPlatform.Domain.Ai;

namespace TutorPlatform.UnitTests.Application.Ai;

/// <summary>Luồng bị bỏ dở giữa chừng (client ngắt lúc ghi) không được lưu thành Completed (C1).</summary>
public class AbandonedStreamTests
{
    [Fact]
    public void MarkAbandoned_CompletedWithPartialText_BecomesCancelledWithTokensAndDuration()
    {
        var outcome = new GenerationOutcome();
        outcome.Append(new string('a', 30));

        SendAssistantMessageCommandHandler.MarkAbandoned(outcome, TimeSpan.FromMilliseconds(1234));

        outcome.Status.ShouldBe(AiMessageStatus.Cancelled);
        outcome.FinishReason.ShouldBe("cancelled");
        outcome.DurationMs.ShouldBe(1234);
        outcome.OutputTokens.ShouldBe(AssistantGenerator.EstimateTokens(outcome.Text));
        outcome.OutputTokens.ShouldBeGreaterThan(0);
        outcome.Finished.ShouldBeTrue();
    }

    [Fact]
    public void MarkAbandoned_KeepsReportedTokens_AndNonCompletedStatus()
    {
        var outcome = new GenerationOutcome { Status = AiMessageStatus.TimedOut, OutputTokens = 7 };
        outcome.Append("abc");

        SendAssistantMessageCommandHandler.MarkAbandoned(outcome, TimeSpan.FromSeconds(1));

        outcome.Status.ShouldBe(AiMessageStatus.TimedOut);
        outcome.OutputTokens.ShouldBe(7);
    }
}
