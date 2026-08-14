using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace WilliAIEditorPro.Services;

public sealed class TelemetryService
{
    private readonly Dictionary<string, List<double>> _metrics = new();
    private readonly Dictionary<string, long> _counters = new();
    private readonly object _lock = new();

    public void RecordMetric(string name, double value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        lock (_lock)
        {
            if (!_metrics.ContainsKey(name)) _metrics[name] = new List<double>();
            _metrics[name].Add(value);
        }
    }

    public void IncrementCounter(string name, long increment = 1)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        lock (_lock)
        {
            if (!_counters.ContainsKey(name)) _counters[name] = 0;
            _counters[name] += increment;
        }
    }

    public long GetCounter(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        lock (_lock) return _counters.TryGetValue(name, out var v) ? v : 0;
    }

    public IReadOnlyList<double> GetValues(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        lock (_lock) return _metrics.TryGetValue(name, out var v) ? v.ToList() : Array.Empty<double>();
    }

    public double GetAverage(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        lock (_lock)
        {
            if (!_metrics.TryGetValue(name, out var v) || v.Count == 0) return 0;
            return v.Average();
        }
    }

    public TelemetrySnapshot GetSnapshot()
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
        Metrics = new ReadOnlyDictionary<string, IReadOnlyList<double>>(
            metrics.ToDictionary(k => k.Key, v => (IReadOnlyList<double>)v.Value.ToList()));
        Counters = new ReadOnlyDictionary<string, long>(counters);
    }

    public IReadOnlyList<double> GetValues(string name) => Metrics.TryGetValue(name, out var v) ? v : Array.Empty<double>();
    public double GetAverage(string name) => Metrics.TryGetValue(name, out var v) && v.Count > 0 ? v.Average() : 0;
    public long GetCounter(string name) => Counters.TryGetValue(name, out var v) ? v : 0;
}