using System.Collections.Frozen;

namespace Ledger.Features.Reports.Services;

/// <summary>
/// Vérifie les réglages saisis dans la modale de widget avant leur enregistrement.
/// </summary>
public static class WidgetSettingsValidator
{
    /// <summary>Nombre maximal d'éléments affichés par un widget de type top.</summary>
    public const int MaxTopCount = 50;

    // Types et périodes reconnus par ReportService : une valeur inconnue y serait calculée en silence
    // comme le mois en cours ou laisserait une carte vide.
    private static readonly FrozenSet<string> KnownWidgetTypes = new[]
    {
        "KpiExpenses", "KpiIncome", "KpiSavings", "KpiSavingsAccounts", "KpiRemainingToLive",
        "ChartDoughnutExpenses", "ChartDoughnutIncome", "ChartBarMonthly", "ChartLineSavings",
        "TopExpensesList", "RecurringGauges"
    }.ToFrozenSet(StringComparer.Ordinal);

    private static readonly FrozenSet<string> KnownPeriods = new[]
    {
        "current_month", "last_month", "last_3_months", "last_6_months", "last_12_months", "current_year"
    }.ToFrozenSet(StringComparer.Ordinal);

    private static readonly FrozenSet<int> AllowedWidths = new[] { 3, 4, 6, 8, 12 }.ToFrozenSet();

    /// <summary>
    /// Renvoie les clés de localisation des règles non respectées, dans l'ordre des champs de la modale.
    /// </summary>
    /// <param name="title">Titre saisi.</param>
    /// <param name="widgetType">Type de widget choisi.</param>
    /// <param name="widthCols">Largeur en colonnes choisie.</param>
    /// <param name="period">Période d'analyse choisie.</param>
    /// <param name="topCount">Nombre d'éléments du top.</param>
    /// <returns>Liste vide si la saisie est acceptée.</returns>
    public static IReadOnlyList<string> Validate(string? title, string? widgetType, int widthCols, string? period, int topCount)
    {
        var errors = new List<string>();
        if (string.IsNullOrWhiteSpace(title)) errors.Add("Reports.WidgetTitleRequired");
        if (widgetType is null || !KnownWidgetTypes.Contains(widgetType)) errors.Add("Reports.WidgetTypeInvalid");
        if (!AllowedWidths.Contains(widthCols)) errors.Add("Reports.WidgetWidthInvalid");
        if (period is null || !KnownPeriods.Contains(period)) errors.Add("Reports.WidgetPeriodInvalid");
        if (topCount is < 1 or > MaxTopCount) errors.Add("Reports.WidgetTopCountInvalid");
        return errors;
    }
}
