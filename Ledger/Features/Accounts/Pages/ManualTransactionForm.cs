using Ledger.Features.Accounts.Entities;

namespace Ledger.Features.Accounts.Pages;

/// <summary>
/// Champs de la modale de saisie manuelle. Le montant reste un texte pour accepter la virgule décimale quelle que soit la culture.
/// </summary>
public sealed class ManualTransactionForm
{
    /// <summary>Compte qui reçoit l'opération.</summary>
    public Guid BankAccountId { get; set; }
    /// <summary>Date de l'opération ; obligatoire, une date absente est refusée par le service.</summary>
    public DateTime? Date { get; set; }
    /// <summary>Libellé saisi.</summary>
    public string? Label { get; set; }
    /// <summary>Montant tel que saisi (virgule ou point décimal), converti par <see cref="ManualAmountParser"/>.</summary>
    public string? AmountText { get; set; }
    /// <summary>Sens de l'opération (débit par défaut).</summary>
    public TransactionType Type { get; set; } = TransactionType.Debit;
    /// <summary>Catégorie choisie, facultative.</summary>
    public Guid? CategoryId { get; set; }
    /// <summary>Note libre, facultative.</summary>
    public string? Notes { get; set; }
}
