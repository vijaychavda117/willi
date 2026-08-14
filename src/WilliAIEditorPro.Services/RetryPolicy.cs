using System;
using System.Threading.Tasks;

namespace WilliAIEditorPro.Services;

public sealed class RetryPolicy
{
    public int MaxRetries { get; }
    public int BaseDelayMs { get; }

    public RetryPolicy(int maxRetries = 3, int baseDelayMs = 100)
    {
        if (maxRetries < 0) throw new ArgumentOutOfRangeException(nameof(maxRetries));
        if (baseDelayMs < 0) throw new ArgumentOutOfRangeException(nameof(baseDelayMs));

        MaxRetries = maxRetries;
        BaseDelayMs = baseDelayMs;
    }

    public async Task<T> ExecuteAsync<T>(Func<Task<T>> action)
    {
        ArgumentNullException.ThrowIfNull(action);

        Exception? lastException = null;

        for (int attempt = 0; attempt <= MaxRetries; attempt++)
        {
            try
            {
                return await action().ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                lastException = ex;
                if (attempt < MaxRetries)
                {
                    await Task.Delay(BaseDelayMs * (attempt + 1)).ConfigureAwait(false);
                }
            }
        }

        throw lastException!;
    }

    public async Task ExecuteAsync(Func<Task> action)
    {
        ArgumentNullException.ThrowIfNull(action);

        Exception? lastException = null;

        for (int attempt = 0; attempt <= MaxRetries; attempt++)
        {
            try
            {
                await action().ConfigureAwait(false);
                return;
            }
            catch (Exception ex)
            {
                lastException = ex;
                if (attempt < MaxRetries)
                {
                    await Task.Delay(BaseDelayMs * (attempt + 1)).ConfigureAwait(false);
                }
            }
        }

        throw lastException!;
    }
}