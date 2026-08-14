using System;

namespace WilliAIEditorPro.Services;

public struct ValueArray<T>
{
    private T[] _array;
    private int _count;

    public ValueArray(int capacity)
    {
        if (capacity < 0) throw new ArgumentOutOfRangeException(nameof(capacity));
        _array = new T[capacity];
        _count = 0;
    }

    public int Count => _count;

    public void Add(T item)
    {
        if (_count == _array.Length) Array.Resize(ref _array, _array.Length == 0 ? 4 : _array.Length * 2);
        _array[_count++] = item;
    }

    public T this[int index]
    {
        get
        {
            if (index < 0 || index >= _count) throw new IndexOutOfRangeException();
            return _array[index];
        }
        set
        {
            if (index < 0 || index >= _count) throw new IndexOutOfRangeException();
            _array[index] = value;
        }
    }

    public ReadOnlySpan<T> AsSpan() => _array.AsSpan(0, _count);
    public void Clear() => _count = 0;
}