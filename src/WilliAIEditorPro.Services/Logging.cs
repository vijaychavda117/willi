using System;
using System.Collections.Generic;

namespace WilliAIEditorPro.Services;

public enum LogLevel
{
    Debug = 0,
    Info = 1,
    Warning = 2,
    Error = 3,
    Critical = 4
}

public record LogEntry
{
    public LogLevel Level { get; init; }
    public string Message { get; init; } = string.Empty;
    public DateTime Timestamp { get; init; } = DateTime.UtcNow;
    public Exception? Exception { get; init; }
    public Dictionary<string, object> Properties { get; init; } = new();
}

public interface ILogger
{
    void Log(LogLevel level, string message);
    void Log(LogLevel level, string message, Exception exception);
    Task LogAsync(LogLevel level, string message);
    Task LogAsync(LogLevel level, string message, Exception exception);
}