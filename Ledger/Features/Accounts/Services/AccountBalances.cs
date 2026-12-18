using Ledger.Features.Accounts.Entities;

namespace Ledger.Features.Accounts.Services;

/// <summary>
/// Soldes d'un compte : courant (toutes les opérations), pointé (hors opérations en attente) et solde en attente (écart des deux).
/// </summary>
internal sealed record AccountBalances(decimal Current, decimal Cleared)
{
    /// <summary>Écart entre le solde courant et le solde pointé.</summary>
    public decimal Pending => Current - Cleared;

    /// <summary>
    /// Calcule les soldes à partir du solde initial et des montants, sens et statuts des opérations du compte.
    /// </summary>
    public static AccountBalances Of(decimal initialBalance, IReadOnlyCollection<BalanceEntry> entries)
    {
        var current = initialBalance + Net(entries);
        var cleared = initialBalance + Net(entries.Where(e => e.Status != TransactionStatus.Pending));
        return new AccountBalances(current, cleared);
    }

    private static decimal Net(IEnumerable<BalanceEntry> entries)
    {
        var credits = entries.Where(e => e.Type == TransactionType.Credit).Sum(e => e.Amount);
        var debits = entries.Where(e => e.Type == TransactionType.Debit).Sum(e => e.Amount);
        return credits - debits;
    }
}

/// <summary>
/// Ce qu'un solde retient d'une opération. Les montants sont stockés en texte par SQLite, qui ne sait pas les sommer
/// sans passer par un flottant : seules ces trois colonnes sont lues et la somme exacte reste faite en <see cref="decimal"/>.
/// </summary>
internal sealed record BalanceEntry(Guid BankAccountId, decimal Amount, TransactionType Type, TransactionStatus Status);
