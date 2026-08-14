using System;
using System.Collections.Generic;

namespace WilliAIEditorPro.Services;

public sealed class CompositeLogger : ILogger
{
    private readonly ILogger[] _loggers;

    public CompositeLogger(params ILogger[] loggers)
    {
        _loggers = loggers ?? throw new ArgumentNullException(nameof(loggers));
        if (_loggers.Length == 0) throw new ArgumentException("At least one logger required", nameof(loggers));
    }

    public void Log(LogLevel level, string message)
    {
        foreach (var logger in _loggers) logger.Log(level, message);
    }

    public void Log(LogLevel level, string message, Exception exception)
    {
        foreach (var logger in _loggers) logger.Log(level, message, exception);
    }

    public async Task LogAsync(LogLevel level, string message)
    {
        foreach (var logger in _loggers) await logger.LogAsync(level, message).ConfigureAwait(false);
    }

    public async Task LogAsync(LogLevel level, string message, Exception exception)
    {
        foreach (var logger in _loggers) await logger.LogAsync(level, message, exception).ConfigureAwait(false);
    }
}