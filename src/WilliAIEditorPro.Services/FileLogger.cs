using System;
using System.IO;
using System.Threading.Tasks;

namespace WilliAIEditorPro.Services;

public sealed class FileLogger : ILogger
{
    private readonly string _filePath;
    private readonly SemaphoreSlim _lock = new(1, 1);

    public FileLogger(string filePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
        _filePath = filePath;
        var dir = Path.GetDirectoryName(filePath);
        if (!string.IsNullOrEmpty(dir))
        {
            Directory.CreateDirectory(dir);
        }
    }

    public void Log(LogLevel level, string message) => LogAsync(level, message).GetAwaiter().GetResult();

    public void Log(LogLevel level, string message, Exception exception) => LogAsync(level, message, exception).GetAwaiter().GetResult();

    public async Task LogAsync(LogLevel level, string message)
    {
        var entry = $"{DateTime.UtcNow:yyyy-MM-dd HH:mm:ss.fff} [{level}] {message}{Environment.NewLine}";
        await _lock.WaitAsync().ConfigureAwait(false);
        try
        {
            await File.AppendAllTextAsync(_filePath, entry).ConfigureAwait(false);
        }
        finally
        {
            _lock.Release();
        }
    }

    public async Task LogAsync(LogLevel level, string message, Exception exception)
    {
        var entry = $"{DateTime.UtcNow:yyyy-MM-dd HH:mm:ss.fff} [{level}] {message} - {exception}{Environment.NewLine}";
        await _lock.WaitAsync().ConfigureAwait(false);
        try
        {
            await File.AppendAllTextAsync(_filePath, entry).ConfigureAwait(false);
        }
        finally
        {
            _lock.Release();
        }
    }
}