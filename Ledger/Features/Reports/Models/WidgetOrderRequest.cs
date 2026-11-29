namespace Ledger.Features.Reports.Models;

/// <summary>
/// Corps JSON envoyé par la page après un glisser-déposer ou un clic sur « Monter » / « Descendre ».
/// </summary>
/// <param name="DashboardId">Tableau de bord affiché.</param>
/// <param name="WidgetIds">Identifiants de tous ses widgets, dans l'ordre de la grille.</param>
public sealed record WidgetOrderRequest(Guid DashboardId, IReadOnlyList<Guid> WidgetIds);
