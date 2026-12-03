using AwesomeAssertions;
using Cadran.Launcher.Backups;
using Cadran.Launcher.Configuration;

namespace Cadran.Launcher.Tests.Configuration;

public sealed class InMemoryLauncherConfigurationStoreTests
{
    private static readonly LauncherSettings InitialSettings = new(
        Port: 5000,
        Language: "en",
        AutoStartServer: false,
        AutoOpenBrowser: false,
        StartMinimizedInTray: false,
        EnableAutomaticBackups: true,
        RetentionPolicy: new BackupRetentionOptions(BackupRetentionMode.Both, 7, 21));

    [Fact]
    public void LoadSettings_WhenSettingsWereSaved_ReturnsSavedSettings()
    {
        var store = new InMemoryLauncherConfigurationStore(InitialSettings);
        var saved = InitialSettings with { Language = "fr" };

        store.SaveSettings(saved);

        store.LoadSettings().Should().Be(saved);
    }
}
