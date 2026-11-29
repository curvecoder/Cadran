namespace Ledger.Features.Reports.Models;

/// <summary>
/// Cumul d'une cellule du tableau croisé réparti par sens : revenus, dépenses hors épargne et épargne, en montant et en nombre d'opérations.
/// </summary>
public sealed class PivotCellFlows
{
    /// <summary>
    /// Montant des revenus de la cellule (valeur positive, remboursements déduits).
    /// </summary>
    public decimal IncomeAmount { get; set; }

    /// <summary>
    /// Nombre d'opérations comptées en revenus.
    /// </summary>
    public int IncomeCount { get; set; }

    /// <summary>
    /// Montant des dépenses hors épargne de la cellule (valeur positive, remboursements déduits).
    /// </summary>
    public decimal ExpenseAmount { get; set; }

    /// <summary>
    /// Nombre d'opérations comptées en dépenses.
    /// </summary>
    public int ExpenseCount { get; set; }

    /// <summary>
    /// Épargne de la cellule : versements (débits) moins retraits (crédits) des catégories marquées Épargne.
    /// </summary>
    public decimal SavingsAmount { get; set; }

    /// <summary>
    /// Nombre d'opérations comptées en épargne.
    /// </summary>
    public int SavingsCount { get; set; }
}
