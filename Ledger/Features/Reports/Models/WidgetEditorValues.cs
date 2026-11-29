using Ledger.Features.Reports.Entities;
using Ledger.Features.Reports.Services;

namespace Ledger.Features.Reports.Models;

/// <summary>
/// Réglages enregistrés d'un widget, transmis à la modale « Modifier » pour la préremplir.
/// </summary>
/// <param name="Id">Identifiant du widget.</param>
/// <param name="Title">Titre affiché.</param>
/// <param name="WidgetType">Type technique du widget.</param>
/// <param name="WidthCols">Largeur en colonnes.</param>
/// <param name="Period">Période d'analyse.</param>
/// <param name="TopCount">Nombre d'éléments du top.</param>
/// <param name="AccountIds">Comptes propres au widget ; vide pour suivre le tableau de bord.</param>
/// <param name="CategoryIds">Catégories filtrées ; vide pour toutes les catégories.</param>
public sealed record WidgetEditorValues(
    Guid Id,
    string Title,
    string WidgetType,
    int WidthCols,
    string Period,
    int TopCount,
    IReadOnlyList<Guid> AccountIds,
    IReadOnlyList<Guid> CategoryIds)
{
    /// <summary>
    /// Lit les réglages d'un widget enregistré.
    /// </summary>
    /// <param name="widget">Widget du tableau de bord.</param>
    /// <returns>Les réglages à afficher dans la modale.</returns>
    public static WidgetEditorValues From(ReportWidget widget)
    {
        ArgumentNullException.ThrowIfNull(widget);
        var config = WidgetConfigSerializer.Parse(widget.ConfigJson);
        return new WidgetEditorValues(
            widget.Id,
            widget.Title,
            widget.WidgetType,
            widget.WidthCols,
            config.Period,
            config.TopCount,
            config.AccountIds ?? [],
            config.CategoryIds ?? []);
    }
}
