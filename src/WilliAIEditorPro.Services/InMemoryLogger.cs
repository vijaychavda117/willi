using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace WilliAIEditorPro.Services;

public sealed class InMemoryLogger : ILogger
{
    private readonly List<LogEntry> _entries = new();
    private readonly SemaphoreSlim _lock = new(1, 1);

    public void Log(LogLevel level, string message) => _entries.Add(new LogEntry { Level = level, Message = message });

    public void Log(LogLevel level, string message, Exception exception) => _entries.Add(new LogEntry { Level = level, Message = message, Exception = exception });

    public Task LogAsync(LogLevel level, string message)
    {
        Log(level, message);
        return Task.CompletedTask;
    }

    public Task LogAsync(LogLevel level, string message, Exception exception)
    {
        Log(level, message, exception);
        return Task.CompletedTask;
    }

    public async Task<IReadOnlyList<LogEntry>> GetEntriesAsync(LogLevel? minLevel = null)
    {
        await _lock.WaitAsync().ConfigureAwait(false);
        try
        {
            return minLevel.HasValue
                ? _entries.Where(e => e.Level >= minLevel.Value).ToList()
                : _entries.ToList();
        }
        finally
        {
            _lock.Release();
        }
    }

    public void Clear()
    {
        _lock.Wait();
        try { _entries.Clear(); }
        finally { _lock.Release(); }
    }
}