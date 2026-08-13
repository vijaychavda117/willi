using System;

namespace WilliAIEditorPro.Core.Models;

public enum TransitionType
{
    None,
    CrossFade,
    DipToBlack,
    DipToWhite,
    SlideLeft,
    SlideRight,
    PushLeft,
    PushRight,
    Zoom,
    Wipe
}

public sealed class Transition
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public TransitionType Type { get; set; } = TransitionType.CrossFade;
    public TimeSpan Duration { get; set; } = TimeSpan.FromSeconds(1);
    public Guid FromClipId { get; set; }
    public Guid ToClipId { get; set; }
    public double Progress { get; set; } = 0.0; // 0.0 to 1.0 for animation
}