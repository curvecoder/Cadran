using AwesomeAssertions;
using Cadran.Launcher.Backups;
using Cadran.Launcher.UI;

namespace Cadran.Launcher.Tests.UI;

public sealed class DocumentationScreenshotWorkspaceTests : IDisposable
{
    private readonly string _workspaceDirectory = Path.Combine(Path.GetTempPath(), $"cadran-screenshot-workspace-{Guid.NewGuid():N}");

    [Fact]
    public void Prepare_WhenCalled_ListsSampleBackupsWithFixedDatesAndReasons()
    {
        var (databaseFilePath, backupsDirectory) = DocumentationScreenshotWorkspace.Prepare(_workspaceDirectory);

        var listed = new DatabaseBackupSupervisor(databaseFilePath, backupsDirectory, TimeProvider.System)
            .GetAvailableBackups()
            .Select(backup => (backup.FileName, backup.CreatedAt, backup.Reason));

        listed.Should().Equal(
            ("cadran_backup_20261025_083000_lancement.db", new DateTimeOffset(2026, 10, 25, 6, 30, 0, TimeSpan.Zero), "lancement"),
            ("cadran_backup_20261024_220000_automatique.db", new DateTimeOffset(2026, 10, 24, 20, 0, 0, TimeSpan.Zero), "automatique"),
            ("cadran_backup_20261023_193000_manuel.db", new DateTimeOffset(2026, 10, 23, 17, 30, 0, TimeSpan.Zero), "manuel"));
    }

    [Fact]
    public void Prepare_WhenWorkspaceHoldsLeftoverBackup_RemovesIt()
    {
        var (_, backupsDirectory) = DocumentationScreenshotWorkspace.Prepare(_workspaceDirectory);
        File.WriteAllText(Path.Combine(backupsDirectory, "cadran_backup_20261203_173659_lancement.db"), "dummy");

        DocumentationScreenshotWorkspace.Prepare(_workspaceDirectory);

        Directory.GetFiles(backupsDirectory).Select(Path.GetFileName).Should().BeEquivalentTo(
            "cadran_backup_20261025_083000_lancement.db",
            "cadran_backup_20261024_220000_automatique.db",
            "cadran_backup_20261023_193000_manuel.db");
    }

    public void Dispose()
    {
        if (Directory.Exists(_workspaceDirectory))
        {
            Directory.Delete(_workspaceDirectory, recursive: true);
        }
    }
}
