using Microsoft.Extensions.Logging.Abstractions;
using NinePins.Desktop.Infrastructure;

namespace NinePins.Tests.Desktop;

public sealed class AppSettingsTests : IDisposable
{
    private readonly string _directory = Directory.CreateTempSubdirectory("NinePins.Tests.").FullName;

    private string SettingsFile => Path.Combine(_directory, "settings.json");

    public void Dispose() => Directory.Delete(_directory, recursive: true);

    [Fact]
    public void Load_AfterSave_SameSettings()
    {
        var settings = new AppSettings
        {
            UILanguage = "de-DE",
            IsLiveScoreDark = true,
            MainWindow = new WindowPlacement(10, 20, 1280.5, 800, IsMaximized: false),
            LiveScoreWindow = new WindowPlacement(-1920, 0, 1600, 900, IsMaximized: true),
        };

        settings.Save(SettingsFile, NullLogger<AppSettings>.Instance);
        var loaded = Load();

        Assert.Equivalent(settings, loaded, strict: true);
    }

    [Fact]
    public void Load_FileMissing_Defaults()
    {
        AssertDefaults(Load());
    }

    [Theory]
    [InlineData("")]
    [InlineData("null")]
    [InlineData("{ \"uiLanguage\": \"de")]
    [InlineData("{ \"mainWindow\": 5 }")]
    public void Load_InvalidFile_Defaults(string content)
    {
        File.WriteAllText(SettingsFile, content);

        AssertDefaults(Load());
    }

    [Fact]
    public void Save_FileCannotBeWritten_DoesNotThrow()
    {
        // a folder with the name of the file
        Directory.CreateDirectory(SettingsFile);

        new AppSettings().Save(SettingsFile, NullLogger<AppSettings>.Instance);

        Assert.False(File.Exists(SettingsFile));
    }

    private static void AssertDefaults(AppSettings settings) =>
        Assert.Equivalent(new AppSettings(), settings, strict: true);

    private AppSettings Load() => AppSettings.Load(SettingsFile, NullLogger<AppSettings>.Instance);
}
