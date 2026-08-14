using System;

namespace WilliAIEditorPro.Services;

public sealed class GlobalExceptionHandler
{
    public event EventHandler<ExceptionEventArgs>? ExceptionOccurred;

    public void HandleException(Exception exception)
    {
        ArgumentNullException.ThrowIfNull(exception);
        ExceptionOccurred?.Invoke(this, new ExceptionEventArgs(exception));
    }

    public void HandleException(Exception exception, string context)
    {
        ArgumentNullException.ThrowIfNull(exception);
        ExceptionOccurred?.Invoke(this, new ExceptionEventArgs(exception, context));
    }

    public async Task<T> TryAsync<T>(Func<Task<T>> action, T fallback = default!)
    {
        try
        {
            return await action().ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            HandleException(ex);
            return fallback;
        }
    }

    public async Task TryAsync(Func<Task> action)
    {
        try
        {
            await action().ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            HandleException(ex);
        }
    }
}

public sealed class ExceptionEventArgs : EventArgs
{
    public Exception Exception { get; }
    public string? Context { get; }
    public DateTime Timestamp { get; }

    public ExceptionEventArgs(Exception exception)
    {
        Exception = exception;
        Timestamp = DateTime.UtcNow;
    }

    public ExceptionEventArgs(Exception exception, string context)
    {
        Exception = exception;
        Context = context;
        Timestamp = DateTime.UtcNow;
    }
}