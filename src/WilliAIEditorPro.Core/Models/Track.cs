using System;
using System.Collections.Generic;

namespace WilliAIEditorPro.Core.Models;

public sealed class Track
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public string Name { get; set; } = string.Empty;
    public int Index { get; set; }
    public TrackType Type { get; set; } = TrackType.Video;
    public bool IsEnabled { get; set; } = true;
    public bool IsLocked { get; set; } = false;
    public List<Clip> Clips { get; init; } = new();
}

public enum TrackType
{
    Video,
    Audio,
    Text,
    Effect
}