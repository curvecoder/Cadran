using Ledger.Features.RulesEngine.Entities;
using Ledger.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Ledger.Features.RulesEngine.Services;

/// <summary>
/// Règle qui correspond à une opération, telle que la modale de règle rapide l'affiche pour modification.
/// </summary>
public sealed record MatchingRuleView(
    Guid Id,
    string Name,
    string Pattern,
    QuickRuleMatchType MatchType,
    string Keyword,
    Guid TargetCategoryId,
    Guid? TargetMerchantId,
    string? TargetMerchantName,
    Guid? TargetBankAccountId,
    int Priority,
    bool ShiftToNextMonth);

/// <summary>
/// Champs d'une règle modifiables depuis la modale de règle rapide.
/// </summary>
public sealed record RuleChanges(
    string Name,
    string Pattern,
    Guid TargetCategoryId,
    Guid? TargetMerchantId,
    Guid? TargetBankAccountId,
    int Priority,
    bool ShiftToNextMonth);

/// <summary>
/// Liste les règles qui correspondent à une opération et enregistre leur modification depuis la liste des opérations.
/// </summary>
public sealed class MatchingRuleEditor(AppDbContext dbContext, IRulesEngineService rulesEngineService)
{
    /// <summary>
    /// Règles actives qui correspondent à l'opération, de la plus prioritaire à la moins prioritaire.
    /// </summary>
    /// <param name="transactionId">Identifiant de l'opération.</param>
    /// <param name="cancellationToken">Jeton d'annulation.</param>
    /// <returns>Règles correspondantes ; liste vide si l'opération est inconnue.</returns>
    public async Task<IReadOnlyList<MatchingRuleView>> ListForTransactionAsync(Guid transactionId, CancellationToken cancellationToken = default)
    {
        var transaction = await dbContext.Transactions
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == transactionId, cancellationToken).ConfigureAwait(false);
        if (transaction is null)
        {
            return [];
        }

        var matches = await rulesEngineService.GetMatchesForTransactionsAsync([transaction], cancellationToken).ConfigureAwait(false);
        var matchingIds = matches.TryGetValue(transactionId, out var match) ? match.MatchingRuleIds ?? [] : [];
        if (matchingIds.Count == 0)
        {
            return [];
        }

        var rules = await dbContext.CategorizationRules
            .AsNoTracking()
            .Include(r => r.TargetMerchant)
            .Where(r => matchingIds.Contains(r.Id))
            .ToListAsync(cancellationToken).ConfigureAwait(false);

        // Le moteur renvoie les règles dans leur ordre d'application : la première est celle qui catégorise l'opération.
        return [.. rules
            .OrderBy(r => matchingIds.IndexOf(r.Id))
            .Select(ToView)];
    }

    /// <summary>
    /// Modifie une règle existante ; ses bornes de montant et son état d'activation restent inchangés.
    /// </summary>
    /// <param name="ruleId">Identifiant de la règle.</param>
    /// <param name="changes">Nouvelles valeurs.</param>
    /// <param name="cancellationToken">Jeton d'annulation.</param>
    /// <returns>La règle modifiée, ou <see langword="null"/> si elle n'existe pas.</returns>
    public async Task<CategorizationRule?> UpdateAsync(Guid ruleId, RuleChanges changes, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(changes);

        var rule = await dbContext.CategorizationRules.FindAsync([ruleId], cancellationToken).ConfigureAwait(false);
        if (rule is null)
        {
            return null;
        }

        rule.Name = changes.Name.Trim();
        rule.Pattern = changes.Pattern.Trim();
        rule.TargetCategoryId = changes.TargetCategoryId;
        rule.TargetMerchantId = changes.TargetMerchantId;
        rule.TargetBankAccountId = changes.TargetBankAccountId;
        rule.Priority = changes.Priority;
        rule.ShiftToNextMonth = changes.ShiftToNextMonth;
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return rule;
    }

    private static MatchingRuleView ToView(CategorizationRule rule)
    {
        var parsed = QuickRulePatternParser.Parse(rule.Pattern);
        return new MatchingRuleView(
            rule.Id,
            rule.Name,
            rule.Pattern,
            parsed.MatchType,
            parsed.Keyword,
            rule.TargetCategoryId,
            rule.TargetMerchantId,
            rule.TargetMerchant?.Name,
            rule.TargetBankAccountId,
            rule.Priority,
            rule.ShiftToNextMonth);
    }
}
