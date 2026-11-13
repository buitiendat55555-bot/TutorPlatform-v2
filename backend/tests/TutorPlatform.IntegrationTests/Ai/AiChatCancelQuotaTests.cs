using Microsoft.Extensions.DependencyInjection;
using TutorPlatform.Application.Ai;
using TutorPlatform.Application.Ai.Abstractions;
using TutorPlatform.Application.Ai.Usage;
using TutorPlatform.IntegrationTests.Infrastructure;

namespace TutorPlatform.IntegrationTests.Ai;

/// <summary>M1: huỷ lúc đang chờ cổng sinh thì không mất hạn mức chat (chưa có câu hỏi/trả lời nào được lưu).</summary>
public class AiChatCancelQuotaTests(ApiFactory factory) : AiTestBase(factory)
{
    [Fact]
    public async Task CancelWhileWaitingForGate_RefundsChatQuota()
    {
        using var student = await NewUserAsync();
        var conversation = await CreateConversationAsync(student.Client);
        var gate = Factory.Services.GetRequiredService<IAiConcurrencyGate>();
        // Chiếm hết chỗ sinh (mặc định 1) bằng người khác để câu hỏi phải xếp hàng chờ.
        using var busy = (await gate.AcquireAsync(Guid.NewGuid(), Ct)).Value;

        using var cts = CancellationTokenSource.CreateLinkedTokenSource(Ct);
        var request = student.Client.SendAsync(
            Send(conversation, "Giải thích định lý Pytago"),
            HttpCompletionOption.ResponseHeadersRead,
            cts.Token
        );
        // Chờ tới khi hạn mức đã bị giữ chỗ (tức là đang chờ cổng), rồi mới huỷ.
        await WaitUntilAsync(async () => (await QuotaAsync(student.Id)).ChatRemaining < ChatLimit);
        await cts.CancelAsync();
        try
        {
            using var _ = await request;
        }
        catch (OperationCanceledException)
        {
            // Mong đợi: client ngắt khi đang chờ.
        }

        await WaitUntilAsync(async () => (await QuotaAsync(student.Id)).ChatRemaining == ChatLimit);
    }

    private int ChatLimit
    {
        get
        {
            using var scope = Factory.CreateScope();
            return scope.ServiceProvider.GetRequiredService<AiSettings>().Quota.ChatPerDay;
        }
    }

    private async Task<AiQuotaDto> QuotaAsync(Guid userId)
    {
        await using var scope = Factory.CreateScope();
        return await scope
            .ServiceProvider.GetRequiredService<AiQuotaService>()
            .GetAsync(userId, Ct);
    }
}
