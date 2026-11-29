using Ledger.Features.Reports.Entities;
using Ledger.Features.Reports.Models;

namespace Ledger.Features.Reports.Services;

/// <summary>
/// Contrat du service de gestion des tableaux de bord et de calcul des métriques de reporting.
/// </summary>
public interface IReportService
{
    /// <summary>
    /// Récupère la liste de tous les tableaux de bord de l'utilisateur avec leurs widgets associés.
    /// </summary>
    /// <param name="cancellationToken">Jeton d'annulation de l'opération asynchrone.</param>
    /// <returns>Liste des tableaux de bord ordonnée par date de création.</returns>
    Task<List<ReportDashboard>> GetDashboardsAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Récupère un tableau de bord spécifique par son identifiant unique.
    /// </summary>
    /// <param name="id">Identifiant unique du tableau de bord.</param>
    /// <param name="cancellationToken">Jeton d'annulation de l'opération asynchrone.</param>
    /// <returns>Le tableau de bord correspondant, ou null s'il n'existe pas.</returns>
    Task<ReportDashboard?> GetDashboardByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Crée un nouveau tableau de bord vide.
    /// </summary>
    /// <param name="name">Nom du tableau de bord.</param>
    /// <param name="description">Description optionnelle.</param>
    /// <param name="cancellationToken">Jeton d'annulation de l'opération asynchrone.</param>
    /// <returns>Le tableau de bord créé.</returns>
    Task<ReportDashboard> CreateDashboardAsync(string name, string? description = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Supprime un tableau de bord et tous les widgets qui lui sont rattachés.
    /// </summary>
    /// <param name="id">Identifiant unique du tableau de bord.</param>
    /// <param name="cancellationToken">Jeton d'annulation de l'opération asynchrone.</param>
    /// <returns>Vrai si la suppression a réussi.</returns>
    Task<bool> DeleteDashboardAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Ajoute un widget graphique à un tableau de bord existant.
    /// </summary>
    /// <param name="dashboardId">Identifiant du tableau de bord parent.</param>
    /// <param name="title">Titre affiché du widget.</param>
    /// <param name="widgetType">Type technique du widget.</param>
    /// <param name="widthCols">Largeur en colonnes dans la grille responsive.</param>
    /// <param name="configJson">Configuration JSON personnalisée optionnelle.</param>
    /// <param name="cancellationToken">Jeton d'annulation de l'opération asynchrone.</param>
    /// <returns>L'entité du widget créé.</returns>
    Task<ReportWidget> AddWidgetAsync(Guid dashboardId, string title, string widgetType, int widthCols, string? configJson = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Met à jour le titre, le type, la largeur et la configuration d'un widget d'un tableau de bord de l'utilisateur.
    /// </summary>
    /// <param name="dashboardId">Identifiant du tableau de bord qui porte le widget.</param>
    /// <param name="widgetId">Identifiant unique du widget.</param>
    /// <param name="title">Nouveau titre du widget.</param>
    /// <param name="widgetType">Nouveau type technique du widget.</param>
    /// <param name="widthCols">Nouvelle largeur en colonnes.</param>
    /// <param name="configJson">Nouvelle configuration JSON ; <c>null</c> conserve la configuration actuelle.</param>
    /// <param name="cancellationToken">Jeton d'annulation de l'opération asynchrone.</param>
    /// <returns>
    /// Le widget mis à jour, ou null si le tableau de bord est introuvable pour l'utilisateur
    /// ou ne contient pas ce widget.
    /// </returns>
    Task<ReportWidget?> UpdateWidgetAsync(Guid dashboardId, Guid widgetId, string title, string widgetType, int widthCols, string? configJson = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Supprime un widget d'un tableau de bord.
    /// </summary>
    /// <param name="widgetId">Identifiant unique du widget à supprimer.</param>
    /// <param name="cancellationToken">Jeton d'annulation de l'opération asynchrone.</param>
    /// <returns>Vrai si le widget a été supprimé avec succès.</returns>
    Task<bool> DeleteWidgetAsync(Guid widgetId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Déplace un widget d'un rang vers le haut ou vers le bas dans son tableau de bord,
    /// puis renumérote l'ordre d'affichage de tous les widgets du tableau de bord à partir de 1.
    /// </summary>
    /// <param name="widgetId">Identifiant unique du widget à déplacer.</param>
    /// <param name="direction">Sens du déplacement.</param>
    /// <param name="cancellationToken">Jeton d'annulation de l'opération asynchrone.</param>
    /// <returns>Vrai si le widget a changé de rang ; faux s'il est introuvable ou déjà en bord de grille.</returns>
    Task<bool> MoveWidgetAsync(Guid widgetId, WidgetMoveDirection direction, CancellationToken cancellationToken = default);

    /// <summary>
    /// Applique l'ordre complet des widgets d'un tableau de bord, puis renumérote leur ordre d'affichage à partir de 1.
    /// </summary>
    /// <param name="dashboardId">Identifiant du tableau de bord de l'utilisateur courant.</param>
    /// <param name="orderedWidgetIds">Identifiants de tous les widgets du tableau de bord, dans le nouvel ordre, chacun une seule fois.</param>
    /// <param name="cancellationToken">Jeton d'annulation de l'opération asynchrone.</param>
    /// <returns>
    /// Vrai si l'ordre a été enregistré ; faux si le tableau de bord est introuvable pour l'utilisateur ou si la liste
    /// ne correspond pas exactement à ses widgets (identifiant étranger, inconnu, manquant ou répété).
    /// </returns>
    Task<bool> ReorderWidgetsAsync(Guid dashboardId, IReadOnlyList<Guid> orderedWidgetIds, CancellationToken cancellationToken = default);

    /// <summary>
    /// Calcule les séries de données et métriques pour un widget donné.
    /// </summary>
    /// <param name="widget">Entité du widget à évaluer.</param>
    /// <param name="cancellationToken">Jeton d'annulation de l'opération asynchrone.</param>
    /// <returns>DTO contenant les métriques et données de rendu graphique.</returns>
    Task<WidgetDataDto> ComputeWidgetDataAsync(ReportWidget widget, CancellationToken cancellationToken = default);

    /// <summary>
    /// Calcule simultanément les séries de données pour l'ensemble des widgets d'un tableau de bord.
    /// </summary>
    /// <param name="dashboardId">Identifiant unique du tableau de bord.</param>
    /// <param name="cancellationToken">Jeton d'annulation de l'opération asynchrone.</param>
    /// <returns>Liste des données calculées pour chaque widget.</returns>
    Task<List<WidgetDataDto>> ComputeDashboardDataAsync(Guid dashboardId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Calcule les widgets d'un tableau de bord sur une sélection de comptes ponctuelle, sans l'enregistrer.
    /// Un widget qui possède sa propre liste de comptes la conserve.
    /// </summary>
    /// <param name="dashboardId">Identifiant unique du tableau de bord.</param>
    /// <param name="accountIds">Comptes à analyser ; une liste vide signifie « tous les comptes ».</param>
    /// <param name="cancellationToken">Jeton d'annulation de l'opération asynchrone.</param>
    /// <returns>Liste des données calculées pour chaque widget.</returns>
    Task<List<WidgetDataDto>> ComputeDashboardDataAsync(Guid dashboardId, IReadOnlyCollection<Guid> accountIds, CancellationToken cancellationToken = default);

    /// <summary>
    /// Renvoie les comptes analysés par défaut par un tableau de bord : la sélection enregistrée,
    /// ou à défaut les comptes courants actifs (groupe Liquid).
    /// </summary>
    /// <param name="dashboardId">Identifiant unique du tableau de bord.</param>
    /// <param name="cancellationToken">Jeton d'annulation de l'opération asynchrone.</param>
    /// <returns>Identifiants des comptes ; une liste vide signifie « tous les comptes ».</returns>
    Task<IReadOnlyList<Guid>> GetDashboardAccountIdsAsync(Guid dashboardId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Enregistre la sélection de comptes par défaut d'un tableau de bord.
    /// </summary>
    /// <param name="dashboardId">Identifiant unique du tableau de bord.</param>
    /// <param name="accountIds">Comptes à analyser ; une liste vide signifie « tous les comptes ».</param>
    /// <param name="cancellationToken">Jeton d'annulation de l'opération asynchrone.</param>
    /// <returns><c>true</c> si le tableau de bord existe et a été mis à jour.</returns>
    Task<bool> SaveDashboardAccountIdsAsync(Guid dashboardId, IReadOnlyCollection<Guid> accountIds, CancellationToken cancellationToken = default);

    /// <summary>
    /// Réinitialise le tableau de bord principal avec les widgets par défaut du système.
    /// </summary>
    /// <param name="cancellationToken">Jeton d'annulation de l'opération asynchrone.</param>
    Task ResetDefaultDashboardAsync(CancellationToken cancellationToken = default);
}
