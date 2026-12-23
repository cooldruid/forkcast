using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;

namespace Forkcast.Infrastructure.Mealie.Tests;

internal sealed class RecordingLoggerProvider : ILoggerProvider
{
    public ConcurrentQueue<string> Lines { get; } = new();

    public ILogger CreateLogger(string categoryName) => new RecordingLogger(categoryName, Lines);

    public void Dispose()
    {
    }
}
