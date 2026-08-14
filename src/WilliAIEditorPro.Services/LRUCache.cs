using System;
using System.Collections.Generic;

namespace WilliAIEditorPro.Services;

public sealed class LRUCache<TKey, TValue> where TKey : notnull
{
    private readonly int _capacity;
    private readonly Dictionary<TKey, LinkedListNode<CacheEntry>> _map;
    private readonly LinkedList<CacheEntry> _list;
    private readonly object _lock = new();

    private sealed class CacheEntry
    {
        public TKey Key { get; set; } = default!;
        public TValue Value { get; set; } = default!;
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

    public void Clear()
    {
        lock (_lock)
        {
            _map.Clear();
            _list.Clear();
        }
    }
}