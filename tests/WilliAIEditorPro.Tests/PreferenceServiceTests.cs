using System;
using System.IO;
using System.Threading.Tasks;
using Xunit;
using WilliAIEditorPro.Services;

namespace WilliAIEditorPro.Tests;

public class PreferenceServiceTests
{
    private readonly string _testDirectory;

    public PreferenceServiceTests()
    {
        _testDirectory = Path.Combine(Path.GetTempPath(), "WilliAIEditorProTests", Guid.NewGuid().ToString());
        Directory.CreateDirectory(_testDirectory);
    }

    [Fact]
    public async Task PreferenceService_CanSaveAndLoadPreferences()
    {
        var service = new PreferenceService(_testDirectory);
        
        var prefs = new UserPreferences
        {
            Theme = "Dark",
            WindowWidth = 1280,
            WindowHeight = 720,
            RecentProjects = new[] { "project1.json", "project2.json" }
        };

        await service.SaveAsync(prefs);

        var loaded = await service.LoadAsync();

        Assert.NotNull(loaded);
        Assert.Equal("Dark", loaded.Theme);
        Assert.Equal(1280, loaded.WindowWidth);
        Assert.Equal(720, loaded.WindowHeight);
        Assert.Equal(2, loaded.RecentProjects.Length);
        Assert.Contains("project1.json", loaded.RecentProjects);
    }

    [Fact]
    public async Task PreferenceService_ReturnsDefaultsWhenNoFile()
    {
        var service = new PreferenceService(Path.Combine(_testDirectory, "empty"));

        var loaded = await service.LoadAsync();

        Assert.NotNull(loaded);
        Assert.Equal("Light", loaded.Theme); // default
        Assert.Equal(1920, loaded.WindowWidth); // default
        Assert.Equal(1080, loaded.WindowHeight); // default
        Assert.Empty(loaded.RecentProjects);
    }
}