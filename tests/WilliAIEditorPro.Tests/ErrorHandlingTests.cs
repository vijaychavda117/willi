using System;
using System.Threading.Tasks;
using Xunit;
using WilliAIEditorPro.Services;

namespace WilliAIEditorPro.Tests;

public class ErrorHandlingTests
{
    [Fact]
    public async Task RetryPolicy_ExecutesSuccessfullyOnFirstTry()
    {
        var policy = new RetryPolicy(maxRetries: 3, baseDelayMs: 10);
        int attempts = 0;

        var result = await policy.ExecuteAsync(async () =>
        {
            attempts++;
            return "success";
        });

        Assert.Equal("success", result);
        Assert.Equal(1, attempts);
    }

    [Fact]
    public async Task RetryPolicy_RetriesOnTransientFailure()
    {
        var policy = new RetryPolicy(maxRetries: 3, baseDelayMs: 10);
        int attempts = 0;

        var result = await policy.ExecuteAsync(async () =>
        {
            attempts++;
            if (attempts < 2) throw new InvalidOperationException("Transient error");
            return "success";
        });

        Assert.Equal("success", result);
        Assert.Equal(2, attempts);
    }

    [Fact]
    public async Task RetryPolicy_ThrowsAfterMaxRetries()
    {
        var policy = new RetryPolicy(maxRetries: 2, baseDelayMs: 5);
        int attempts = 0;

        await Assert.ThrowsAsync<InvalidOperationException>(async () =>
        {
            await policy.ExecuteAsync<string>(async () =>
            {
                attempts++;
                throw new InvalidOperationException("Permanent error");
            });
        });

        Assert.Equal(3, attempts); // initial + 2 retries
    }

    [Fact]
    public void CircuitBreaker_OpensAfterThreshold()
    {
        var breaker = new CircuitBreaker(failureThreshold: 3, timeoutMs: 1000);
        
        for (int i = 0; i < 3; i++)
        {
            breaker.RecordFailure();
        }

        Assert.True(breaker.IsOpen);
    }

    [Fact]
    public void CircuitBreaker_ClosesAfterSuccess()
    {
        var breaker = new CircuitBreaker(failureThreshold: 3, timeoutMs: 1000);
        
        breaker.RecordFailure();
        breaker.RecordFailure();
        breaker.RecordSuccess();

        Assert.False(breaker.IsOpen);
        Assert.Equal(0, breaker.FailureCount);
    }

    [Fact]
    public void GlobalExceptionHandler_CatchesUnhandledExceptions()
    {
        var handler = new GlobalExceptionHandler();
        var caughtException = (Exception?)null;
        
        handler.ExceptionOccurred += (_, e) => caughtException = e.Exception;

        handler.HandleException(new InvalidOperationException("Test error"));

        Assert.NotNull(caughtException);
        Assert.Equal("Test error", caughtException!.Message);
    }
}

public class RetryPolicy
{
    public int MaxRetries { get; }
    public int BaseDelayMs { get; }

    public RetryPolicy(int maxRetries = 3, int baseDelayMs = 100)
    {
        MaxRetries = maxRetries;
        BaseDelayMs = baseDelayMs;
    }

    public async Task<T> ExecuteAsync<T>(Func<Task<T>> action)
    {
        Exception? lastException = null;
        
        for (int attempt = 0; attempt <= MaxRetries; attempt++)
        {
            try
            {
                return await action();
            }
            catch (Exception ex)
            {
                lastException = ex;
                if (attempt < MaxRetries)
                {
                    await Task.Delay(BaseDelayMs * (attempt + 1));
                }
            }
        }

        throw lastException!;
    }
}

public class CircuitBreaker
{
    private readonly int _failureThreshold;
    private readonly int _timeoutMs;
    private int _failureCount;
    private DateTime _lastFailureTime;
    private CircuitState _state = CircuitState.Closed;

    public CircuitBreaker(int failureThreshold = 5, int timeoutMs = 30000)
    {
        _failureThreshold = failureThreshold;
        _timeoutMs = timeoutMs;
    }

    public bool IsOpen => _state == CircuitState.Open;
    public int FailureCount => _failureCount;

    public void RecordFailure()
    {
        _failureCount++;
        _lastFailureTime = DateTime.UtcNow;
        
        if (_failureCount >= _failureThreshold)
        {
            _state = CircuitState.Open;
        }
    }

    public void RecordSuccess()
    {
        _failureCount = 0;
        _state = CircuitState.Closed;
    }
}

public enum CircuitState { Closed, Open, HalfOpen }

public class GlobalExceptionHandler
{
    public event EventHandler<ExceptionEventArgs>? ExceptionOccurred;

    public void HandleException(Exception exception)
    {
        ExceptionOccurred?.Invoke(this, new ExceptionEventArgs(exception));
    }
}

public class ExceptionEventArgs : EventArgs
{
    public Exception Exception { get; }

    public ExceptionEventArgs(Exception exception)
    {
        Exception = exception;
    }
}