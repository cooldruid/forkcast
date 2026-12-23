using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;

namespace Forkcast.Infrastructure.Mealie.Tests;

internal sealed class RecordingLogger(string category, ConcurrentQueue<string> lines) : ILogger
{
    public IDisposable? BeginScope<TState>(TState state)
        where TState : notnull
    {
        lines.Enqueue($"{category} {state}");
        return null;
    }

    public bool IsEnabled(LogLevel logLevel) => true;

    public void Log<TState>(
        LogLevel logLevel,
        EventId eventId,
        TState state,
        Exception? exception,
        Func<TState, Exception?, string> formatter) =>
        lines.Enqueue($"{category} {formatter(state, exception)} {exception}");
}
