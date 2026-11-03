using Scalar.AspNetCore;
using Serilog;
using TutorPlatform.Api.Endpoints;
using TutorPlatform.Api.Infrastructure;
using TutorPlatform.Application;
using TutorPlatform.Infrastructure;
using TutorPlatform.Infrastructure.Identity;
using TutorPlatform.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddApiServices(builder.Configuration);
builder.Services.AddEndpointGroups(typeof(Program).Assembly);

var app = builder.Build();

// Development/Testing: tự áp dụng migration khi khởi động rồi tạo vai trò (idempotent). Production để false,
// migrate + seed bằng bước triển khai (Task 9).
if (app.Configuration.GetValue<bool>("Database:MigrateOnStartup"))
{
    await app.Services.MigrateDatabaseAsync(app.Lifetime.ApplicationStopping);
    await app.Services.SeedRolesAsync();
}

// Thứ tự middleware: log request → lỗi → status code pages → routing → CORS → rate limit → xác thực → phân quyền
// → endpoint. Log request ngoài cùng để ghi mã trạng thái THẬT sau khi exception handler đã xử lý (nằm trong thì
// nó thấy exception đi qua và ghi 500 dù client nhận 400). Rate limit sau routing (policy gắn theo endpoint) và
// trước xác thực để chặn dồn dập sớm, rẻ; 401/403 không có body được UseStatusCodePages viết thành ProblemDetails.
app.UseSerilogRequestLogging();
app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseRouting();
app.UseCors();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

if (app.Environment.IsDevelopmentOrTesting())
{
    app.MapOpenApi().AllowAnonymous();
    app.MapScalarApiReference().AllowAnonymous();
}

app.MapHealthChecks("/health").AllowAnonymous();
app.MapEndpointGroups();

await app.RunAsync();

public partial class Program;
