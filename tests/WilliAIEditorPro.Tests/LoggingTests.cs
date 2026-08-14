using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Xunit;
using WilliAIEditorPro.Services;

namespace WilliAIEditorPro.Tests;

public class LoggingTests
{
    private readonly string _testDirectory;

    public LoggingTests()
    {
        _testDirectory = Path.Combine(Path.GetTempPath(), "WilliAIEditorProTests", Guid.NewGuid().ToString());
        Directory.CreateDirectory(_testDirectory);
    }

    [Fact]
    public async Task FileLogger_WritesLogEntries()
    {
        var logPath = Path.Combine(_testDirectory, "test.log");
        var logger = new FileLogger(logPath);

        await logger.LogAsync(LogLevel.Info, "Test message");
        await logger.LogAsync(LogLevel.Error, "Error message");

        var content = await File.ReadAllTextAsync(logPath);

        Assert.Contains("Test message", content);
        Assert.Contains("Error message", content);
        Assert.Contains("Info", content);
        Assert.Contains("Error", content);
    }

    [Fact]
    public async Task FileLogger_CreatesDirectoryIfNotExists()
    {
        var logPath = Path.Combine(_testDirectory, "subdir", "nested.log");
        var logger = new FileLogger(logPath);

        await logger.LogAsync(LogLevel.Info, "Nested log");

        Assert.True(File.Exists(logPath));
        var content = await File.ReadAllTextAsync(logPath);
        Assert.Contains("Nested log", content);
    }

    [Fact]
    public async Task InMemoryLogger_CollectsLogEntries()
    {
        var logger = new InMemoryLogger();

        logger.Log(LogLevel.Debug, "Debug message");
        logger.Log(LogLevel.Warning, "Warning message");

        var entries = await logger.GetEntriesAsync();

        Assert.Equal(2, entries.Count);
        Assert.Contains(entries, e => e.Level == LogLevel.Debug && e.Message == "Debug message");
        Assert.Contains(entries, e => e.Level == LogLevel.Warning && e.Message == "Warning message");
    }

    [Fact]
    public async Task InMemoryLogger_FiltersByLevel()
    {
        var logger = new InMemoryLogger();

        logger.Log(LogLevel.Debug, "Debug");
        logger.Log(LogLevel.Info, "Info");
        logger.Log(LogLevel.Error, "Error");

        var errors = await logger.GetEntriesAsync(LogLevel.Error);
        Assert.Single(errors);
        Assert.Equal("Error", errors[0].Message);
    }

    [Fact]
    public async Task TelemetryService_RecordsMetrics()
    {
        var telemetry = new TelemetryService();
        
        telemetry.RecordMetric("operation.duration", 150.5);
        telemetry.RecordMetric("operation.duration", 200.0);
        telemetry.IncrementCounter("operations.total");
        telemetry.IncrementCounter("operations.failed");

        var metrics = telemetry.GetMetrics();

        Assert.Equal(2, metrics.GetValues("operation.duration").Count);
        Assert.Equal(175.25, metrics.GetAverage("operation.duration"));
        Assert.Equal(1, metrics.GetCounter("operations.total"));
        Assert.Equal(1, metrics.GetCounter("operations.failed"));
    }

    [Fact]
    public async Task CompositeLogger_LogsToMultipleSinks()
    {
        var fileLogger = new FileLogger(Path.Combine(_testDirectory, "composite.log"));
        var memoryLogger = new InMemoryLogger();
        var composite = new CompositeLogger(fileLogger, memoryLogger);

        await composite.LogAsync(LogLevel.Info, "Composite test");

        var fileContent = await File.ReadAllTextAsync(Path.Combine(_testDirectory, "composite.log"));
        var memoryEntries = await memoryLogger.GetEntriesAsync();

        Assert.Contains("Composite test", fileContent);
        Assert.Single(memoryEntries);
    }
}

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

public class FileLogger : ILogger
    {
        private readonly string _filePath;
        private readonly SemaphoreSlim _lock = new(1, 1);

        public FileLogger(string filePath)
        {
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
            await _lock.WaitAsync();
            try
            {
                await File.AppendAllTextAsync(_filePath, entry);
            }
            finally
            {
                _lock.Release();
            }
        }

        public async Task LogAsync(LogLevel level, string message, Exception exception)
        {
            var entry = $"{DateTime.UtcNow:yyyy-MM-dd HH:mm:ss.fff} [{level}] {message} - {exception}{Environment.NewLine}";
            await _lock.WaitAsync();
            try
            {
                await File.AppendAllTextAsync(_filePath, entry);
            }
            finally
            {
                _lock.Release();
            }
        }
    }

public class InMemoryLogger : ILogger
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
        await _lock.WaitAsync();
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

public class CompositeLogger : ILogger
{
    private readonly ILogger[] _loggers;

    public CompositeLogger(params ILogger[] loggers)
    {
        _loggers = loggers ?? throw new ArgumentNullException(nameof(loggers));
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
        foreach (var logger in _loggers) await logger.LogAsync(level, message);
    }

    public async Task LogAsync(LogLevel level, string message, Exception exception)
    {
        foreach (var logger in _loggers) await logger.LogAsync(level, message, exception);
    }
}

public class TelemetryService
{
    private readonly Dictionary<string, List<double>> _metrics = new();
    private readonly Dictionary<string, long> _counters = new();
    private readonly object _lock = new();

    public void RecordMetric(string name, double value)
    {
        lock (_lock)
        {
            if (!_metrics.ContainsKey(name)) _metrics[name] = new List<double>();
            _metrics[name].Add(value);
        }
    }

    public void IncrementCounter(string name, long increment = 1)
    {
        lock (_lock)
        {
            if (!_counters.ContainsKey(name)) _counters[name] = 0;
            _counters[name] += increment;
        }
    }

    public long GetCounter(string name)
    {
        lock (_lock) return _counters.TryGetValue(name, out var v) ? v : 0;
    }

    public IReadOnlyList<double> GetValues(string name)
    {
        lock (_lock) return _metrics.TryGetValue(name, out var v) ? v.ToList() : Array.Empty<double>();
    }

    public double GetAverage(string name)
    {
        lock (_lock)
        {
            if (!_metrics.TryGetValue(name, out var v) || v.Count == 0) return 0;
            return v.Average();
        }
    }

    public TelemetrySnapshot GetMetrics()
    {
        lock (_lock)
        {
            return new TelemetrySnapshot(
                new Dictionary<string, List<double>>(_metrics.ToDictionary(k => k.Key, v => v.Value.ToList())),
                new Dictionary<string, long>(_counters));
        }
    }
}

public record TelemetrySnapshot
{
    public IReadOnlyDictionary<string, IReadOnlyList<double>> Metrics { get; init; }
    public IReadOnlyDictionary<string, long> Counters { get; init; }

    public TelemetrySnapshot(
        Dictionary<string, List<double>> metrics,
        Dictionary<string, long> counters)
    {
        Metrics = metrics.ToDictionary(k => k.Key, v => (IReadOnlyList<double>)v.Value.ToList());
        Counters = counters.ToDictionary(k => k.Key, v => v.Value);
    }

    public IReadOnlyList<double> GetValues(string name) => Metrics.TryGetValue(name, out var v) ? v : Array.Empty<double>();
    public double GetAverage(string name) => Metrics.TryGetValue(name, out var v) && v.Count > 0 ? v.Average() : 0;
    public long GetCounter(string name) => Counters.TryGetValue(name, out var v) ? v : 0;
}