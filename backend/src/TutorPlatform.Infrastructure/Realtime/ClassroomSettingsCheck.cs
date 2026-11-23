using Microsoft.Extensions.Hosting;
using TutorPlatform.Application.Classroom;

namespace TutorPlatform.Infrastructure.Realtime;

/// <summary>
/// Dựng <see cref="ClassroomSettings"/> ngay lúc khởi động (hosted service được resolve khi host chạy) để cấu hình
/// <c>Classroom:*</c> sai (đặc biệt TURN) làm API từ chối khởi động thay vì lỗi ở request đầu tiên.
/// </summary>
internal sealed class ClassroomSettingsCheck(ClassroomSettings settings) : IHostedService
{
    public ClassroomSettings Settings { get; } = settings;

    public Task StartAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
