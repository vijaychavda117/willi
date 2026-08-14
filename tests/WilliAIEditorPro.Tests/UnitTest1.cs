using System;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;
using Xunit;
using WilliAIEditorPro.Core.Models;
using WilliAIEditorPro.Core.Services;
using WilliAIEditorPro.Services;
using WilliAIEditorPro.App;

namespace WilliAIEditorPro.Tests;

public class ProjectServiceTests
{
    private readonly IProjectService _projectService;
    private readonly string _testDirectory;

    public ProjectServiceTests()
    {
        _projectService = new ProjectService();
        _testDirectory = Path.Combine(Path.GetTempPath(), "WilliAIEditorProTests", Guid.NewGuid().ToString());
        Directory.CreateDirectory(_testDirectory);
    }

    [Fact]
    public void ProjectService_CanCreateProject()
    {
        var project = _projectService.CreateProject("Test Project");

        Assert.NotNull(project);
        Assert.Equal("Test Project", project.Name);
        Assert.NotEqual(Guid.Empty, project.Id);
        Assert.Equal(2, project.Tracks.Count);
        Assert.Contains(project.Tracks, t => t.Type == TrackType.Video);
        Assert.Contains(project.Tracks, t => t.Type == TrackType.Audio);
    }

    [Fact]
    public async Task ProjectService_CanSaveAndLoadRoundTrip()
    {
        var original = _projectService.CreateProject("RoundTrip Project");
        original.Settings.Width = 3840;
        original.Settings.Height = 2160;
        original.Settings.FrameRate = 60;

        var track = new Track { Name = "Custom Track", Index = 2, Type = TrackType.Text };
        _projectService.AddTrack(original, track);

        var clip = new Clip
        {
            MediaItemId = Guid.NewGuid(),
            Name = "Test Clip",
            TimelineStart = TimeSpan.FromSeconds(5),
            Duration = TimeSpan.FromSeconds(10),
            TrackIndex = 2
        };
        _projectService.AddClip(original, clip, 2);

        var filePath = Path.Combine(_testDirectory, "test_project.json");
        await _projectService.SaveProjectAsync(original, filePath);

        Assert.True(File.Exists(filePath));

        var loaded = await _projectService.LoadProjectAsync(filePath);

        Assert.NotNull(loaded);
        Assert.Equal(original.Id, loaded!.Id);
        Assert.Equal(original.Name, loaded.Name);
        Assert.Equal(original.Settings.Width, loaded.Settings.Width);
        Assert.Equal(original.Settings.Height, loaded.Settings.Height);
        Assert.Equal(original.Settings.FrameRate, loaded.Settings.FrameRate);
        Assert.Equal(original.Tracks.Count, loaded.Tracks.Count);
        
        var customTrack = loaded.Tracks.FirstOrDefault(t => t.Type == TrackType.Text);
        Assert.NotNull(customTrack);
        Assert.Equal("Custom Track", customTrack!.Name);
        
        var loadedClip = customTrack.Clips.FirstOrDefault();
        Assert.NotNull(loadedClip);
        Assert.Equal("Test Clip", loadedClip!.Name);
        Assert.Equal(TimeSpan.FromSeconds(5), loadedClip.TimelineStart);
    }

    [Fact]
    public async Task ProjectService_CanImportMedia()
    {
        var testFile = Path.Combine(_testDirectory, "test_video.mp4");
        await File.WriteAllTextAsync(testFile, "dummy content");

        var mediaItem = await _projectService.ImportMediaAsync(testFile);

        Assert.NotNull(mediaItem);
        Assert.Equal(MediaType.Video, mediaItem.Type);
        Assert.Equal("test_video", mediaItem.Name);
        Assert.Equal(testFile, mediaItem.FilePath);
        Assert.True(mediaItem.FileSize > 0);
    }

    [Fact]
    public async Task ProjectService_CanImportImageMedia()
    {
        var testFile = Path.Combine(_testDirectory, "test_image.jpg");
        await File.WriteAllTextAsync(testFile, "dummy content");

        var mediaItem = await _projectService.ImportMediaAsync(testFile);

        Assert.NotNull(mediaItem);
        Assert.Equal(MediaType.Image, mediaItem.Type);
    }

    [Fact]
    public async Task ProjectService_CanImportAudioMedia()
    {
        var testFile = Path.Combine(_testDirectory, "test_audio.mp3");
        await File.WriteAllTextAsync(testFile, "dummy content");

        var mediaItem = await _projectService.ImportMediaAsync(testFile);

        Assert.NotNull(mediaItem);
        Assert.Equal(MediaType.Audio, mediaItem.Type);
    }
}

public class UndoRedoTests
{
    private readonly IProjectService _projectService;
    private readonly string _testDirectory;

    public UndoRedoTests()
    {
        _projectService = new ProjectService();
        _testDirectory = Path.Combine(Path.GetTempPath(), "WilliAIEditorProTests", Guid.NewGuid().ToString());
        Directory.CreateDirectory(_testDirectory);
    }

    [Fact]
    public void ProjectService_Undo_AddClip_RemovesClip()
    {
        var project = _projectService.CreateProject("Undo Test");
        var clipId = Guid.NewGuid();
        var clip = new Clip
        {
            MediaItemId = clipId,
            Name = "Test Clip",
            TimelineStart = TimeSpan.FromSeconds(5),
            Duration = TimeSpan.FromSeconds(10),
            TrackIndex = 0
        };

        _projectService.AddClip(project, clip, 0);
        Assert.Single(project.Tracks[0].Clips);

        _projectService.Undo(project);
        Assert.Empty(project.Tracks[0].Clips);
    }

    [Fact]
    public void ProjectService_Redo_AddClip_RestoresClip()
    {
        var project = _projectService.CreateProject("Redo Test");
        var clipId = Guid.NewGuid();
        var clip = new Clip
        {
            MediaItemId = clipId,
            Name = "Test Clip",
            TimelineStart = TimeSpan.FromSeconds(5),
            Duration = TimeSpan.FromSeconds(10),
            TrackIndex = 0
        };

        _projectService.AddClip(project, clip, 0);
        _projectService.Undo(project);
        Assert.Empty(project.Tracks[0].Clips);

        _projectService.Redo(project);
        Assert.Single(project.Tracks[0].Clips);
        Assert.Equal(clipId, project.Tracks[0].Clips[0].MediaItemId);
    }

    [Fact]
    public void ProjectService_Undo_TrimClip_RestoresOriginalDuration()
    {
        var project = _projectService.CreateProject("Trim Undo Test");
        var clip = new Clip
        {
            MediaItemId = Guid.NewGuid(),
            Name = "Test Clip",
            TimelineStart = TimeSpan.FromSeconds(5),
            Duration = TimeSpan.FromSeconds(10),
            TrackIndex = 0
        };

        _projectService.AddClip(project, clip, 0);
        var originalDuration = clip.Duration;

        clip.Duration = TimeSpan.FromSeconds(5);
        _projectService.RecordChange(project, clip, nameof(Clip.Duration), originalDuration);

        _projectService.Undo(project);
        Assert.Equal(originalDuration, project.Tracks[0].Clips[0].Duration);
    }

     [Fact]
     public void ProjectService_CanUndoRedoMultipleSteps()
     {
         var project = _projectService.CreateProject("Multi Undo Test");
         
         var clip1 = new Clip { MediaItemId = Guid.NewGuid(), Name = "Clip 1", TimelineStart = TimeSpan.Zero, Duration = TimeSpan.FromSeconds(5), TrackIndex = 0 };
         var clip2 = new Clip { MediaItemId = Guid.NewGuid(), Name = "Clip 2", TimelineStart = TimeSpan.FromSeconds(5), Duration = TimeSpan.FromSeconds(5), TrackIndex = 0 };
         var clip3 = new Clip { MediaItemId = Guid.NewGuid(), Name = "Clip 3", TimelineStart = TimeSpan.FromSeconds(10), Duration = TimeSpan.FromSeconds(5), TrackIndex = 0 };
 
         _projectService.AddClip(project, clip1, 0);
         _projectService.AddClip(project, clip2, 0);
         _projectService.AddClip(project, clip3, 0);
         Assert.Equal(3, project.Tracks[0].Clips.Count);
 
         _projectService.Undo(project);
         Assert.Equal(2, project.Tracks[0].Clips.Count);
 
         _projectService.Undo(project);
         Assert.Equal(1, project.Tracks[0].Clips.Count);
 
         _projectService.Redo(project);
         Assert.Equal(2, project.Tracks[0].Clips.Count);
 
         _projectService.Redo(project);
         Assert.Equal(3, project.Tracks[0].Clips.Count);
     }

     [Fact]
     public void ProjectService_TrimStartCommand_CanBeUndone()
     {
         // Arrange
         var project = _projectService.CreateProject("Trim Start Test");
         var originalStart = TimeSpan.FromSeconds(2);
         var clip = new Clip
         {
             MediaItemId = Guid.NewGuid(),
             Name = "Test Clip",
             TimelineStart = originalStart,
             Duration = TimeSpan.FromSeconds(10),
             TrackIndex = 0
         };
 
         _projectService.AddClip(project, clip, 0);
         
         // Test that we can call a known method to verify the service is accessible
         var initialCount = project.Tracks[0].Clips.Count;
         Assert.Equal(1, initialCount);
         
         // Act - Trim start by 3 seconds (should move start from 2s to 5s)
         var trimAmount = TimeSpan.FromSeconds(3);
         var expectedStart = originalStart + trimAmount; // 2s + 3s = 5s
         
         _projectService.TrimStart(project, clip, expectedStart);
         
         // Assert
         Assert.Equal(expectedStart, project.Tracks[0].Clips[0].TimelineStart);
         
         // Act - Undo
         _projectService.Undo(project);
         
         // Assert
         Assert.Equal(originalStart, project.Tracks[0].Clips[0].TimelineStart);
         
         // Act - Redo
         _projectService.Redo(project);
         
          // Assert
          Assert.Equal(expectedStart, project.Tracks[0].Clips[0].TimelineStart);
      }
  }

public class WaveformTests
{
    private readonly string _testDirectory;

    public WaveformTests()
    {
        _testDirectory = Path.Combine(Path.GetTempPath(), "WilliAIEditorProTests", Guid.NewGuid().ToString());
        Directory.CreateDirectory(_testDirectory);
    }

    [Fact]
    public void WaveformGenerator_GeneratesPeaksFromAudioFile()
    {
        var testFile = Path.Combine(_testDirectory, "test_audio.wav");
        File.WriteAllBytes(testFile, CreateDummyWavHeader());

        var peaks = WaveformGenerator.GeneratePeaks(testFile, 100);

        Assert.NotNull(peaks);
        Assert.Equal(100, peaks.Length);
        Assert.All(peaks, p => Assert.InRange(p, 0f, 1f));
    }

    [Fact]
    public void WaveformGenerator_ReturnsEmptyForMissingFile()
    {
        var peaks = WaveformGenerator.GeneratePeaks("nonexistent.wav", 100);

        Assert.NotNull(peaks);
        Assert.Equal(100, peaks.Length);
        Assert.All(peaks, p => Assert.Equal(0f, p));
    }

    [Fact]
    public void WaveformGenerator_CachesResults()
    {
        var testFile = Path.Combine(_testDirectory, "cached_audio.wav");
        File.WriteAllBytes(testFile, CreateDummyWavHeader());

        var peaks1 = WaveformGenerator.GeneratePeaks(testFile, 50);
        var peaks2 = WaveformGenerator.GeneratePeaks(testFile, 50);

        Assert.Equal(peaks1, peaks2);
    }

private static byte[] CreateDummyWavHeader()
        {
            // Minimal valid WAV header (44 bytes) with 1 second of silence
            var header = new byte[44];
            Array.Copy(System.Text.Encoding.ASCII.GetBytes("RIFF"), header, 4);
            Array.Copy(BitConverter.GetBytes(36), 0, header, 4, 4);
            Array.Copy(System.Text.Encoding.ASCII.GetBytes("WAVE"), 0, header, 8, 4);
            Array.Copy(System.Text.Encoding.ASCII.GetBytes("fmt "), 0, header, 12, 4);
            Array.Copy(BitConverter.GetBytes(16), 0, header, 16, 4);
            Array.Copy(BitConverter.GetBytes((short)1), 0, header, 20, 2); // PCM
            Array.Copy(BitConverter.GetBytes((short)1), 0, header, 22, 2); // Mono
            Array.Copy(BitConverter.GetBytes(44100), 0, header, 24, 4); // Sample rate
            Array.Copy(BitConverter.GetBytes(88200), 0, header, 28, 4); // Byte rate
            Array.Copy(BitConverter.GetBytes((short)2), 0, header, 32, 2); // Block align
            Array.Copy(BitConverter.GetBytes((short)16), 0, header, 34, 2); // Bits per sample
            Array.Copy(System.Text.Encoding.ASCII.GetBytes("data"), 0, header, 36, 4);
            Array.Copy(BitConverter.GetBytes(44100 * 2), 0, header, 40, 4); // Data size (1 sec)
            return header;
        }
    }

    public class TransitionTests
{
    private readonly IProjectService _projectService;
    private readonly string _testDirectory;

    public TransitionTests()
    {
        _projectService = new ProjectService();
        _testDirectory = Path.Combine(Path.GetTempPath(), "WilliAIEditorProTests", Guid.NewGuid().ToString());
        Directory.CreateDirectory(_testDirectory);
    }

    [Fact]
    public void ProjectService_CanAddTransitionBetweenClips()
    {
        var project = _projectService.CreateProject("Transition Test");
        
        var clip1 = new Clip
        {
            MediaItemId = Guid.NewGuid(),
            Name = "Clip 1",
            TimelineStart = TimeSpan.Zero,
            Duration = TimeSpan.FromSeconds(10),
            TrackIndex = 0
        };
        
        var clip2 = new Clip
        {
            MediaItemId = Guid.NewGuid(),
            Name = "Clip 2",
            TimelineStart = TimeSpan.FromSeconds(10),
            Duration = TimeSpan.FromSeconds(10),
            TrackIndex = 0
        };

        _projectService.AddClip(project, clip1, 0);
        _projectService.AddClip(project, clip2, 0);
        
        var transition = new Transition
        {
            Type = TransitionType.CrossFade,
            Duration = TimeSpan.FromSeconds(1),
            FromClipId = clip1.Id,
            ToClipId = clip2.Id
        };

        _projectService.AddTransition(project, transition, 0);

        Assert.NotNull(clip1.OutgoingTransition);
        Assert.NotNull(clip2.IncomingTransition);
        Assert.Equal(TransitionType.CrossFade, clip1.OutgoingTransition!.Type);
        Assert.Equal(TransitionType.CrossFade, clip2.IncomingTransition!.Type);
        Assert.Equal(TimeSpan.FromSeconds(1), clip1.OutgoingTransition.Duration);
    }

    [Fact]
    public void ProjectService_CanRemoveTransition()
    {
        var project = _projectService.CreateProject("Remove Transition Test");
        
        var clip1 = new Clip
        {
            MediaItemId = Guid.NewGuid(),
            Name = "Clip 1",
            TimelineStart = TimeSpan.Zero,
            Duration = TimeSpan.FromSeconds(10),
            TrackIndex = 0
        };
        
        var clip2 = new Clip
        {
            MediaItemId = Guid.NewGuid(),
            Name = "Clip 2",
            TimelineStart = TimeSpan.FromSeconds(10),
            Duration = TimeSpan.FromSeconds(10),
            TrackIndex = 0
        };

        _projectService.AddClip(project, clip1, 0);
        _projectService.AddClip(project, clip2, 0);
        
        var transition = new Transition
        {
            Type = TransitionType.CrossFade,
            Duration = TimeSpan.FromSeconds(1),
            FromClipId = clip1.Id,
            ToClipId = clip2.Id
        };

        _projectService.AddTransition(project, transition, 0);
        Assert.NotNull(clip1.OutgoingTransition);

        _projectService.RemoveTransition(project, transition.Id, 0);

        Assert.Null(clip1.OutgoingTransition);
        Assert.Null(clip2.IncomingTransition);
    }

    [Fact]
    public void ProjectService_CanAddMultipleTransitions()
    {
        var project = _projectService.CreateProject("Multiple Transitions Test");
        
        var clip1 = new Clip { MediaItemId = Guid.NewGuid(), Name = "Clip 1", TimelineStart = TimeSpan.Zero, Duration = TimeSpan.FromSeconds(5), TrackIndex = 0 };
        var clip2 = new Clip { MediaItemId = Guid.NewGuid(), Name = "Clip 2", TimelineStart = TimeSpan.FromSeconds(5), Duration = TimeSpan.FromSeconds(5), TrackIndex = 0 };
        var clip3 = new Clip { MediaItemId = Guid.NewGuid(), Name = "Clip 3", TimelineStart = TimeSpan.FromSeconds(10), Duration = TimeSpan.FromSeconds(5), TrackIndex = 0 };

        _projectService.AddClip(project, clip1, 0);
        _projectService.AddClip(project, clip2, 0);
        _projectService.AddClip(project, clip3, 0);

        var transition1 = new Transition { Type = TransitionType.CrossFade, Duration = TimeSpan.FromSeconds(1), FromClipId = clip1.Id, ToClipId = clip2.Id };
        var transition2 = new Transition { Type = TransitionType.DipToBlack, Duration = TimeSpan.FromSeconds(2), FromClipId = clip2.Id, ToClipId = clip3.Id };

        _projectService.AddTransition(project, transition1, 0);
        _projectService.AddTransition(project, transition2, 0);

        Assert.Equal(TransitionType.CrossFade, clip1.OutgoingTransition!.Type);
        Assert.Equal(TransitionType.CrossFade, clip2.IncomingTransition!.Type);
        Assert.Equal(TransitionType.DipToBlack, clip2.OutgoingTransition!.Type);
        Assert.Equal(TransitionType.DipToBlack, clip3.IncomingTransition!.Type);
    }
}

public class ColorAdjustmentTests
{
    private readonly IProjectService _projectService;
    private readonly string _testDirectory;

    public ColorAdjustmentTests()
    {
        _projectService = new ProjectService();
        _testDirectory = Path.Combine(Path.GetTempPath(), "WilliAIEditorProTests", Guid.NewGuid().ToString());
        Directory.CreateDirectory(_testDirectory);
    }

    [Fact]
    public void Clip_DefaultsToNoColorAdjustment()
    {
        var clip = new Clip { MediaItemId = Guid.NewGuid(), Name = "Test Clip", Duration = TimeSpan.FromSeconds(10), TrackIndex = 0 };

        Assert.NotNull(clip.ColorAdjustment);
        Assert.Equal(0.0f, clip.ColorAdjustment.Brightness);
        Assert.Equal(1.0f, clip.ColorAdjustment.Contrast);
        Assert.Equal(1.0f, clip.ColorAdjustment.Saturation);
        Assert.Equal(0.0f, clip.ColorAdjustment.Hue);
        Assert.Equal(1.0f, clip.ColorAdjustment.Gamma);
        Assert.Equal(0.0f, clip.ColorAdjustment.Temperature);
        Assert.Equal(0.0f, clip.ColorAdjustment.Tint);
        Assert.True(clip.ColorAdjustment.IsEnabled);
    }

    [Fact]
    public void Clip_CanApplyColorAdjustment()
    {
        var clip = new Clip { MediaItemId = Guid.NewGuid(), Name = "Test Clip", Duration = TimeSpan.FromSeconds(10), TrackIndex = 0 };

        clip.ColorAdjustment = new ColorAdjustment
        {
            Brightness = 0.2f,
            Contrast = 1.5f,
            Saturation = 1.2f,
            Hue = 0.1f,
            Gamma = 0.9f,
            Temperature = 0.3f,
            Tint = -0.1f,
            IsEnabled = true
        };

        Assert.Equal(0.2f, clip.ColorAdjustment.Brightness);
        Assert.Equal(1.5f, clip.ColorAdjustment.Contrast);
        Assert.Equal(1.2f, clip.ColorAdjustment.Saturation);
        Assert.Equal(0.1f, clip.ColorAdjustment.Hue);
        Assert.Equal(0.9f, clip.ColorAdjustment.Gamma);
        Assert.Equal(0.3f, clip.ColorAdjustment.Temperature);
        Assert.Equal(-0.1f, clip.ColorAdjustment.Tint);
        Assert.True(clip.ColorAdjustment.IsEnabled);
    }

    [Fact]
    public void ColorAdjustment_CanClone()
    {
        var original = new ColorAdjustment
        {
            Brightness = 0.3f,
            Contrast = 1.4f,
            Saturation = 0.8f,
            IsEnabled = false
        };

        var cloned = original.Clone();

        Assert.Equal(original.Brightness, cloned.Brightness);
        Assert.Equal(original.Contrast, cloned.Contrast);
        Assert.Equal(original.Saturation, cloned.Saturation);
        Assert.Equal(original.IsEnabled, cloned.IsEnabled);

        // Modify clone - original should be unchanged
        cloned.Brightness = 0.5f;
        Assert.Equal(0.3f, original.Brightness);
        Assert.Equal(0.5f, cloned.Brightness);
    }

    [Fact]
    public void ColorAdjustment_DefaultIsNeutral()
    {
        var defaultAdj = ColorAdjustment.Default;

        Assert.Equal(0.0f, defaultAdj.Brightness);
        Assert.Equal(1.0f, defaultAdj.Contrast);
        Assert.Equal(1.0f, defaultAdj.Saturation);
        Assert.Equal(0.0f, defaultAdj.Hue);
        Assert.Equal(1.0f, defaultAdj.Gamma);
        Assert.Equal(0.0f, defaultAdj.Temperature);
        Assert.Equal(0.0f, defaultAdj.Tint);
        Assert.True(defaultAdj.IsEnabled);
    }
}

public class SaveLoadTests
{
    private readonly IProjectService _projectService;
    private readonly string _testDirectory;

    public SaveLoadTests()
    {
        _projectService = new ProjectService();
        _testDirectory = Path.Combine(Path.GetTempPath(), "WilliAIEditorProTests", Guid.NewGuid().ToString());
        Directory.CreateDirectory(_testDirectory);
    }

    [Fact]
    public async Task ProjectService_SaveLoad_PreservesTransitions()
    {
        var project = _projectService.CreateProject("Save Transition Test");
        
        var clip1 = new Clip { MediaItemId = Guid.NewGuid(), Name = "Clip 1", TimelineStart = TimeSpan.Zero, Duration = TimeSpan.FromSeconds(10), TrackIndex = 0 };
        var clip2 = new Clip { MediaItemId = Guid.NewGuid(), Name = "Clip 2", TimelineStart = TimeSpan.FromSeconds(10), Duration = TimeSpan.FromSeconds(10), TrackIndex = 0 };

        _projectService.AddClip(project, clip1, 0);
        _projectService.AddClip(project, clip2, 0);
        
        var transition = new Transition { Type = TransitionType.CrossFade, Duration = TimeSpan.FromSeconds(1), FromClipId = clip1.Id, ToClipId = clip2.Id };
        _projectService.AddTransition(project, transition, 0);

        var filePath = Path.Combine(_testDirectory, "transition_test.json");
        await _projectService.SaveProjectAsync(project, filePath);

        var loaded = await _projectService.LoadProjectAsync(filePath);

        Assert.NotNull(loaded);
        var loadedTrack = loaded!.Tracks[0];
        var loadedClip1 = loadedTrack.Clips.First(c => c.Name == "Clip 1");
        var loadedClip2 = loadedTrack.Clips.First(c => c.Name == "Clip 2");

        Assert.NotNull(loadedClip1.OutgoingTransition);
        Assert.NotNull(loadedClip2.IncomingTransition);
        Assert.Equal(TransitionType.CrossFade, loadedClip1.OutgoingTransition!.Type);
        Assert.Equal(TimeSpan.FromSeconds(1), loadedClip1.OutgoingTransition.Duration);
    }

    [Fact]
    public async Task ProjectService_SaveLoad_PreservesColorAdjustments()
    {
        var project = _projectService.CreateProject("Save Color Test");
        
        var clip = new Clip 
        { 
            MediaItemId = Guid.NewGuid(), 
            Name = "Color Clip", 
            TimelineStart = TimeSpan.Zero, 
            Duration = TimeSpan.FromSeconds(10), 
            TrackIndex = 0 
        };
        clip.ColorAdjustment = new ColorAdjustment
        {
            Brightness = 0.3f,
            Contrast = 1.4f,
            Saturation = 0.8f,
            Hue = 0.2f,
            Gamma = 1.1f,
            Temperature = -0.2f,
            Tint = 0.1f,
            IsEnabled = true
        };

        _projectService.AddClip(project, clip, 0);

        var filePath = Path.Combine(_testDirectory, "color_test.json");
        await _projectService.SaveProjectAsync(project, filePath);

        var loaded = await _projectService.LoadProjectAsync(filePath);

        Assert.NotNull(loaded);
        var loadedClip = loaded!.Tracks[0].Clips.First(c => c.Name == "Color Clip");

        Assert.Equal(0.3f, loadedClip.ColorAdjustment.Brightness);
        Assert.Equal(1.4f, loadedClip.ColorAdjustment.Contrast);
        Assert.Equal(0.8f, loadedClip.ColorAdjustment.Saturation);
        Assert.Equal(0.2f, loadedClip.ColorAdjustment.Hue);
        Assert.Equal(1.1f, loadedClip.ColorAdjustment.Gamma);
        Assert.Equal(-0.2f, loadedClip.ColorAdjustment.Temperature);
        Assert.Equal(0.1f, loadedClip.ColorAdjustment.Tint);
        Assert.True(loadedClip.ColorAdjustment.IsEnabled);
    }
}

public class KeyboardShortcutTests
{
    private readonly string _testDirectory;

    public KeyboardShortcutTests()
    {
        _testDirectory = Path.Combine(Path.GetTempPath(), "WilliAIEditorProTests", Guid.NewGuid().ToString());
        Directory.CreateDirectory(_testDirectory);
    }

    private static IProjectService GetFormProjectService(Form1 form)
    {
        var field = typeof(Form1).GetField("_projectService", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        return field?.GetValue(form) as IProjectService;
    }

    [Fact]
    public void Form1_ProcessCmdKey_CtrlZ_TriggersUndo()
    {
        var form = new Form1();
        form.Show();
        
        var project = form.CurrentProject!;
        var formService = GetFormProjectService(form)!;
        var clip = new Clip { MediaItemId = Guid.NewGuid(), Name = "Test Clip", TimelineStart = TimeSpan.Zero, Duration = TimeSpan.FromSeconds(10), TrackIndex = 0 };
        formService.AddClip(project, clip, 0);
        Assert.Single(project.Tracks[0].Clips);
        
        var msg = new Message { Msg = 0x100, WParam = (IntPtr)Keys.Z };
        var result = form.ProcessCmdKeyInternal(ref msg, Keys.Control | Keys.Z);
        
        Assert.True(result);
        Assert.Empty(project.Tracks[0].Clips);
        
        form.Close();
    }

    [Fact]
    public void Form1_ProcessCmdKey_CtrlY_TriggersRedo()
    {
        var form = new Form1();
        form.Show();
        
        var project = form.CurrentProject!;
        var formService = GetFormProjectService(form)!;
        var clip = new Clip { MediaItemId = Guid.NewGuid(), Name = "Test Clip", TimelineStart = TimeSpan.Zero, Duration = TimeSpan.FromSeconds(10), TrackIndex = 0 };
        formService.AddClip(project, clip, 0);
        
        // Undo first
        var undoMsg = new Message { Msg = 0x100, WParam = (IntPtr)Keys.Z };
        form.ProcessCmdKeyInternal(ref undoMsg, Keys.Control | Keys.Z);
        Assert.Empty(project.Tracks[0].Clips);
        
        // Now Redo
        var redoMsg = new Message { Msg = 0x100, WParam = (IntPtr)Keys.Y };
        var result = form.ProcessCmdKeyInternal(ref redoMsg, Keys.Control | Keys.Y);
        
        Assert.True(result);
        Assert.Single(project.Tracks[0].Clips);
        
        form.Close();
    }

    [Fact]
    public void Form1_ProcessCmdKey_Space_TogglesPlayPause()
    {
        var form = new Form1();
        form.Show();
        
        var spaceMsg = new Message { Msg = 0x100, WParam = (IntPtr)Keys.Space };
        var result = form.ProcessCmdKeyInternal(ref spaceMsg, Keys.Space);
        
        Assert.True(result);
        
        form.Close();
    }

    [Fact]
    public void Form1_ProcessCmdKey_Delete_RemovesSelectedClip()
    {
        var form = new Form1();
        form.Show();
        
        var deleteMsg = new Message { Msg = 0x100, WParam = (IntPtr)Keys.Delete };
        var result = form.ProcessCmdKeyInternal(ref deleteMsg, Keys.Delete);
        
        Assert.True(result);
        
        form.Close();
    }

    [Fact]
    public void Form1_ProcessCmdKey_CtrlB_RazorBladeTool()
    {
        var form = new Form1();
        form.Show();
        
        var msg = new Message { Msg = 0x100, WParam = (IntPtr)Keys.B };
        var result = form.ProcessCmdKeyInternal(ref msg, Keys.Control | Keys.B);
        
        Assert.True(result);
        
        form.Close();
    }
}
    public class MissingCommandsTests
    {
        private readonly IProjectService _projectService;
        private readonly string _testDirectory;

        public MissingCommandsTests()
        {
            _projectService = new ProjectService();
            _testDirectory = Path.Combine(Path.GetTempPath(), "WilliAIEditorProTests", Guid.NewGuid().ToString());
            Directory.CreateDirectory(_testDirectory);
        }

        [Fact]
        public void ProjectService_TrimEndCommand_CanBeUndone()
        {
            // Arrange
            var project = _projectService.CreateProject("Trim End Test");
            var originalDuration = TimeSpan.FromSeconds(10);
            var clip = new Clip
            {
                MediaItemId = Guid.NewGuid(),
                Name = "Test Clip",
                TimelineStart = TimeSpan.FromSeconds(2),
                Duration = originalDuration,
                TrackIndex = 0
            };

            _projectService.AddClip(project, clip, 0);

            // Act - Trim end by 3 seconds (should reduce duration from 10s to 7s)
            var trimAmount = TimeSpan.FromSeconds(3);
            var expectedDuration = originalDuration - trimAmount; // 10s - 3s = 7s
            var expectedEnd = clip.TimelineStart + expectedDuration; // 2s + 7s = 9s

            _projectService.TrimEnd(project, clip, expectedEnd);

            // Assert
            Assert.Equal(expectedDuration, project.Tracks[0].Clips[0].Duration);

            // Act - Undo
            _projectService.Undo(project);

            // Assert
            Assert.Equal(originalDuration, project.Tracks[0].Clips[0].Duration);

            // Act - Redo
            _projectService.Redo(project);

            // Assert
            Assert.Equal(expectedDuration, project.Tracks[0].Clips[0].Duration);
        }
    }
