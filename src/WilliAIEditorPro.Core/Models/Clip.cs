using System;

namespace WilliAIEditorPro.Core.Models;

public sealed class Clip
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public Guid MediaItemId { get; set; }
    public string Name { get; set; } = string.Empty;
    public TimeSpan TimelineStart { get; set; }
    public TimeSpan SourceStart { get; set; }
    public TimeSpan Duration { get; set; }
    public int TrackIndex { get; set; }
    public double Volume { get; set; } = 1.0;
    public double Speed { get; set; } = 1.0;
    public bool IsEnabled { get; set; } = true;
    public Transition? IncomingTransition { get; set; }
    public Transition? OutgoingTransition { get; set; }
    public ColorAdjustment ColorAdjustment { get; set; } = ColorAdjustment.Default;
}