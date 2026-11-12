using System.Text.Json;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;

namespace TutorPlatform.Api.Infrastructure;

/// <summary>Phản hồi chi tiết của <c>/health/ready</c>: tên + trạng thái từng kiểm tra, không lộ endpoint hay mô tả nội bộ.</summary>
public static class HealthResponses
{
    public static HealthCheckOptions ReadyOptions() =>
        new()
        {
            ResponseWriter = async (context, report) =>
            {
                context.Response.ContentType = "application/json; charset=utf-8";
                var body = new
                {
                    status = report.Status.ToString(),
                    checks = report.Entries.Select(e => new
                    {
                        name = e.Key,
                        status = e.Value.Status.ToString(),
                    }),
                };
                await context.Response.WriteAsync(
                    JsonSerializer.Serialize(body, JsonSerializerOptions.Web),
                    context.RequestAborted
                );
            },
        };
}
