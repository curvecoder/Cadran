using System.Globalization;
using System.Text;

namespace Ledger.Tests.E2E.Infrastructure.Coverage;

/// <summary>
/// Cumule la couverture par ligne de plusieurs exécutions d'un même script et l'écrit au format lcov lu par SonarQube.
/// </summary>
public sealed class LineCoverageReport
{
    private readonly SortedDictionary<string, SortedDictionary<int, int>> _files = new(StringComparer.Ordinal);
    private readonly Lock _gate = new();

    /// <summary>
    /// Ajoute la couverture d'une exécution ; les exécutions d'un même fichier s'additionnent ligne par ligne.
    /// </summary>
    /// <param name="filePath">Chemin du fichier source, tel qu'il sera écrit dans le rapport.</param>
    /// <param name="lineHits">Nombre d'exécutions par ligne.</param>
    public void Add(string filePath, IReadOnlyDictionary<int, int> lineHits)
    {
        ArgumentException.ThrowIfNullOrEmpty(filePath);
        ArgumentNullException.ThrowIfNull(lineHits);

        lock (_gate)
        {
            if (!_files.TryGetValue(filePath, out var lines))
            {
                lines = [];
                _files[filePath] = lines;
            }

            foreach (var (line, hits) in lineHits)
            {
                lines[line] = lines.GetValueOrDefault(line) + hits;
            }
        }
    }

    /// <summary>
    /// Écrit le rapport au format lcov, un enregistrement par fichier trié par chemin.
    /// </summary>
    /// <returns>Le texte lcov, vide si aucune couverture n'a été ajoutée.</returns>
    public string ToLcov()
    {
        var builder = new StringBuilder();
        lock (_gate)
        {
            foreach (var (filePath, lines) in _files)
            {
                builder.Append("TN:\nSF:").Append(filePath).Append('\n');
                foreach (var (line, hits) in lines)
                {
                    builder.Append(CultureInfo.InvariantCulture, $"DA:{line},{hits}\n");
                }

                builder.Append(CultureInfo.InvariantCulture, $"LF:{lines.Count}\nLH:{lines.Count(entry => entry.Value > 0)}\nend_of_record\n");
            }
        }

        return builder.ToString();
    }
}
