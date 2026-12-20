using System.Globalization;
using Ledger.Features.Accounts.Entities;
using Ledger.Features.Categories.Entities;
using Ledger.Features.Merchants.Entities;

namespace Ledger.Features.Accounts.Services;

/// <summary>
/// Construit la réponse JSON renvoyée au tableau des transactions après une mise à jour de catégorie,
/// afin qu'il rafraîchisse la ligne sans recharger la page.
/// </summary>
public static class CategoryUpdateResponseFactory
{
    /// <summary>Construit la réponse décrivant la ligne mise à jour.</summary>
    /// <param name="transaction">Opération modifiée.</param>
    /// <param name="categoryId">Identifiant de la catégorie retenue, ou <see langword="null"/> si l'opération n'en a plus.</param>
    /// <param name="category">Catégorie retenue, ou <see langword="null"/>.</param>
    /// <param name="merchantId">Identifiant du tiers retenu, ou <see langword="null"/>.</param>
    /// <param name="merchant">Tiers retenu, ou <see langword="null"/>.</param>
    /// <param name="uncategorizedLabel">Libellé affiché, dans la langue de l'interface, quand l'opération n'a pas de catégorie.</param>
    /// <param name="statusName">Nom du statut dans la langue de l'interface, ou <see langword="null"/> pour reprendre le nom enregistré.</param>
    /// <returns>Objet sérialisé en JSON pour le script des opérations.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="transaction"/> est nul.</exception>
    /// <exception cref="ArgumentException"><paramref name="uncategorizedLabel"/> est vide.</exception>
    public static object Create(Transaction transaction, Guid? categoryId, Category? category, Guid? merchantId, Merchant? merchant, string uncategorizedLabel, string? statusName)
    {
        ArgumentNullException.ThrowIfNull(transaction);
        ArgumentException.ThrowIfNullOrWhiteSpace(uncategorizedLabel);

        var budgetDate = transaction.BudgetDate;
        var isShifted = budgetDate.HasValue &&
            (budgetDate.Value.Year != transaction.Date.Year || budgetDate.Value.Month != transaction.Date.Month);

        return new
        {
            success = true,
            categoryId,
            categoryName = category?.Name ?? uncategorizedLabel,
            categoryIcon = category?.IconName ?? "bi-tag",
            categoryColor = category?.ColorHex ?? "#6c757d",
            merchantId,
            merchantName = merchant?.Name ?? "",
            budgetDate = budgetDate?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            budgetDateStr = budgetDate?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            isShifted,
            budgetBadgeText = isShifted ? budgetDate?.ToString("MM/yyyy", CultureInfo.CurrentCulture) : null,
            notes = transaction.Notes,
            statusId = transaction.CustomStatusId,
            statusDisplayName = string.IsNullOrWhiteSpace(statusName) ? transaction.GetStatusDisplayName() : statusName,
            statusColorHex = transaction.GetStatusColorHex(),
            statusIconClass = transaction.GetStatusIconClass()
        };
    }
}
