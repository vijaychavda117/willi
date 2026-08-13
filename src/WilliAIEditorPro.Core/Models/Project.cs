using System;
using System.Collections.Generic;

namespace WilliAIEditorPro.Core.Models;

public sealed class Project
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public string Name { get; set; } = string.Empty;
    public string FilePath { get; set; } = string.Empty;
    public DateTime CreatedAt { get; init; } = DateTime.UtcNow;
    public DateTime ModifiedAt { get; set; } = DateTime.UtcNow;
    public List<Track> Tracks { get; init; } = new();
    public ProjectSettings Settings { get; init; } = new();
}

public sealed class ProjectSettings
{
    public int FrameRate { get; set; } = 30;
    public int Width { get; set; } = 1920;
    public int Height { get; set; } = 1080;
    public TimeSpan Duration { get; set; } = TimeSpan.Zero;
}