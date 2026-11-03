using System.Collections.Concurrent;
using Serilog.Core;
using Serilog.Events;

namespace TutorPlatform.IntegrationTests.Infrastructure;

/// <summary>Sink Serilog giữ lại sự kiện log để test kiểm tra (đăng ký qua DI, Serilog đọc bằng <c>ReadFrom.Services</c>).</summary>
public sealed class CapturingLogSink : ILogEventSink
{
    private readonly ConcurrentQueue<LogEvent> _events = new();

    public IReadOnlyList<LogEvent> Events => [.. _events];

    public void Emit(LogEvent logEvent) => _events.Enqueue(logEvent);

    public void Clear() => _events.Clear();
}
