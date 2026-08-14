using System;
using System.Collections.Generic;

namespace WilliAIEditorPro.Services;

public sealed class ObjectPool<T> where T : class
{
    private readonly Func<T> _factory;
    private readonly Stack<T> _pool;
    private readonly int _maxSize;
    private readonly object _lock = new();

    public ObjectPool(Func<T> factory, int maxSize = 0)
    {
        _factory = factory ?? throw new ArgumentNullException(nameof(factory));
        _maxSize = maxSize > 0 ? maxSize : Environment.ProcessorCount * 2;
        _pool = new Stack<T>(_maxSize);
    }

    public T Rent()
    {
        lock (_lock)
        {
            return _pool.Count > 0 ? _pool.Pop() : Activator.CreateInstance<T>();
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