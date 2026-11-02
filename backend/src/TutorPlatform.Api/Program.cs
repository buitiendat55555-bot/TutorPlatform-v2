using TutorPlatform.Application;
using TutorPlatform.Infrastructure;
using TutorPlatform.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddHealthChecks();

var app = builder.Build();

// Development/Testing: tự áp dụng migration khi khởi động. Production để false, migrate bằng bước triển khai.
if (app.Configuration.GetValue<bool>("Database:MigrateOnStartup"))
{
    await app.Services.MigrateDatabaseAsync(app.Lifetime.ApplicationStopping);
}

app.MapHealthChecks("/health").AllowAnonymous();

await app.RunAsync();

public partial class Program;
