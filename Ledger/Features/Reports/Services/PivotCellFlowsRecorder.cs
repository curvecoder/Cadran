using Ledger.Features.Accounts.Entities;
using Ledger.Features.Reports.Models;

namespace Ledger.Features.Reports.Services;

/// <summary>
/// Range chaque opération du tableau croisé dans le sens qui alimente le pied : revenus, dépenses ou épargne.
/// </summary>
internal static class PivotCellFlowsRecorder
{
    /// <summary>
    /// Crée une cellule de flux vide pour chaque colonne.
    /// </summary>
    public static Dictionary<string, PivotCellFlows> CreateCells(IReadOnlyList<PivotColumnHeaderDto> columns) =>
        columns.ToDictionary(c => c.Key, _ => new PivotCellFlows(), StringComparer.Ordinal);

    /// <summary>
    /// Ligne de catégorie : le sens vient de la catégorie de la ligne, <paramref name="delta"/> étant déjà signé dans ce sens.
    /// </summary>
    public static void RecordForCategory(PivotCellFlows flows, PivotTransactionItem transaction, bool rowIsIncome, decimal delta)
    {
        if (RecordSavings(flows, transaction))
        {
            return;
        }

        if (rowIsIncome)
        {
            flows.IncomeAmount += delta;
            flows.IncomeCount++;
            return;
        }

        flows.ExpenseAmount += delta;
        flows.ExpenseCount++;
    }

    /// <summary>
    /// Ligne de compte ou de commerçant : le sens vient du type de l'opération (flux bruts).
    /// </summary>
    public static void RecordGross(PivotCellFlows flows, PivotTransactionItem transaction)
    {
        if (RecordSavings(flows, transaction))
        {
            return;
        }

        if (transaction.Type == TransactionType.Credit)
        {
            flows.IncomeAmount += transaction.Amount;
            flows.IncomeCount++;
            return;
        }

        flows.ExpenseAmount += transaction.Amount;
        flows.ExpenseCount++;
    }

    // Même règle que la vignette Épargne : seule la catégorie de l'opération compte, un débit est un versement et un crédit un retrait.
    private static bool RecordSavings(PivotCellFlows flows, PivotTransactionItem transaction)
    {
        if (transaction.Category is not { IsSavings: true })
        {
            return false;
        }

        flows.SavingsAmount += transaction.Type == TransactionType.Debit ? transaction.Amount : -transaction.Amount;
        flows.SavingsCount++;
        return true;
    }
}
