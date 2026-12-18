using Ledger.Features.Recurring.Entities;
using Ledger.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Ledger.Features.Recurring.Services;

/// <summary>
/// Charge récurrente qui correspond à une opération, telle que la modale de charge rapide l'affiche pour modification.
/// </summary>
public sealed record MatchingRecurringExpenseView(
    Guid Id,
    string Name,
    string Pattern,
    decimal ExpectedAmount,
    int? ExpectedDayOfMonth,
    RecurringFrequency Frequency,
    decimal AmountTolerancePercentage,
    Guid? TargetCategoryId,
    Guid? TargetBankAccountId,
    string? Notes);

/// <summary>
/// Fournit les charges récurrentes actives qui correspondent à une opération de la liste des opérations.
/// </summary>
public sealed class MatchingRecurringExpenseProvider(AppDbContext dbContext, IRecurringExpenseService recurringExpenseService)
{
    /// <summary>
    /// Charges actives qui correspondent à l'opération, celle dont le montant attendu est le plus proche en premier.
    /// </summary>
    /// <param name="transactionId">Identifiant de l'opération.</param>
    /// <param name="cancellationToken">Jeton d'annulation.</param>
    /// <returns>Charges correspondantes ; liste vide si l'opération est inconnue.</returns>
    public async Task<IReadOnlyList<MatchingRecurringExpenseView>> ListForTransactionAsync(Guid transactionId, CancellationToken cancellationToken = default)
    {
        var transaction = await dbContext.Transactions
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == transactionId, cancellationToken).ConfigureAwait(false);
        if (transaction is null)
        {
            return [];
        }

        var matches = await recurringExpenseService.GetMatchesForTransactionsAsync([transaction], cancellationToken).ConfigureAwait(false);
        var matchingIds = matches.TryGetValue(transactionId, out var match) ? match.MatchingExpenseIds ?? [] : [];
        if (matchingIds.Count == 0)
        {
            return [];
        }

        var expenses = await dbContext.RecurringExpenses
            .AsNoTracking()
            .Where(e => matchingIds.Contains(e.Id))
            .ToListAsync(cancellationToken).ConfigureAwait(false);

        // Même départage que le bouton de la ligne : la charge au montant attendu le plus proche est celle qu'il désigne.
        return [.. expenses
            .OrderBy(e => Math.Abs(transaction.Amount - e.ExpectedAmount))
            .ThenBy(e => e.Name, StringComparer.Ordinal)
            .Select(e => new MatchingRecurringExpenseView(
                e.Id,
                e.Name,
                e.Pattern,
                e.ExpectedAmount,
                e.ExpectedDayOfMonth,
                e.Frequency,
                e.AmountTolerancePercentage,
                e.TargetCategoryId,
                e.TargetBankAccountId,
                e.Notes))];
    }
}
