using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using WilliAIEditorPro.Core.Models;
using WilliAIEditorPro.Core.Services;

namespace WilliAIEditorPro.Services;

public sealed class FfmpegService : IFfmpegService
{
    private string? _ffmpegPath;
    private string? _ffprobePath;
    private bool _availabilityChecked;

    public bool IsAvailable { get; private set; }

    public async Task<bool> CheckAvailabilityAsync()
    {
        if (_availabilityChecked)
            return IsAvailable;

        _ffmpegPath = await FindExecutableAsync("ffmpeg");
        _ffprobePath = await FindExecutableAsync("ffprobe");

        IsAvailable = !string.IsNullOrEmpty(_ffmpegPath) && !string.IsNullOrEmpty(_ffprobePath);
        _availabilityChecked = true;

        return IsAvailable;
    }

    private async Task<string?> FindExecutableAsync(string name)
    {
        var paths = new[]
        {
            Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "ffmpeg", $"{name}.exe"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "ffmpeg", "bin", $"{name}.exe"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "ffmpeg", "bin", $"{name}.exe"),
        };

        foreach (var path in paths)
        {
            if (File.Exists(path))
                return path;
        }

        try
        {
            var psi = new ProcessStartInfo("where", name)
            {
                RedirectStandardOutput = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };
            using var proc = Process.Start(psi);
            if (proc != null)
            {
                await proc.WaitForExitAsync();
                if (proc.ExitCode == 0)
                {
                    var output = await proc.StandardOutput.ReadToEndAsync();
                    var firstLine = output.Split('\n')[0].Trim();
                    if (File.Exists(firstLine))
                        return firstLine;
                }
            }
        }
        catch { }

        return null;
    }

    public async Task<FfmpegProbeResult> ProbeAsync(string filePath)
    {
        if (!File.Exists(filePath))
            throw new FileNotFoundException($"Media file not found: {filePath}");

        await CheckAvailabilityAsync();
        if (!IsAvailable || _ffprobePath == null)
            throw new InvalidOperationException("FFprobe not available");

        var args = $"-v error -select_streams v:0 -show_entries stream=width,height,r_frame_rate,codec_name -show_entries format=duration,bit_rate -of csv=p=0 \"{filePath}\"";
        
        var result = await RunProcessAsync(_ffprobePath, args);
        
        var probeResult = new FfmpegProbeResult();
        var parts = result.Split(',');
        
        if (parts.Length >= 5)
        {
            if (int.TryParse(parts[0], out var w)) probeResult.Width = w;
            if (int.TryParse(parts[1], out var h)) probeResult.Height = h;
            if (double.TryParse(parts[2].Split('/')[0], out var num) && 
                double.TryParse(parts[2].Split('/')[1], out var den) && den > 0)
                probeResult.FrameRate = num / den;
            probeResult.VideoCodec = parts[3];
            
            if (double.TryParse(parts[4], out var dur))
                probeResult.Duration = TimeSpan.FromSeconds(dur);
        }
        
        if (parts.Length > 5 && long.TryParse(parts[5], out var br))
            probeResult.Bitrate = br;

        return probeResult;
    }

    public async Task<bool> RenderProjectAsync(Project project, string outputPath, RenderSettings settings, IProgress<double>? progress = null)
    {
        await CheckAvailabilityAsync();
        if (!IsAvailable || _ffmpegPath == null)
            throw new InvalidOperationException("FFmpeg not available");

        var filterComplex = GenerateFilterComplex(project, settings);
        var tempFilterFile = Path.GetTempFileName() + ".txt";
        
        try
        {
            await File.WriteAllTextAsync(tempFilterFile, filterComplex);
            
            var args = $"-y -filter_complex_script \"{tempFilterFile}\" " +
                       $"-c:v {settings.VideoCodec} -preset {settings.Preset} " +
                       $"-b:v {settings.VideoBitrate} -pix_fmt {settings.PixelFormat} " +
                       $"-c:a {settings.AudioCodec} -b:a {settings.AudioBitrate} " +
                       $"-r {settings.FrameRate} -s {settings.Width}x{settings.Height} " +
                       $"-f {settings.OutputFormat} \"{outputPath}\"";
            
            var success = await RunProcessWithProgressAsync(_ffmpegPath, args, progress);
            return success;
        }
        finally
        {
            if (File.Exists(tempFilterFile))
                File.Delete(tempFilterFile);
        }
    }

    public string GenerateFilterComplex(Project project, RenderSettings settings)
    {
        var sb = new StringBuilder();
        var videoTracks = project.Tracks.Where(t => t.Type == TrackType.Video && t.IsEnabled).ToList();
        var audioTracks = project.Tracks.Where(t => t.Type == TrackType.Audio && t.IsEnabled).ToList();
        
        int videoInputIndex = 0;
        int audioInputIndex = 0;
        var videoLabels = new List<string>();
        var audioLabels = new List<string>();

        foreach (var track in videoTracks)
        {
            foreach (var clip in track.Clips.OrderBy(c => c.TimelineStart))
            {
                var label = $"v{videoInputIndex}";
                videoLabels.Add(label);
                
                var startSec = clip.TimelineStart.TotalSeconds;
                var durSec = clip.Duration.TotalSeconds;
                
                sb.AppendLine($"[{label}]trim=start={startSec}:duration={durSec},setpts=PTS-STARTPTS[{label}out];");
                videoInputIndex++;
            }
        }

        foreach (var track in audioTracks)
        {
            foreach (var clip in track.Clips.OrderBy(c => c.TimelineStart))
            {
                var label = $"a{audioInputIndex}";
                audioLabels.Add(label);
                
                var startSec = clip.TimelineStart.TotalSeconds;
                var durSec = clip.Duration.TotalSeconds;
                
                sb.AppendLine($"[{label}]atrim=start={startSec}:duration={durSec},asetpts=PTS-STARTPTS[{label}out];");
                audioInputIndex++;
            }
        }

        if (videoLabels.Count > 0)
        {
            var concatInputs = string.Join("", videoLabels.Select(l => $"[{l}out]"));
            sb.AppendLine($"{concatInputs}concat=n={videoLabels.Count}:v=1:a=0[video_out];");
        }
        else
        {
            sb.AppendLine($"color=black:size={settings.Width}x{settings.Height}:rate={settings.FrameRate}[video_out];");
        }

        if (audioLabels.Count > 0)
        {
            var concatInputs = string.Join("", audioLabels.Select(l => $"[{l}out]"));
            sb.AppendLine($"{concatInputs}concat=n={audioLabels.Count}:v=0:a=1[audio_out];");
        }
        else
        {
            sb.AppendLine($"anullsrc=r=44100:cl=stereo[audio_out];");
        }

        return sb.ToString();
    }

    private async Task<string> RunProcessAsync(string fileName, string arguments)
    {
        var psi = new ProcessStartInfo(fileName, arguments)
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8
        };

        using var proc = Process.Start(psi);
        if (proc == null)
            throw new InvalidOperationException($"Failed to start process: {fileName}");

        await proc.WaitForExitAsync();
        
        var output = await proc.StandardOutput.ReadToEndAsync();
        var error = await proc.StandardError.ReadToEndAsync();

        if (proc.ExitCode != 0)
            throw new InvalidOperationException($"FFmpeg error (exit code {proc.ExitCode}): {error}");

        return output;
    }

    private async Task<bool> RunProcessWithProgressAsync(string fileName, string arguments, IProgress<double>? progress)
    {
        var psi = new ProcessStartInfo(fileName, arguments)
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8
        };

        using var proc = Process.Start(psi);
        if (proc == null)
            throw new InvalidOperationException($"Failed to start process: {fileName}");

        var errorBuilder = new StringBuilder();
        
        proc.ErrorDataReceived += (_, e) =>
        {
            if (!string.IsNullOrEmpty(e.Data))
            {
                errorBuilder.AppendLine(e.Data);
                ParseProgress(e.Data, progress);
            }
        };
        
        proc.BeginErrorReadLine();
        await proc.WaitForExitAsync();
        
        var error = errorBuilder.ToString();
        
        if (proc.ExitCode != 0)
            throw new InvalidOperationException($"FFmpeg error (exit code {proc.ExitCode}): {error}");

        progress?.Report(1.0);
        return true;
    }

    private void ParseProgress(string line, IProgress<double>? progress)
    {
        if (line.Contains("time="))
        {
            try
            {
                var timeIndex = line.IndexOf("time=");
                var timeStr = line.Substring(timeIndex + 5, 11);
                if (TimeSpan.TryParse(timeStr, out var currentTime))
                {
                    // We don't know total duration here, but we can report relative progress
                    progress?.Report(Math.Min(currentTime.TotalSeconds / 100.0, 1.0));
                }
            }
            catch { }
        }
    }
}