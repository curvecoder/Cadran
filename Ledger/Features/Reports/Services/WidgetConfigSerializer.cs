using System.Text.Json;
using Ledger.Features.Reports.Models;

namespace Ledger.Features.Reports.Services;

/// <summary>
/// Lit et écrit la configuration JSON stockée dans <c>ReportWidget.ConfigJson</c>.
/// </summary>
public static class WidgetConfigSerializer
{
    /// <summary>
    /// Désérialise une configuration de widget ; une configuration absente ou mal formée donne la configuration par défaut.
    /// </summary>
    /// <param name="json">Contenu de <c>ReportWidget.ConfigJson</c>.</param>
    /// <returns>La configuration lue, ou une configuration par défaut.</returns>
    public static WidgetConfigDto Parse(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return new WidgetConfigDto();
        try
        {
            return JsonSerializer.Deserialize<WidgetConfigDto>(json) ?? new WidgetConfigDto();
        }
        catch (JsonException)
        {
            // Une configuration corrompue ne doit pas empêcher d'afficher ni de modifier le widget :
            // il est calculé avec la configuration par défaut, que l'utilisateur peut réenregistrer.
            return new WidgetConfigDto();
        }
    }

    /// <summary>
    /// Sérialise une configuration de widget pour <c>ReportWidget.ConfigJson</c>.
    /// </summary>
    /// <param name="config">Configuration à enregistrer.</param>
    /// <returns>Le JSON correspondant.</returns>
    public static string Serialize(WidgetConfigDto config) => JsonSerializer.Serialize(config);
}
