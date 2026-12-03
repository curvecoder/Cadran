namespace Cadran.Launcher.UI;

/// <summary>
/// Recrée un espace de travail jetable (base factice et trois sauvegardes datées) pour que la capture de documentation affiche toujours la même liste.
/// </summary>
internal static class DocumentationScreenshotWorkspace
{
    private static readonly (string FileName, int Length, DateTime CreatedAtUtc)[] SampleBackups =
    [
        ("cadran_backup_20261025_083000_lancement.db", 1420000, new DateTime(2026, 10, 25, 6, 30, 0, DateTimeKind.Utc)),
        ("cadran_backup_20261024_220000_automatique.db", 1405000, new DateTime(2026, 10, 24, 20, 0, 0, DateTimeKind.Utc)),
        ("cadran_backup_20261023_193000_manuel.db", 1395000, new DateTime(2026, 10, 23, 17, 30, 0, DateTimeKind.Utc))
    ];

    /// <summary>
    /// Vide <paramref name="workspaceDirectory"/> puis y écrit la base factice et les sauvegardes d'exemple.
    /// </summary>
    /// <param name="workspaceDirectory">Répertoire réservé à la capture, jamais celui d'une installation : son contenu est supprimé.</param>
    /// <returns>Le chemin de la base factice et celui du dossier des sauvegardes.</returns>
    public static (string DatabaseFilePath, string BackupsDirectory) Prepare(string workspaceDirectory)
    {
        if (Directory.Exists(workspaceDirectory))
        {
            Directory.Delete(workspaceDirectory, recursive: true);
        }

        var dataDirectory = Directory.CreateDirectory(Path.Combine(workspaceDirectory, "data")).FullName;
        var databaseFilePath = Path.Combine(dataDirectory, "cadran.db");
        File.WriteAllText(databaseFilePath, "dummy");

        var backupsDirectory = Directory.CreateDirectory(Path.Combine(workspaceDirectory, "backups")).FullName;
        foreach (var (fileName, length, createdAtUtc) in SampleBackups)
        {
            var backupPath = Path.Combine(backupsDirectory, fileName);
            File.WriteAllText(backupPath, new string('0', length));

            // La liste des sauvegardes est datée et triée par date de création : une date fixe rend la capture identique d'une exécution à l'autre.
            File.SetCreationTimeUtc(backupPath, createdAtUtc);
        }

        return (databaseFilePath, backupsDirectory);
    }
}
