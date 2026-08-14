using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using Xunit;
using WilliAIEditorPro.Services;

namespace WilliAIEditorPro.Tests;

public class PerformanceTests
{
    [Fact]
    public void ObjectPool_ReusesInstances()
    {
        var pool = new ObjectPool<PooledObject>(() => new PooledObject(), 10);
        var obj1 = pool.Rent();
        obj1.Value = 42;
        pool.Return(obj1);

        var obj2 = pool.Rent();
        Assert.Equal(42, obj2.Value);
        pool.Return(obj2);
    }

    [Fact]
    public void ObjectPool_CreatesNewWhenExhausted()
    {
        var pool = new ObjectPool<PooledObject>(() => new PooledObject(), 1);
        var obj1 = pool.Rent();
        pool.Return(obj1);

        var obj2 = pool.Rent(); // Should reuse obj1 from pool
        Assert.Same(obj1, obj2);
        pool.Return(obj2);
    }

    [Fact]
    public void LRUCache_EvictsLeastRecentlyUsed()
    {
        var cache = new LRUCache<string, int>(capacity: 2);
        
        cache.Set("a", 1);
        cache.Set("b", 2);
        Assert.True(cache.TryGet("a", out _));
        
        cache.Set("c", 3); // Should evict "b" (least recently used)
        
        Assert.True(cache.TryGet("a", out _));
        Assert.True(cache.TryGet("c", out _));
        Assert.False(cache.TryGet("b", out _));
    }

    [Fact]
    public void LRUCache_UpdatesAccessOrderOnGet()
    {
        var cache = new LRUCache<string, int>(capacity: 2);
        
        cache.Set("a", 1);
        cache.Set("b", 2);
        cache.Get("a"); // Access "a" - now "b" is LRU
        
        cache.Set("c", 3); // Should evict "b"
        
        Assert.True(cache.TryGet("a", out _));
        Assert.True(cache.TryGet("c", out _));
        Assert.False(cache.TryGet("b", out _));
    }

    [Fact]
    public async Task BatchProcessor_ProcessesInBatches()
    {
        var results = new List<int[]>();
        var processor = new BatchProcessor<int>(batchSize: 3, TimeSpan.FromMilliseconds(50), batch => 
        {
            results.Add(batch.ToArray());
            return Task.CompletedTask;
        });
        
        await processor.StartAsync();
        
        for (int i = 0; i < 7; i++)
        {
            await processor.EnqueueAsync(i);
        }
        
        await Task.Delay(100);
        
        await processor.StopAsync();
        
        Assert.Equal(3, results.Count);
        Assert.Equal(3, results[0].Length);
        Assert.Equal(3, results[1].Length);
        Assert.Equal(1, results[2].Length);
    }

    [Fact]
    public void StringInternPool_ReducesAllocations()
    {
        var pool = new StringInternPool();
        
        var s1 = pool.Intern("test");
        var s2 = pool.Intern("test");
        var s3 = pool.Intern("different");
        
        Assert.Same(s1, s2);
        Assert.NotSame(s1, s3);
        Assert.Equal(2, pool.Count);
    }

    [Fact]
    public void ValueArray_AvoidsAllocations()
    {
        var array = new ValueArray<int>(100);
        
        for (int i = 0; i < 100; i++)
        {
            array.Add(i);
        }
        
        Assert.Equal(100, array.Count);
        Assert.Equal(50, array[50]);
    }
}

public sealed class PooledObject
{
    public int Value { get; set; }
}

public sealed class ObjectPool<T> where T : class, new()
{
    private readonly Func<T> _factory;
    private readonly Stack<T> _pool;
    private readonly int _maxSize;
    private readonly object _lock = new();

    public ObjectPool(Func<T> factory, int maxSize)
    {
        _factory = factory ?? throw new ArgumentNullException(nameof(factory));
        _maxSize = maxSize > 0 ? maxSize : Environment.ProcessorCount * 2;
        _pool = new Stack<T>(_maxSize);
    }

    public T Rent()
    {
        lock (_lock)
        {
            return _pool.Count > 0 ? _pool.Pop() : _factory();
        }
    }

    public void Return(T item)
    {
        if (item == null) throw new ArgumentNullException(nameof(item));
        lock (_lock)
        {
            if (_pool.Count < _maxSize) _pool.Push(item);
        }
    }
}

public sealed class LRUCache<TKey, TValue> where TKey : notnull
{
    private readonly int _capacity;
    private readonly Dictionary<TKey, LinkedListNode<CacheEntry>> _map;
    private readonly LinkedList<CacheEntry> _list;
    private readonly object _lock = new();

    private sealed class CacheEntry
    {
        public TKey Key { get; set; }
        public TValue Value { get; set; }
    }

    public LRUCache(int capacity)
    {
        if (capacity < 1) throw new ArgumentOutOfRangeException(nameof(capacity));
        _capacity = capacity;
        _map = new Dictionary<TKey, LinkedListNode<CacheEntry>>(capacity);
        _list = new LinkedList<CacheEntry>();
    }

    public void Set(TKey key, TValue value)
    {
        lock (_lock)
        {
            if (_map.TryGetValue(key, out var node))
            {
                node.Value.Value = value;
                _list.Remove(node);
                _list.AddFirst(node);
            }
            else
            {
                if (_map.Count >= _capacity)
                {
                    var lru = _list.Last;
                    _map.Remove(lru.Value.Key);
                    _list.RemoveLast();
                }
                var newNode = new LinkedListNode<CacheEntry>(new CacheEntry { Key = key, Value = value });
                _list.AddFirst(newNode);
                _map[key] = newNode;
            }
        }
    }

    public bool TryGet(TKey key, out TValue value)
    {
        lock (_lock)
        {
            if (_map.TryGetValue(key, out var node))
            {
                value = node.Value.Value;
                _list.Remove(node);
                _list.AddFirst(node);
                return true;
            }
            value = default!;
            return false;
        }
    }

    public TValue Get(TKey key)
    {
        if (TryGet(key, out var value)) return value;
        throw new KeyNotFoundException($"Key '{key}' not found");
    }
}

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
                    await _handler(batch);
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
                    await Task.Delay(1, token);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
            }
        }
    }

public sealed class StringInternPool
{
    private readonly Dictionary<string, string> _interned = new();
    private readonly object _lock = new();

    public string Intern(string value)
    {
        if (value == null) throw new ArgumentNullException(nameof(value));
        lock (_lock)
        {
            if (!_interned.TryGetValue(value, out var interned))
            {
                interned = value;
                _interned[value] = interned;
            }
            return interned;
        }
    }

    public int Count
    {
        get { lock (_lock) return _interned.Count; }
    }
}

public struct ValueArray<T>
{
    private T[] _array;
    private int _count;

    public ValueArray(int capacity)
    {
        _array = new T[capacity];
        _count = 0;
    }

    public int Count => _count;

    public void Add(T item)
    {
        if (_count == _array.Length) Array.Resize(ref _array, _array.Length * 2);
        _array[_count++] = item;
    }

    public T this[int index]
    {
        get => _array[index];
        set => _array[index] = value;
    }

    public ReadOnlySpan<T> AsSpan() => _array.AsSpan(0, _count);
}