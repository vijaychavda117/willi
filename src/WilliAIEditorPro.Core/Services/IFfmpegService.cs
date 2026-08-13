using System;
using System.Threading.Tasks;
using WilliAIEditorPro.Core.Models;

namespace WilliAIEditorPro.Core.Services;

public interface IFfmpegService
{
    bool IsAvailable { get; }
    Task<bool> CheckAvailabilityAsync();
    Task<FfmpegProbeResult> ProbeAsync(string filePath);
    Task<bool> RenderProjectAsync(Project project, string outputPath, RenderSettings settings, IProgress<double>? progress = null);
    string GenerateFilterComplex(Project project, RenderSettings settings);
}

public sealed class FfmpegProbeResult
{
    public TimeSpan Duration { get; set; }
    public int Width { get; set; }
    public int Height { get; set; }
    public double FrameRate { get; set; }
    public string VideoCodec { get; set; } = string.Empty;
    public string AudioCodec { get; set; } = string.Empty;
    public long Bitrate { get; set; }
}

public sealed class RenderSettings
{
    public int Width { get; set; } = 1920;
    public int Height { get; set; } = 1080;
    public int FrameRate { get; set; } = 30;
    public string VideoCodec { get; set; } = "libx264";
    public string AudioCodec { get; set; } = "aac";
    public int VideoBitrate { get; set; } = 8000000;
    public int AudioBitrate { get; set; } = 128000;
    public string Preset { get; set; } = "medium";
    public string PixelFormat { get; set; } = "yuv420p";
    public string OutputFormat { get; set; } = "mp4";
}