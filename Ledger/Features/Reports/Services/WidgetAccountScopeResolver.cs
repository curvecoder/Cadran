namespace Ledger.Features.Reports.Services;

/// <summary>
/// Détermine les comptes sur lesquels porte un widget : sa propre liste prime sur celle du tableau de bord.
/// </summary>
internal static class WidgetAccountScopeResolver
{
    private const string SavingsAccountsWidgetType = "KpiSavingsAccounts";

    /// <summary>
    /// Renvoie les comptes à analyser ; une collection vide signifie « tous les comptes ».
    /// </summary>
    public static IReadOnlyCollection<Guid> Resolve(string widgetType, IReadOnlyCollection<Guid>? widgetAccountIds, IReadOnlyCollection<Guid> dashboardAccountIds)
    {
        if (widgetAccountIds is { Count: > 0 })
        {
            return widgetAccountIds;
        }

        // Le KPI Épargne retient les opérations des catégories marquées Épargne sur tous les comptes : restreint à la
        // sélection du tableau de bord, il perdrait les versements faits depuis un compte non sélectionné.
        if (string.Equals(widgetType, SavingsAccountsWidgetType, StringComparison.Ordinal))
        {
            return [];
        }

        return dashboardAccountIds;
    }
}
