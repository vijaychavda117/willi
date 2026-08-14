using System;
using System.Collections.Generic;

namespace WilliAIEditorPro.Services;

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