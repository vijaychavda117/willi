using System;
using System.Threading;

namespace WilliAIEditorPro.Services;

public sealed class CircuitBreaker
{
    private readonly int _failureThreshold;
    private readonly int _timeoutMs;
    private int _failureCount;
    private DateTime _lastFailureTime;
    private CircuitState _state = CircuitState.Closed;
    private readonly object _lock = new();

    public CircuitBreaker(int failureThreshold = 5, int timeoutMs = 30000)
    {
        if (failureThreshold < 1) throw new ArgumentOutOfRangeException(nameof(failureThreshold));
        if (timeoutMs < 1) throw new ArgumentOutOfRangeException(nameof(timeoutMs));

        _failureThreshold = failureThreshold;
        _timeoutMs = timeoutMs;
    }

    public bool IsOpen
    {
        get
        {
            lock (_lock)
            {
                if (_state == CircuitState.Open)
                {
                    if ((DateTime.UtcNow - _lastFailureTime).TotalMilliseconds >= _timeoutMs)
                    {
                        _state = CircuitState.HalfOpen;
                        return false;
                    }
                    return true;
                }
                return false;
            }
        }
    }

    public CircuitState State
    {
        get
        {
            lock (_lock) return _state;
        }
    }

    public int FailureCount
    {
        get { lock (_lock) return _failureCount; }
    }

    public void RecordFailure()
    {
        lock (_lock)
        {
            _failureCount++;
            _lastFailureTime = DateTime.UtcNow;

            if (_failureCount >= _failureThreshold)
            {
                _state = CircuitState.Open;
            }
        }
    }

    public void RecordSuccess()
    {
        lock (_lock)
        {
            _failureCount = 0;
            _state = CircuitState.Closed;
        }
    }

    public void Reset()
    {
        lock (_lock)
        {
            _failureCount = 0;
            _state = CircuitState.Closed;
        }
    }

    public async Task<T> ExecuteAsync<T>(Func<Task<T>> action)
    {
        ArgumentNullException.ThrowIfNull(action);

        if (IsOpen)
        {
            throw new InvalidOperationException("Circuit breaker is open");
        }

        try
        {
            var result = await action().ConfigureAwait(false);
            RecordSuccess();
            return result;
        }
        catch (Exception)
        {
            RecordFailure();
            throw;
        }
    }

    public async Task ExecuteAsync(Func<Task> action)
    {
        ArgumentNullException.ThrowIfNull(action);

        if (IsOpen)
        {
            throw new InvalidOperationException("Circuit breaker is open");
        }

        try
        {
            await action().ConfigureAwait(false);
            RecordSuccess();
        }
        catch (Exception)
        {
            RecordFailure();
            throw;
        }
    }
}

public enum CircuitState
{
    Closed,
    Open,
    HalfOpen
}