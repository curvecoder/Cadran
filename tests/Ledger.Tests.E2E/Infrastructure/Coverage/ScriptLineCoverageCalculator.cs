namespace Ledger.Tests.E2E.Infrastructure.Coverage;

/// <summary>
/// Convertit la couverture par blocs de V8 (plages de caractères imbriquées) en nombre d'exécutions par ligne.
/// </summary>
public static class ScriptLineCoverageCalculator
{
    /// <summary>
    /// Calcule le nombre d'exécutions de chaque ligne portant du code, numérotée à partir de 1.
    /// </summary>
    /// <param name="source">Source du script tel que le navigateur l'a analysé.</param>
    /// <param name="ranges">Plages de toutes les fonctions du script, dans n'importe quel ordre.</param>
    /// <returns>Le nombre d'exécutions par ligne ; les lignes vides et de commentaire sont absentes.</returns>
    public static IReadOnlyDictionary<int, int> Calculate(string source, IReadOnlyList<CoverageRange> ranges)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(ranges);

        var counts = PaintInnermostCounts(source.Length, ranges);
        var lines = new Dictionary<int, int>();
        var lineStart = 0;
        var lineNumber = 1;
        while (lineStart <= source.Length)
        {
            var lineEnd = source.IndexOf('\n', lineStart);
            if (lineEnd < 0)
            {
                lineEnd = source.Length;
            }

            var codeStart = FirstCodeOffset(source, lineStart, lineEnd);
            if (codeStart >= 0)
            {
                lines[lineNumber] = MaxCount(source, counts, codeStart, lineEnd);
            }

            lineStart = lineEnd + 1;
            lineNumber++;
        }

        return lines;
    }

    // V8 imbrique les plages : celle d'une fonction couvre ses blocs, qui portent leur propre compteur. Peindre de la plus
    // large à la plus étroite donne à chaque caractère le compteur du bloc le plus intérieur qui le contient.
    private static int[] PaintInnermostCounts(int length, IReadOnlyList<CoverageRange> ranges)
    {
        var counts = new int[length];
        foreach (var range in ranges.OrderByDescending(range => range.Length))
        {
            var end = Math.Min(range.EndOffset, length);
            for (var offset = Math.Max(range.StartOffset, 0); offset < end; offset++)
            {
                counts[offset] = range.Count;
            }
        }

        return counts;
    }

    // Une ligne compte comme exécutée si une partie l'a été : sur « } else { », l'accolade fermante appartient encore au
    // bloc « then » de V8, qui peut n'avoir jamais tourné alors que la branche « else » l'a été.
    private static int MaxCount(string source, int[] counts, int codeStart, int lineEnd)
    {
        var max = 0;
        for (var offset = codeStart; offset < lineEnd; offset++)
        {
            if (!char.IsWhiteSpace(source[offset]))
            {
                max = Math.Max(max, counts[offset]);
            }
        }

        return max;
    }

    private static int FirstCodeOffset(string source, int lineStart, int lineEnd)
    {
        var offset = lineStart;
        while (offset < lineEnd && char.IsWhiteSpace(source[offset]))
        {
            offset++;
        }

        if (offset == lineEnd || IsCommentStart(source, offset, lineEnd))
        {
            return -1;
        }

        return offset;
    }

    private static bool IsCommentStart(string source, int offset, int lineEnd)
    {
        if (source[offset] == '*')
        {
            return true;
        }

        return offset + 1 < lineEnd && source[offset] == '/' && source[offset + 1] is ('/' or '*');
    }
}
