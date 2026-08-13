using System;

namespace WilliAIEditorPro.Core.Models;

public sealed class MediaItem
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public string Name { get; set; } = string.Empty;
    public string FilePath { get; set; } = string.Empty;
    public MediaType Type { get; set; }
    public TimeSpan Duration { get; set; }
    public long FileSize { get; set; }
    public DateTime ImportedAt { get; init; } = DateTime.UtcNow;
    public MediaMetadata Metadata { get; init; } = new();
}

public enum MediaType
{
    Video,
    Audio,
    Image
}

public sealed class MediaMetadata
{
    public int Width { get; set; }
    public int Height { get; set; }
    public int FrameRate { get; set; }
    public int AudioChannels { get; set; }
    public int SampleRate { get; set; }
    public string Codec { get; set; } = string.Empty;
}