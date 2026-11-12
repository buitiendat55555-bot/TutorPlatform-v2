using Scalar.AspNetCore;
using TutorPlatform.Api.Endpoints;
using TutorPlatform.Api.Hubs;
using TutorPlatform.Api.Infrastructure;
using TutorPlatform.Application;
using TutorPlatform.Infrastructure;
using TutorPlatform.Infrastructure.Persistence;
using TutorPlatform.Infrastructure.Persistence.Seeding;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddApiServices(builder.Configuration);
builder.Services.AddEndpointGroups(typeof(Program).Assembly);
builder.Services.AddRealtime();
builder.Services.AddConfiguredForwardedHeaders(builder.Configuration);

var app = builder.Build();

// Khởi tạo CSDL lúc khởi động, theo thứ tự:
//   1. Migrate — chỉ khi Database:MigrateOnStartup=true (Development/Testing). Production để false: migration áp dụng
//      ở bước triển khai.
//   2. Seed danh mục — Seed:ReferenceData (mặc định true, chạy cả production): vai trò, môn học, cấp học; idempotent.
//   3. Seed demo — Seed:Demo=true (chỉ bật ở profile http): admin, học viên, gia sư mẫu; cần Seed:AdminPassword và
//      Seed:DemoPassword (user-secrets), thiếu thì bỏ qua.
// CSDL chưa có bảng (quên migrate) → seed log Critical và ném exception, app dừng thay vì chạy với CSDL rỗng.
if (app.Configuration.GetValue<bool>("Database:MigrateOnStartup"))
{
    await app.Services.MigrateDatabaseAsync(app.Lifetime.ApplicationStopping);
}

await app.Services.SeedDatabaseAsync(app.Lifetime.ApplicationStopping);

// Thứ tự middleware: forwarded headers → header bảo mật → log request → lỗi → status code pages → routing → CORS → giới hạn body (413) → xác thực → rate limit → phân quyền
// → endpoint. Log request ngoài cùng để ghi mã trạng thái THẬT sau khi exception handler đã xử lý (nằm trong thì
// nó thấy exception đi qua và ghi 500 dù client nhận 400). Rate limit sau routing (policy gắn theo endpoint) và
// sau xác thực (chỉ đọc JWT, không truy vấn CSDL) để policy đặt lịch phân vùng theo người dùng; vẫn trước
// phân quyền; 401/403 không có body được UseStatusCodePages viết thành ProblemDetails.
// UseForwardedHeaders đứng đầu (khi ForwardedHeaders:Enabled=true) để mọi middleware sau thấy IP/scheme thật.
app.UseConfiguredForwardedHeaders();
app.UseSecurityHeaders();
app.UseApiRequestLogging();
app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseRouting();
app.UseCors();
app.UseRequestBodyLimit();
app.UseAuthentication();
app.UseRateLimiter();
app.UseAuthorization();

if (app.Environment.IsDevelopmentOrTesting())
{
    app.MapOpenApi().AllowAnonymous();
    app.MapScalarApiReference().AllowAnonymous();
}

app.MapHealthChecks("/health").AllowAnonymous();
app.MapHealthChecks("/health/ready", HealthResponses.ReadyOptions()).AllowAnonymous();
app.MapEndpointGroups();
app.MapRealtimeHubs();

await app.RunAsync();

public partial class Program;
