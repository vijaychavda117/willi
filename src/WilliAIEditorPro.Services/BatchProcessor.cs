using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;

namespace WilliAIEditorPro.Services;

public sealed class BatchProcessor<T>
{
    private readonly int _batchSize;
    private readonly TimeSpan _maxWait;
    private readonly Queue<T> _queue = new();
    private readonly object _lock = new();
    private readonly Func<IReadOnlyList<T>, Task> _handler;
    private Task? _processingTask;
    private CancellationTokenSource? _cts;
    private bool _stopping;

    public BatchProcessor(int batchSize, TimeSpan maxWait, Func<IReadOnlyList<T>, Task> handler)
    {
        _batchSize = batchSize > 0 ? batchSize : 100;
        _maxWait = maxWait;
        _handler = handler ?? throw new ArgumentNullException(nameof(handler));
    }

    public async Task StartAsync()
    {
        _cts = new CancellationTokenSource();
        _processingTask = ProcessAsync(_cts.Token);
    }

    public async Task EnqueueAsync(T item)
    {
        lock (_lock)
        {
            _queue.Enqueue(item);
        }
    }

    public async Task StopAsync()
    {
        _stopping = true;
        _cts?.Cancel();
        if (_processingTask != null)
        {
            await _processingTask;
        }
    }

    private async Task ProcessAsync(CancellationToken token)
    {
        var batch = new List<T>(_batchSize);
        var sw = Stopwatch.StartNew();

        while (!token.IsCancellationRequested)
        {
            lock (_lock)
            {
                while (_queue.Count > 0 && batch.Count < _batchSize)
                {
                    batch.Add(_queue.Dequeue());
                }
            }

            if (batch.Count > 0)
            {
                await _handler(batch).ConfigureAwait(false);
                batch.Clear();
                sw.Restart();
            }
            else if (_stopping)
            {
                break;
            }
            else if (sw.Elapsed >= _maxWait)
            {
                sw.Restart();
            }

            try
            {
                await Task.Delay(1, token).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }
}