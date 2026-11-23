using System.Net.Http.Headers;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Time.Testing;
using Npgsql;
using Respawn;
using Respawn.Graph;
using Serilog.Core;
using TutorPlatform.Api.Endpoints;
using TutorPlatform.Application.Auth.Abstractions;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Infrastructure.Identity;
using TutorPlatform.Infrastructure.Persistence;
using TutorPlatform.Infrastructure.Persistence.Seeding;

namespace TutorPlatform.IntegrationTests.Infrastructure;

/// <summary>
/// Host API cho test tích hợp, nối vào container của <see cref="PostgresFixture"/>; môi trường <c>Testing</c>,
/// migrate khi khởi động. Dùng chung trong collection <see cref="DatabaseTestGroup"/>.
/// Đồng hồ là <see cref="FakeTimeProvider"/> (bắt đầu từ giờ thật), email đi vào <see cref="FakeEmailSender"/>.
/// </summary>
public sealed class ApiFactory(PostgresFixture postgres)
    : WebApplicationFactory<Program>,
        IAsyncLifetime
{
    /// <summary>Khoá ký JWT chỉ dùng trong test (≥ 32 byte).</summary>
    public const string TestSigningKey = "khoa-ky-jwt-chi-dung-cho-test-tich-hop-0123456789";

    /// <summary>Mã website VNPay giả (8 ký tự) dùng trong test.</summary>
    public const string TestVnPayTmnCode = "TESTTMN1";

    /// <summary>HashSecret VNPay GIẢ chỉ dùng trong test — test tự ký IPN/return bằng khoá này.</summary>
    public const string TestVnPayHashSecret = "khoa-ky-vnpay-gia-chi-dung-cho-test-0123456789";

    public const string TestVnPayReturnUrl = "http://localhost/api/payments/vnpay/return";

    private Respawner? _respawner;

    public string ConnectionString => postgres.ConnectionString;

    public FakeTimeProvider Time { get; } = new(DateTimeOffset.UtcNow);

    /// <summary>Thư mục lưu file tải lên riêng cho lần chạy test (thư mục tạm, xoá khi dispose).</summary>
    public string UploadRoot { get; } =
        Path.Combine(
            Path.GetTempPath(),
            "tutorplatform-test-uploads",
            Guid.NewGuid().ToString("N")
        );

    public FakeEmailSender Emails { get; } = new();

    /// <summary>ID token Google giả (xem <see cref="FakeGoogleTokenVerifier"/>).</summary>
    public FakeGoogleTokens Google { get; } = new();

    /// <summary>Sự kiện log Serilog phát ra trong test.</summary>
    public CapturingLogSink Logs { get; } = new();

    /// <summary>Hành vi của trợ giảng giả lập (độ trễ, lỗi, thăm dò…) — gọi <c>Reset()</c> đầu mỗi test AI.</summary>
    public TutorPlatform.Infrastructure.Ai.Fake.FakeAiBehavior FakeAi =>
        Services.GetRequiredService<TutorPlatform.Infrastructure.Ai.Fake.FakeAiBehavior>();

    /// <summary>Client id Google giả đặt trong cấu hình test để bật đăng nhập Google.</summary>
    public const string TestGoogleClientId = "test-client-id.apps.googleusercontent.com";

    public async ValueTask InitializeAsync()
    {
        // Tạo server (chạy migrate + tạo vai trò) trước khi Respawn đọc danh sách bảng.
        _ = Server;

        await using var connection = new NpgsqlConnection(ConnectionString);
        await connection.OpenAsync();
        _respawner = await Respawner.CreateAsync(
            connection,
            new RespawnerOptions
            {
                DbAdapter = DbAdapter.Postgres,
                SchemasToInclude = ["public"],
                // Vai trò được tạo lúc khởi động (ReferenceDataSeeder) → giữ lại giữa các test. Danh mục môn/cấp học
                // thì bị xoá như dữ liệu thường để test tự tạo môn riêng (vd. slug "toan"); test cần danh mục chuẩn
                // gọi SeedReferenceDataAsync.
                TablesToIgnore = [new Table("__EFMigrationsHistory"), new Table("roles")],
            }
        );
    }

    /// <summary>Xoá dữ liệu mọi bảng (trừ lịch sử migration, vai trò) và hộp thư giả — gọi đầu mỗi test có ghi dữ liệu.</summary>
    public async Task ResetDatabaseAsync()
    {
        if (_respawner is null)
        {
            throw new InvalidOperationException("ApiFactory chưa được khởi tạo.");
        }

        await using var connection = new NpgsqlConnection(ConnectionString);
        await connection.OpenAsync();
        await _respawner.ResetAsync(connection);
        Emails.Clear();
        Google.Clear();
    }

    /// <summary>Chạy lại seed danh mục chuẩn (vai trò, môn học, cấp học) — idempotent.</summary>
    public async Task SeedReferenceDataAsync()
    {
        await using var scope = CreateScope();
        await scope
            .ServiceProvider.GetRequiredService<ReferenceDataSeeder>()
            .SeedAsync(TestContext.Current.CancellationToken);
    }

    /// <summary>Mở scope DI để lấy <see cref="AppDbContext"/> hay dịch vụ khác trong test.</summary>
    public AsyncServiceScope CreateScope() => Services.CreateAsyncScope();

    /// <summary>
    /// Client gửi kèm access token hợp lệ của một người dùng giả (không cần bản ghi trong CSDL) — cho test chỉ cần
    /// vượt qua bước xác thực.
    /// </summary>
    public HttpClient CreateAuthenticatedClient(string role = "Student")
    {
        using var scope = CreateScope();
        var token = scope
            .ServiceProvider.GetRequiredService<ITokenService>()
            .CreateAccessToken(
                new UserAccount(
                    Guid.CreateVersion7(),
                    "test@example.com",
                    "Người dùng test",
                    [role],
                    EmailConfirmed: true,
                    IsLockedOut: false,
                    Time.GetUtcNow()
                )
            );
        var client = CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer",
            token.Token
        );
        return client;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Default", ConnectionString);
        builder.UseSetting("Database:MigrateOnStartup", "true");
        builder.UseSetting("Jwt:SigningKey", TestSigningKey);
        builder.UseSetting("RateLimiting:Auth:PermitLimit", "100000");
        builder.UseSetting("RateLimiting:Refresh:PermitLimit", "100000");
        builder.UseSetting("RateLimiting:Public:PermitLimit", "100000");
        builder.UseSetting("RateLimiting:BookingCreate:PermitLimit", "100000");
        builder.UseSetting("RateLimiting:PaymentCreate:PermitLimit", "100000");
        builder.UseSetting("RateLimiting:WithdrawalCreate:PermitLimit", "100000");
        builder.UseSetting("RateLimiting:PaymentCallback:PermitLimit", "100000");
        builder.UseSetting("RateLimiting:DisputeCreate:PermitLimit", "100000");
        builder.UseSetting("RateLimiting:CouponValidate:PermitLimit", "100000");
        builder.UseSetting("RateLimiting:ChatConversationCreate:PermitLimit", "100000");
        builder.UseSetting("RateLimiting:ChatAttachmentUpload:PermitLimit", "100000");
        builder.UseSetting("RateLimiting:AiChat:PermitLimit", "100000");
        builder.UseSetting("RateLimiting:AiGenerate:PermitLimit", "100000");
        builder.UseSetting("RateLimiting:AiTranscribe:PermitLimit", "100000");
        builder.UseSetting("RateLimiting:AiDocumentUpload:PermitLimit", "100000");
        builder.UseSetting("RateLimiting:AiStudyWrite:PermitLimit", "100000");
        builder.UseSetting("RateLimiting:Write:PermitLimit", "100000");
        builder.UseSetting("RateLimiting:PushToken:PermitLimit", "100000");
        // Cổng VNPay với khoá giả (giống production); test cổng giả lập dựng host riêng với Provider=Simulated.
        builder.UseSetting("Payments:Provider", "VnPay");
        builder.UseSetting("VnPay:TmnCode", TestVnPayTmnCode);
        builder.UseSetting("VnPay:HashSecret", TestVnPayHashSecret);
        builder.UseSetting("VnPay:ReturnUrl", TestVnPayReturnUrl);
        // Giới hạn lịch chờ nới rộng cho các test đặt nhiều lịch; test riêng dựng host với giá trị mặc định.
        builder.UseSetting("Booking:MaxPendingPerStudent", "1000");
        builder.UseSetting("Booking:MaxPendingPerTutor", "1000");
        builder.UseSetting("Auth:Google:ClientIds:0", TestGoogleClientId);
        builder.UseSetting("FileStorage:RootPath", UploadRoot);
        // Job nhắc lịch/hết hạn lịch chờ tắt: test gọi command trực tiếp, không để job nền sửa dữ liệu giữa chừng.
        builder.UseSetting("Reminders:Enabled", "false");
        // Trợ giảng AI: provider giả lập (không cần Ollama), không khởi động nóng model.
        builder.UseSetting("AI:Provider", "Fake");
        builder.UseSetting("AI:WarmupOnStartup", "false");
        // Embedding giả (băm từ) cho độ tương tự thấp hơn embedding thật: nới ngưỡng khoảng cách; worker tài liệu tắt, test gọi command.
        builder.UseSetting("AI:Rag:MaxDistance", "0.8");
        builder.UseSetting("AI:Documents:WorkerEnabled", "false");
        builder.UseSetting("AI:TutorEmbeddings:WorkerEnabled", "false");
        builder.ConfigureTestServices(services =>
        {
            services.AddSingleton<IEndpointGroup, TestEndpoints>();
            services.RemoveAll<TimeProvider>();
            services.AddSingleton<TimeProvider>(Time);
            services.RemoveAll<IEmailSender>();
            services.AddSingleton<IEmailSender>(Emails);
            services.RemoveAll<IGoogleTokenVerifier>();
            services.AddSingleton(Google);
            services.AddSingleton<ILogEventSink>(Logs);
            services.AddScoped<IGoogleTokenVerifier, FakeGoogleTokenVerifier>();
            // Đếm số truy vấn kiểm tra thu hồi access token (test chứng minh đệm hoạt động).
            services.RemoveAll<ISecurityStampLookup>();
            services.AddSingleton<CountingSecurityStampLookup>();
            services.AddSingleton<ISecurityStampLookup>(sp =>
                sp.GetRequiredService<CountingSecurityStampLookup>()
            );
        });
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        if (Directory.Exists(UploadRoot))
        {
            Directory.Delete(UploadRoot, recursive: true);
        }

        GC.SuppressFinalize(this);
    }
}
