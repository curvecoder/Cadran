using System.Reflection;

namespace Cadran.Tests.Shared;

/// <summary>
/// Les sorties de compilation vivent hors du dépôt (disposition « artefacts » du SDK) : la racine du dépôt ne se
/// déduit plus du dossier d'exécution des tests, Directory.Build.props l'inscrit dans l'assembly de test.
/// </summary>
internal static class RepositoryPaths
{
    private const string MetadataKey = "RepositoryRoot";

    public static string Root { get; } = ResolveRoot();

    public static string Project(string projectName) => Path.Combine(Root, projectName);

    private static string ResolveRoot()
    {
        var root = typeof(RepositoryPaths).Assembly
            .GetCustomAttributes<AssemblyMetadataAttribute>()
            .FirstOrDefault(attribute => string.Equals(attribute.Key, MetadataKey, StringComparison.Ordinal))?
            .Value;

        if (string.IsNullOrWhiteSpace(root) || !Directory.Exists(root))
        {
            throw new DirectoryNotFoundException(
                $"La métadonnée d'assembly {MetadataKey} est absente ou ne désigne aucun dossier : vérifier Directory.Build.props.");
        }

        return Path.TrimEndingDirectorySeparator(root);
    }
}
