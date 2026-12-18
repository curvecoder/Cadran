using Ledger.Features.Accounts.Entities;

namespace Ledger.Features.Accounts.Pages;

/// <summary>
/// Totaux affichés au-dessus d'une liste d'opérations filtrée : nombre, débits, crédits dont salaires et autres crédits.
/// </summary>
internal sealed record TransactionTotals(int Count, decimal Debits, decimal Credits, decimal SalaryCredits)
{
    /// <summary>Crédits hors catégories de salaire.</summary>
    public decimal OtherCredits => Credits - SalaryCredits;

    /// <summary>
    /// Calcule les totaux d'une liste d'opérations dont la catégorie est chargée.
    /// </summary>
    public static TransactionTotals Of(IReadOnlyCollection<Transaction> transactions) =>
        Of(transactions.Select(t => new TotalsEntry(t.Amount, t.Type, t.Category != null && t.Category.IsSalary)).ToList());

    /// <summary>
    /// Calcule les totaux à partir des seules colonnes utiles, lues en SQL sur toute la période filtrée.
    /// </summary>
    public static TransactionTotals Of(IReadOnlyCollection<TotalsEntry> entries)
    {
        return new TransactionTotals(
            entries.Count,
            entries.Where(e => e.Type == TransactionType.Debit).Sum(e => e.Amount),
            entries.Where(e => e.Type == TransactionType.Credit).Sum(e => e.Amount),
            entries.Where(e => e.Type == TransactionType.Credit && e.IsSalary).Sum(e => e.Amount));
    }
}

/// <summary>
/// Ce que les totaux retiennent d'une opération. SQLite stocke les montants en texte et ne sait pas les sommer
/// sans passer par un flottant : la somme exacte reste faite en <see cref="decimal"/> sur cette projection.
/// </summary>
internal sealed record TotalsEntry(decimal Amount, TransactionType Type, bool IsSalary);
