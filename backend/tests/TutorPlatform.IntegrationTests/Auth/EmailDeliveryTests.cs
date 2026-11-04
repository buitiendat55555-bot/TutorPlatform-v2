using System.Diagnostics;
using System.Net;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Infrastructure.Email;
using TutorPlatform.IntegrationTests.Infrastructure;

namespace TutorPlatform.IntegrationTests.Auth;

/// <summary>
/// Gửi mail thật đi qua hàng đợi: request không chờ SMTP (không treo khi SMTP chết, không lộ email đã đăng ký qua
/// thời gian phản hồi). Dùng host riêng có <see cref="QueuedEmailSender"/> thật và SMTP "treo".
/// </summary>
public class EmailDeliveryTests(ApiFactory factory) : DatabaseTest(factory)
{
    [Fact]
    public async Task ForgotAndRegister_WithHangingSmtp_RespondQuickly()
    {
        var transport = new HangingTransport();
        await using var host = Factory.WithWebHostBuilder(builder =>
            builder
                .UseSetting("Email:Dispatch:ShutdownDrainSeconds", "1")
                .ConfigureTestServices(services =>
                {
                    services.RemoveAll<IEmailSender>();
                    services.AddSingleton<IEmailSender, QueuedEmailSender>();
                    services.RemoveAll<IEmailTransport>();
                    services.AddSingleton<IEmailTransport>(transport);
                })
        );
        var api = new AuthApi(Factory, host.CreateClient());

        var watch = Stopwatch.StartNew();
        using var register = await api.RegisterAsync("treo@example.com");
        using var forgot = await api.ForgotPasswordAsync("treo@example.com");
        watch.Stop();

        register.StatusCode.ShouldBe(HttpStatusCode.Created);
        forgot.StatusCode.ShouldBe(HttpStatusCode.Accepted);
        watch.Elapsed.ShouldBeLessThan(TimeSpan.FromSeconds(5));
        // Dispatcher nền đã nhận mail đầu và đang "gửi" (treo) — request không phải chờ.
        var deadline = DateTime.UtcNow.AddSeconds(5);
        while (transport.Attempts == 0 && DateTime.UtcNow < deadline)
        {
            await Task.Delay(20, TestContext.Current.CancellationToken);
        }

        transport.Attempts.ShouldBeGreaterThan(0);
    }

    private sealed class HangingTransport : IEmailTransport
    {
        private int _attempts;

        public int Attempts => Volatile.Read(ref _attempts);

        public async Task SendAsync(EmailMessage message, CancellationToken cancellationToken)
        {
            Interlocked.Increment(ref _attempts);
            await Task.Delay(Timeout.Infinite, cancellationToken);
        }
    }
}
