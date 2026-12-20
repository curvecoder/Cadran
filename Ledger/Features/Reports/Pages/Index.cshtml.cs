using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using Ledger.Features.Accounts.Entities;
using Ledger.Features.Categories.Entities;
using Ledger.Features.Reports.Entities;
using Ledger.Features.Reports.Models;
using Ledger.Features.Reports.Services;
using Ledger.Infrastructure.Configuration;
using Ledger.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;

namespace Ledger.Features.Reports.Pages;

[Authorize]
public class IndexModel(
    IReportService reportService,
    IPivotReportService pivotService,
    AppDbContext dbContext,
    ILocalizedEntityService localizedEntityService,
    IStringLocalizer localizer) : PageModel
{
    // Gestion de l'onglet actif : "dashboards" ou "pivot"
    public string ActiveTab { get; set; } = "dashboards";

    // Dashboard state
    public List<ReportDashboard> Dashboards { get; set; } = new();
    public ReportDashboard? CurrentDashboard { get; set; }
    public List<WidgetDataDto> WidgetDataList { get; set; } = new();
    public List<Category> AvailableCategories { get; set; } = new();
    public List<BankAccount> AvailableAccounts { get; set; } = new();
    public Dictionary<Guid, string> CategoryTranslations { get; set; } = new();
    public Guid? SelectedDashboardId { get; set; }

    /// <summary>Sélection de comptes ponctuelle transmise par l'URL ou le formulaire du tableau de bord.</summary>
    [BindProperty(SupportsGet = true)]
    public List<Guid> AccountIds { get; set; } = new();

    public IReadOnlyList<Guid> DashboardAccountIds { get; set; } = [];
    public bool IsDashboardAccountSelectionSaved { get; set; } = true;

    [BindProperty]
    public DashboardInput DashInput { get; set; } = new();

    [BindProperty]
    public WidgetInput WidgInput { get; set; } = new();

    /// <summary>Réglages enregistrés de chaque widget du tableau de bord affiché, pour préremplir la modale « Modifier ».</summary>
    public IReadOnlyDictionary<Guid, WidgetEditorValues> WidgetEditors { get; private set; } = new Dictionary<Guid, WidgetEditorValues>();

    /// <summary>Messages localisés du dernier rejet de la modale de widget.</summary>
    public IReadOnlyList<string> WidgetValidationErrors { get; private set; } = [];

    /// <summary>Vrai quand la page doit rouvrir la modale de widget avec la saisie refusée.</summary>
    public bool IsWidgetModalReopened { get; private set; }

    // Pivot Table (TCD) state
    [BindProperty(SupportsGet = true)]
    public PivotQueryDto PivotQuery { get; set; } = new();

    [BindProperty(SupportsGet = true)]
    public Guid? SavedViewId { get; set; }

    public PivotResultDto? PivotResult { get; set; }
    public List<SavedPivotReport> SavedViews { get; set; } = new();
    public SavedPivotReport? CurrentSavedView { get; set; }

    [BindProperty]
    public SavePivotInput SavePivot { get; set; } = new();

    public class DashboardInput
    {
        public Guid? Id { get; set; }

        [Required(ErrorMessage = "Common.Required")]
        public string Name { get; set; } = string.Empty;

        public string? Description { get; set; }
    }

    public sealed record WidgetInput
    {
        public Guid? Id { get; set; }
        public Guid DashboardId { get; set; }

        [Required(ErrorMessage = "Common.Required")]
        public string Title { get; set; } = string.Empty;

        [Required(ErrorMessage = "Common.Required")]
        public string WidgetType { get; set; } = "ChartDoughnutExpenses";

        public int WidthCols { get; set; } = 6;
        public string Period { get; set; } = "current_month";
        public int TopCount { get; set; } = 5;
        public List<Guid> AccountIds { get; set; } = new();
        public List<Guid> CategoryIds { get; set; } = new();
    }

    public class SavePivotInput
    {
        public Guid? Id { get; set; }

        [Required(ErrorMessage = "Common.Required")]
        public string Name { get; set; } = string.Empty;

        public string? Description { get; set; }
        public bool IsDefault { get; set; } = false;
        public string SerializedQueryJson { get; set; } = "{}";
    }

    public async Task OnGetAsync(string? tab, Guid? dashboardId, Guid? savedViewId, CancellationToken cancellationToken = default)
    {
        ActiveTab = string.Equals(tab, "pivot", StringComparison.OrdinalIgnoreCase) ? "pivot" : "dashboards";
        SelectedDashboardId = dashboardId;
        SavedViewId = savedViewId;

        await LoadDataAsync(cancellationToken);

        if (string.Equals(ActiveTab, "pivot", StringComparison.Ordinal))
        {
            await LoadPivotDataAsync(cancellationToken);
        }
    }

    public async Task<IActionResult> OnPostCreateDashboardAsync(CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(DashInput.Name))
        {
            TempData["ErrorMessage"] = localizer["Reports.DashboardNameRequired"].Value;
            return RedirectToPage(new { tab = "dashboards" });
        }

        var created = await reportService.CreateDashboardAsync(DashInput.Name, DashInput.Description, cancellationToken);
        TempData["SuccessMessage"] = localizer["Reports.DashboardCreatedSuccess"].Value;
        return RedirectToPage(new { tab = "dashboards", dashboardId = created.Id });
    }

    public async Task<IActionResult> OnPostDeleteDashboardAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await reportService.DeleteDashboardAsync(id, cancellationToken);
        TempData["SuccessMessage"] = localizer["Reports.DashboardDeletedSuccess"].Value;
        return RedirectToPage(new { tab = "dashboards" });
    }

    public async Task<IActionResult> OnPostResetPresetsAsync(CancellationToken cancellationToken = default)
    {
        await reportService.ResetDefaultDashboardAsync(cancellationToken);
        TempData["SuccessMessage"] = localizer["Reports.PresetsResetSuccess"].Value;
        return RedirectToPage(new { tab = "dashboards" });
    }

    public async Task<IActionResult> OnPostSaveWidgetAsync(CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(WidgInput.Title))
        {
            TempData["ErrorMessage"] = localizer["Reports.WidgetTitleRequired"].Value;
            return RedirectToPage(new { tab = "dashboards", dashboardId = WidgInput.DashboardId });
        }

        var configJson = BuildWidgetConfigJson();

        if (WidgInput.Id.HasValue && WidgInput.Id.Value != Guid.Empty)
        {
            await reportService.UpdateWidgetAsync(WidgInput.DashboardId, WidgInput.Id.Value, WidgInput.Title, WidgInput.WidgetType, WidgInput.WidthCols, configJson, cancellationToken);
            TempData["SuccessMessage"] = localizer["Reports.WidgetUpdatedSuccess"].Value;
        }
        else
        {
            await reportService.AddWidgetAsync(WidgInput.DashboardId, WidgInput.Title, WidgInput.WidgetType, WidgInput.WidthCols, configJson, cancellationToken);
            TempData["SuccessMessage"] = localizer["Reports.WidgetAddedSuccess"].Value;
        }

        return RedirectToPage(new { tab = "dashboards", dashboardId = WidgInput.DashboardId });
    }

    public async Task<IActionResult> OnPostUpdateWidgetAsync(CancellationToken cancellationToken = default)
    {
        // ModelState.IsValid n'est pas consulté : DashInput et SavePivot, liés à chaque POST, y portent leurs propres erreurs.
        var errorKeys = WidgetSettingsValidator.Validate(WidgInput.Title, WidgInput.WidgetType, WidgInput.WidthCols, WidgInput.Period, WidgInput.TopCount);
        if (errorKeys.Count > 0 || WidgInput.Id is not Guid widgetId)
        {
            WidgetValidationErrors = errorKeys.Select(key => localizer[key].Value).ToList();
            IsWidgetModalReopened = true;
            ActiveTab = "dashboards";
            SelectedDashboardId = WidgInput.DashboardId;
            await LoadDataAsync(cancellationToken);
            return Page();
        }

        var updated = await reportService.UpdateWidgetAsync(
            WidgInput.DashboardId, widgetId, WidgInput.Title, WidgInput.WidgetType, WidgInput.WidthCols, BuildWidgetConfigJson(), cancellationToken);
        TempData[updated is null ? "ErrorMessage" : "SuccessMessage"] =
            localizer[updated is null ? "Reports.WidgetNotFound" : "Reports.WidgetUpdatedSuccess"].Value;
        return RedirectToPage(new { tab = "dashboards", dashboardId = WidgInput.DashboardId });
    }

    private string BuildWidgetConfigJson()
    {
        return WidgetConfigSerializer.Serialize(new WidgetConfigDto
        {
            Period = WidgInput.Period,
            TopCount = WidgInput.TopCount > 0 ? WidgInput.TopCount : 5,
            AccountIds = WidgInput.AccountIds.Count > 0 ? WidgInput.AccountIds : null,
            CategoryIds = WidgInput.CategoryIds.Count > 0 ? WidgInput.CategoryIds : null
        });
    }

    public async Task<IActionResult> OnPostApplyDashboardAccountsAsync(Guid dashboardId, CancellationToken cancellationToken = default)
    {
        // Une sélection vide dans l'URL ramènerait au défaut enregistré : « aucun compte coché » est donc
        // traduit explicitement en « tous les comptes actifs ».
        var accountIds = AccountIds.Count > 0
            ? AccountIds
            : await dbContext.BankAccounts.Where(a => !a.IsArchived).Select(a => a.Id).ToListAsync(cancellationToken);

        return RedirectToPage(new { tab = "dashboards", dashboardId, accountIds });
    }

    public async Task<IActionResult> OnPostSaveDashboardAccountsAsync(Guid dashboardId, CancellationToken cancellationToken = default)
    {
        var saved = await reportService.SaveDashboardAccountIdsAsync(dashboardId, AccountIds, cancellationToken);
        TempData[saved ? "SuccessMessage" : "ErrorMessage"] = localizer[saved ? "Reports.AccountsSavedSuccess" : "Reports.DashboardNotFound"].Value;
        return RedirectToPage(new { tab = "dashboards", dashboardId });
    }

    public async Task<IActionResult> OnPostMoveWidgetAsync(Guid widgetId, Guid dashboardId, WidgetMoveDirection direction, CancellationToken cancellationToken = default)
    {
        await reportService.MoveWidgetAsync(widgetId, direction, cancellationToken);
        return RedirectToPage(new { tab = "dashboards", dashboardId });
    }

    public async Task<IActionResult> OnPostReorderWidgetsAsync([FromBody] WidgetOrderRequest? request, CancellationToken cancellationToken = default)
    {
        // Appel fetch sans rechargement : la page restaure l'ordre précédent sur tout statut d'échec,
        // d'où une réponse vide plutôt qu'une redirection PRG.
        if (request?.WidgetIds is null) return BadRequest();

        var reordered = await reportService.ReorderWidgetsAsync(request.DashboardId, request.WidgetIds, cancellationToken);
        return reordered ? new NoContentResult() : BadRequest();
    }

    public async Task<IActionResult> OnPostDeleteWidgetAsync(Guid widgetId, Guid dashboardId, CancellationToken cancellationToken = default)
    {
        await reportService.DeleteWidgetAsync(widgetId, cancellationToken);
        TempData["SuccessMessage"] = localizer["Reports.WidgetDeletedSuccess"].Value;
        return RedirectToPage(new { tab = "dashboards", dashboardId });
    }

    // =========================================================================
    // HANDLERS TCD (PIVOT TABLE)
    // =========================================================================

    public async Task<IActionResult> OnPostSavePivotViewAsync(CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(SavePivot.Name))
        {
            TempData["ErrorMessage"] = localizer["Reports.PivotViewNameRequired"].Value;
            return RedirectToPage(new { tab = "pivot" });
        }

        var queryToSave = TryDeserializePivotQuery(SavePivot.SerializedQueryJson, PivotQuery);

        var saved = await pivotService.SavePivotReportAsync(
            SavePivot.Name,
            SavePivot.Description,
            queryToSave,
            SavePivot.Id,
            SavePivot.IsDefault,
            cancellationToken);

        TempData["SuccessMessage"] = localizer["Reports.PivotViewSavedSuccess"].Value;
        return RedirectToPage(new { tab = "pivot", savedViewId = saved.Id });
    }

    public async Task<IActionResult> OnPostDeletePivotViewAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await pivotService.DeleteSavedPivotReportAsync(id, cancellationToken);
        TempData["SuccessMessage"] = localizer["Reports.PivotViewDeletedSuccess"].Value;
        return RedirectToPage(new { tab = "pivot" });
    }

    public async Task<IActionResult> OnGetCellTransactionsAsync(string rowKey, string colKey, string? rowLabel, string? colLabel, CancellationToken cancellationToken = default)
    {
        var detail = await pivotService.GetCellDetailAsync(PivotQuery, rowKey, colKey, cancellationToken);
        if (!string.IsNullOrWhiteSpace(rowLabel)) detail.RowLabel = rowLabel;
        if (!string.IsNullOrWhiteSpace(colLabel)) detail.ColumnLabel = colLabel;
        return new JsonResult(detail);
    }

    private async Task LoadDataAsync(CancellationToken cancellationToken = default)
    {
        Dashboards = await reportService.GetDashboardsAsync(cancellationToken);

        if (SelectedDashboardId.HasValue)
        {
            CurrentDashboard = Dashboards.FirstOrDefault(d => d.Id == SelectedDashboardId.Value);
        }

        if (CurrentDashboard == null)
        {
            CurrentDashboard = Dashboards.FirstOrDefault(d => d.IsDefault) ?? Dashboards.FirstOrDefault();
        }

        if (CurrentDashboard != null)
        {
            SelectedDashboardId = CurrentDashboard.Id;
            WidgetEditors = CurrentDashboard.Widgets.ToDictionary(w => w.Id, WidgetEditorValues.From);
            if (string.Equals(ActiveTab, "dashboards", StringComparison.Ordinal))
            {
                IsDashboardAccountSelectionSaved = AccountIds.Count == 0;
                DashboardAccountIds = IsDashboardAccountSelectionSaved
                    ? await reportService.GetDashboardAccountIdsAsync(CurrentDashboard.Id, cancellationToken)
                    : AccountIds;
                WidgetDataList = await reportService.ComputeDashboardDataAsync(CurrentDashboard.Id, DashboardAccountIds, cancellationToken);
            }
        }

        AvailableCategories = await dbContext.Categories
            .OrderBy(c => c.Name)
            .ToListAsync(cancellationToken);

        var catIds = AvailableCategories.Select(c => c.Id).ToList();
        CategoryTranslations = await localizedEntityService.GetTranslationsAsync("Category", catIds, "Name", cancellationToken: cancellationToken);

        AvailableAccounts = await dbContext.BankAccounts
            .Where(a => !a.IsArchived)
            .OrderBy(a => a.Name)
            .ToListAsync(cancellationToken);
    }

    private async Task LoadPivotDataAsync(CancellationToken cancellationToken = default)
    {
        SavedViews = await pivotService.GetSavedPivotReportsAsync(cancellationToken);

        bool hasExplicitFilterParams = Request.Query.ContainsKey("FlowFilter")
            || Request.Query.ContainsKey("RowDimension")
            || Request.Query.ContainsKey("ColumnDimension")
            || Request.Query.ContainsKey("MetricType")
            || Request.Query.ContainsKey("PeriodPreset")
            || Request.Query.ContainsKey("SearchTerm")
            || Request.Query.ContainsKey("StartDate")
            || Request.Query.ContainsKey("EndDate")
            || Request.Query.ContainsKey("SelectedAccountIds");

        if (SavedViewId.HasValue)
        {
            CurrentSavedView = SavedViews.FirstOrDefault(s => s.Id == SavedViewId.Value);
            // Si l'utilisateur n'a pas soumis de changement manuel de filtre via le formulaire,
            // on charge la configuration sauvegardée. S'il a cliqué sur un sélecteur (submit),
            // ses valeurs liées (Model.PivotQuery) sont conservées et actives !
            if (CurrentSavedView != null && !hasExplicitFilterParams)
            {
                PivotQuery = TryDeserializePivotQuery(CurrentSavedView.ConfigJson, PivotQuery);
            }
        }
        else if (!hasExplicitFilterParams)
        {
            // Vérifier si une vue par défaut existe
            var defaultView = SavedViews.FirstOrDefault(s => s.IsDefault);
            if (defaultView != null)
            {
                CurrentSavedView = defaultView;
                SavedViewId = defaultView.Id;
                PivotQuery = TryDeserializePivotQuery(defaultView.ConfigJson, PivotQuery);
            }
            else
            {
                await PreselectDefaultDashboardAccountsAsync(cancellationToken);
            }
        }

        PivotResult = await pivotService.ComputePivotAsync(PivotQuery, cancellationToken);
    }

    // Sans filtre explicite ni vue par défaut, le TCD analyse les mêmes comptes que le tableau de bord principal,
    // pour ne pas additionner livrets et comptes courants dans l'analyse budgétaire.
    private async Task PreselectDefaultDashboardAccountsAsync(CancellationToken cancellationToken)
    {
        var defaultDashboard = Dashboards.FirstOrDefault(d => d.IsDefault) ?? Dashboards.FirstOrDefault();
        if (defaultDashboard == null) return;

        var accountIds = await reportService.GetDashboardAccountIdsAsync(defaultDashboard.Id, cancellationToken);
        PivotQuery.SelectedAccountIds = accountIds.Count > 0 ? accountIds.ToList() : null;
    }

    private static PivotQueryDto TryDeserializePivotQuery(string? json, PivotQueryDto fallback)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return fallback;
        }

        try
        {
            return JsonSerializer.Deserialize<PivotQueryDto>(json) ?? fallback;
        }
        catch (JsonException)
        {
            // Repli gracieux : si la configuration de la vue croisée est invalide, retourner la configuration par défaut
            return fallback;
        }
    }
}
