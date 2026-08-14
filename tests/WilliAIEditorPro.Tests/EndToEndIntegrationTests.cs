using System;
using System.IO;
using System.Threading.Tasks;
using Xunit;
using WilliAIEditorPro.Core.Models;
using WilliAIEditorPro.Core.Services;
using WilliAIEditorPro.Services;

namespace WilliAIEditorPro.Tests;

public class EndToEndIntegrationTests
{
    private readonly string _testDirectory;
    private readonly IProjectService _projectService;

    public EndToEndIntegrationTests()
    {
        _projectService = new ProjectService();
        _testDirectory = Path.Combine(Path.GetTempPath(), "WilliAIEditorProE2E", Guid.NewGuid().ToString());
        Directory.CreateDirectory(_testDirectory);
    }

    [Fact]
    public async Task FullProjectLifecycle_CreateImportAddSplitTrimSaveLoad_StateMatches()
    {
        // 1. Create project
        var project = _projectService.CreateProject("E2E Test Project");
        Assert.NotNull(project);
        Assert.Equal("E2E Test Project", project.Name);

        // 2. Import media (simulate with dummy files)
        var videoFile = Path.Combine(_testDirectory, "test_video.mp4");
        var audioFile = Path.Combine(_testDirectory, "test_audio.mp3");
        await File.WriteAllTextAsync(videoFile, "dummy video");
        await File.WriteAllTextAsync(audioFile, "dummy audio");

        var videoMedia = await _projectService.ImportMediaAsync(videoFile);
        var audioMedia = await _projectService.ImportMediaAsync(audioFile);

        Assert.NotNull(videoMedia);
        Assert.NotNull(audioMedia);
        Assert.Equal(MediaType.Video, videoMedia.Type);
        Assert.Equal(MediaType.Audio, audioMedia.Type);

        // 3. Add track (project already has Video and Audio tracks by default)
        Assert.Equal(2, project.Tracks.Count);
        var videoTrack = project.Tracks.First(t => t.Type == TrackType.Video);
        var audioTrack = project.Tracks.First(t => t.Type == TrackType.Audio);

        // 4. Add clip to timeline
        var videoClip = new Clip
        {
            MediaItemId = videoMedia.Id,
            Name = "Test Video Clip",
            TimelineStart = TimeSpan.FromSeconds(0),
            Duration = TimeSpan.FromSeconds(30),
            TrackIndex = 0
        };
        _projectService.AddClip(project, videoClip, 0);

        var audioClip = new Clip
        {
            MediaItemId = audioMedia.Id,
            Name = "Test Audio Clip",
            TimelineStart = TimeSpan.FromSeconds(0),
            Duration = TimeSpan.FromSeconds(30),
            TrackIndex = 1
        };
        _projectService.AddClip(project, audioClip, 1);

        Assert.Single(videoTrack.Clips);
        Assert.Single(audioTrack.Clips);

        // 5. Split clip at 10 seconds
        _projectService.SplitClip(project, videoClip, TimeSpan.FromSeconds(10));
        Assert.Equal(2, videoTrack.Clips.Count);

        var firstPart = videoTrack.Clips.First(c => c.TimelineStart == TimeSpan.Zero);
        var secondPart = videoTrack.Clips.First(c => c.TimelineStart == TimeSpan.FromSeconds(10));

        Assert.Equal(TimeSpan.FromSeconds(10), firstPart.Duration);
        Assert.Equal(TimeSpan.FromSeconds(20), secondPart.Duration);

        // 6. Trim first part (trim 2 seconds from start)
        var originalFirstDuration = firstPart.Duration;
        firstPart.TimelineStart = TimeSpan.FromSeconds(2);
        firstPart.Duration = originalFirstDuration - TimeSpan.FromSeconds(2);
        _projectService.RecordChange(project, firstPart, nameof(Clip.TimelineStart), TimeSpan.Zero);
        _projectService.RecordChange(project, firstPart, nameof(Clip.Duration), originalFirstDuration);

        Assert.Equal(TimeSpan.FromSeconds(8), firstPart.Duration);
        Assert.Equal(TimeSpan.FromSeconds(2), firstPart.TimelineStart);

        // 7. Add transition between split parts
        var transition = new Transition
        {
            Type = TransitionType.CrossFade,
            Duration = TimeSpan.FromSeconds(1),
            FromClipId = firstPart.Id,
            ToClipId = secondPart.Id
        };
        _projectService.AddTransition(project, transition, 0);

        Assert.NotNull(firstPart.OutgoingTransition);
        Assert.NotNull(secondPart.IncomingTransition);
        Assert.Equal(TransitionType.CrossFade, firstPart.OutgoingTransition!.Type);

        // 8. Add color adjustment to first clip
        firstPart.ColorAdjustment = new ColorAdjustment
        {
            Brightness = 0.1f,
            Contrast = 1.2f,
            Saturation = 1.1f,
            IsEnabled = true
        };

        // 9. Save project
        var filePath = Path.Combine(_testDirectory, "e2e_project.json");
        await _projectService.SaveProjectAsync(project, filePath);
        Assert.True(File.Exists(filePath));

        // 10. Reopen project
        var loaded = await _projectService.LoadProjectAsync(filePath);
        Assert.NotNull(loaded);

        // 11. Assert timeline state matches
        Assert.Equal(project.Id, loaded!.Id);
        Assert.Equal(project.Name, loaded.Name);
        Assert.Equal(project.Tracks.Count, loaded.Tracks.Count);

        var loadedVideoTrack = loaded.Tracks.First(t => t.Type == TrackType.Video);
        var loadedAudioTrack = loaded.Tracks.First(t => t.Type == TrackType.Audio);

        // Should have 2 video clips (split) + 1 audio clip
        Assert.Equal(2, loadedVideoTrack.Clips.Count);
        Assert.Single(loadedAudioTrack.Clips);

        var loadedFirstPart = loadedVideoTrack.Clips.First(c => c.TimelineStart == TimeSpan.FromSeconds(2));
        var loadedSecondPart = loadedVideoTrack.Clips.First(c => c.TimelineStart == TimeSpan.FromSeconds(10));

        // Verify split preserved
        Assert.Equal(TimeSpan.FromSeconds(8), loadedFirstPart.Duration);
        Assert.Equal(TimeSpan.FromSeconds(20), loadedSecondPart.Duration);

        // Verify transition preserved
        Assert.NotNull(loadedFirstPart.OutgoingTransition);
        Assert.NotNull(loadedSecondPart.IncomingTransition);
        Assert.Equal(TransitionType.CrossFade, loadedFirstPart.OutgoingTransition!.Type);
        Assert.Equal(TimeSpan.FromSeconds(1), loadedFirstPart.OutgoingTransition.Duration);

        // Verify color adjustment preserved
        Assert.NotNull(loadedFirstPart.ColorAdjustment);
        Assert.True(loadedFirstPart.ColorAdjustment.IsEnabled);
        Assert.Equal(0.1f, loadedFirstPart.ColorAdjustment.Brightness);
        Assert.Equal(1.2f, loadedFirstPart.ColorAdjustment.Contrast);
        Assert.Equal(1.1f, loadedFirstPart.ColorAdjustment.Saturation);

        // Verify audio clip preserved
        var loadedAudioClip = loadedAudioTrack.Clips.First();
        Assert.Equal("Test Audio Clip", loadedAudioClip.Name);
        Assert.Equal(TimeSpan.FromSeconds(30), loadedAudioClip.Duration);
    }
}