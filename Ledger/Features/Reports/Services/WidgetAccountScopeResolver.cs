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

        // Le KPI « comptes d'épargne » cible déjà les comptes Savings/Investment : la sélection du tableau de bord
        // vise d'ordinaire les comptes courants et le ramènerait à zéro.
        if (string.Equals(widgetType, SavingsAccountsWidgetType, StringComparison.Ordinal))
        {
            return [];
        }

        return dashboardAccountIds;
    }
}
