using System;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;
using WilliAIEditorPro.Core.Models;

namespace WilliAIEditorPro.Services;

public sealed class PreferenceService
{
    private readonly string _preferencesPath;

    public PreferenceService(string preferencesDirectory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(preferencesDirectory);
        Directory.CreateDirectory(preferencesDirectory);
        _preferencesPath = Path.Combine(preferencesDirectory, "preferences.json");
    }

    public async Task<UserPreferences> LoadAsync()
    {
        if (!File.Exists(_preferencesPath))
        {
            return UserPreferences.Default;
        }

        try
        {
            var json = await File.ReadAllTextAsync(_preferencesPath);
            var prefs = JsonSerializer.Deserialize<UserPreferences>(json);
            return prefs ?? UserPreferences.Default;
        }
        catch
        {
            return UserPreferences.Default;
        }
    }

    public async Task SaveAsync(UserPreferences preferences)
    {
        ArgumentNullException.ThrowIfNull(preferences);
        var json = JsonSerializer.Serialize(preferences, new JsonSerializerOptions { WriteIndented = true });
        await File.WriteAllTextAsync(_preferencesPath, json);
    }
}

public sealed record UserPreferences
{
    public static UserPreferences Default => new();

    public string Theme { get; init; } = "Light";
    public int WindowWidth { get; init; } = 1920;
    public int WindowHeight { get; init; } = 1080;
    public string[] RecentProjects { get; init; } = Array.Empty<string>();
}