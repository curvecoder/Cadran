namespace Ledger.Features.RulesEngine.Services;

/// <summary>
/// Condition de détection proposée par la modale de règle rapide des opérations.
/// </summary>
public enum QuickRuleMatchType
{
    /// <summary>Le libellé contient le mot-clé.</summary>
    Contains,

    /// <summary>Le libellé commence par le mot-clé.</summary>
    StartsWith,

    /// <summary>Le libellé se termine par le mot-clé.</summary>
    EndsWith,

    /// <summary>Le libellé est exactement le mot-clé.</summary>
    Exact,

    /// <summary>Expression régulière saisie telle quelle.</summary>
    Regex
}

/// <summary>
/// Mot-clé et condition qui reproduisent un motif de règle dans la modale de règle rapide.
/// </summary>
/// <param name="MatchType">Condition de détection.</param>
/// <param name="Keyword">Mot-clé avec jokers (<c>*</c>, <c>?</c>), ou motif brut quand la condition est <see cref="QuickRuleMatchType.Regex"/>.</param>
public sealed record QuickRulePattern(QuickRuleMatchType MatchType, string Keyword);

/// <summary>
/// Retrouve le mot-clé et la condition d'un motif produit par la modale de règle rapide
/// (fonction <c>convertKeywordToRegex</c> du script des opérations).
/// </summary>
public static class QuickRulePatternParser
{
    /// <summary>
    /// Traduit un motif en mot-clé et condition, ou le rend tel quel quand aucune condition simple ne l'exprime.
    /// </summary>
    /// <param name="pattern">Motif enregistré dans la règle.</param>
    /// <returns>Mot-clé et condition équivalents au motif.</returns>
    public static QuickRulePattern Parse(string pattern)
    {
        ArgumentNullException.ThrowIfNull(pattern);

        var body = pattern.StartsWith(CaseInsensitivePrefix, StringComparison.Ordinal)
            ? pattern[CaseInsensitivePrefix.Length..]
            : pattern;
        var anchoredStart = body.StartsWith('^');
        if (anchoredStart)
        {
            body = body[1..];
        }

        var anchoredEnd = body.EndsWith('$') && !IsEscapedAt(body, body.Length - 1);
        if (anchoredEnd)
        {
            body = body[..^1];
        }

        var keyword = TryUnescapeKeyword(body);
        if (string.IsNullOrEmpty(keyword))
        {
            return new QuickRulePattern(QuickRuleMatchType.Regex, pattern);
        }

        var matchType = (anchoredStart, anchoredEnd) switch
        {
            (true, true) => QuickRuleMatchType.Exact,
            (true, false) => QuickRuleMatchType.StartsWith,
            (false, true) => QuickRuleMatchType.EndsWith,
            _ => QuickRuleMatchType.Contains
        };
        return new QuickRulePattern(matchType, keyword);
    }

    private const string CaseInsensitivePrefix = "(?i)";

    // Caractères que convertKeywordToRegex échappe ; tout autre métacaractère non échappé
    // signale une expression écrite à la main, qu'un mot-clé ne peut pas reproduire.
    private const string EscapedByKeywordConversion = @"\^$.|+()[]{}";
    private const string UnrepresentableMetacharacters = @"^$|+()[]{}*?%";

    private static string? TryUnescapeKeyword(string body)
    {
        var keyword = new System.Text.StringBuilder(body.Length);
        var position = 0;
        while (position < body.Length)
        {
            var current = body[position];
            var next = position + 1 < body.Length ? body[position + 1] : '\0';
            if (current == '\\')
            {
                if (!EscapedByKeywordConversion.Contains(next, StringComparison.Ordinal) || next == '\0')
                {
                    return null;
                }

                keyword.Append(next);
                position += 2;
            }
            else if (current == '.')
            {
                var isAnyRun = next == '*';
                keyword.Append(isAnyRun ? '*' : '?');
                position += isAnyRun ? 2 : 1;
            }
            else if (UnrepresentableMetacharacters.Contains(current, StringComparison.Ordinal))
            {
                return null;
            }
            else
            {
                keyword.Append(current);
                position++;
            }
        }

        return keyword.ToString();
    }

    private static bool IsEscapedAt(string text, int index)
    {
        var backslashes = 0;
        for (var i = index - 1; i >= 0 && text[i] == '\\'; i--)
        {
            backslashes++;
        }

        return backslashes % 2 == 1;
    }
}
