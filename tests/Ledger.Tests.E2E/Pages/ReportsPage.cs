using Microsoft.Playwright;

namespace Ledger.Tests.E2E.Pages;

/// <summary>
/// Page Object représentant la page des rapports et tableaux de bord /Reports.
/// </summary>
public sealed class ReportsPage(IPage page) : BasePage(page)
{
    private ILocator PageTitle => Page.Locator("h1.h3");
    private ILocator DashboardsTab => Page.Locator("a.nav-link[href*='tab=dashboards']");
    private ILocator PivotTab => Page.Locator("a.nav-link[href*='tab=pivot']");
    private ILocator AddWidgetModal => Page.Locator("#addWidgetModal");

    /// <summary>
    /// Navigue directement vers la page des rapports.
    /// </summary>
    public Task NavigateAsync(string baseUrl)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(baseUrl);
        var url = new Uri(new Uri(baseUrl), "/Reports").ToString();
        return Page.GotoAsync(url);
    }

    /// <summary>
    /// Vérifie si la page des rapports est chargée.
    /// </summary>
    public Task<bool> IsPageLoadedAsync() => PageTitle.IsVisibleAsync();

    /// <summary>
    /// Récupère le titre principal de la page.
    /// </summary>
    public async Task<string> GetTitleTextAsync()
    {
        return (await PageTitle.InnerTextAsync()).Trim();
    }

    /// <summary>
    /// Clique sur l'onglet du tableau croisé dynamique (TCD).
    /// </summary>
    public Task ClickPivotTabAsync() => PivotTab.ClickAsync();

    /// <summary>
    /// Indique si l'onglet Tableaux de bord est actif.
    /// </summary>
    public async Task<bool> IsDashboardsTabActiveAsync()
    {
        var classAttr = await DashboardsTab.GetAttributeAsync("class");
        return classAttr != null && classAttr.Contains("active", StringComparison.Ordinal);
    }

    /// <summary>
    /// Ajoute un widget au tableau de bord affiché via la modale d'ajout, puis attend le rechargement de la page.
    /// </summary>
    public async Task AddWidgetAsync(string title, string widgetType, string period)
    {
        await Page.GetByRole(AriaRole.Button, new() { Name = "Ajouter un widget" }).First.ClickAsync();
        await AddWidgetModal.GetByLabel("Titre du widget").FillAsync(title);
        await AddWidgetModal.GetByLabel("Type de visualisation").SelectOptionAsync(widgetType);
        await AddWidgetModal.GetByLabel("Période d'analyse").SelectOptionAsync(period);
        await AddWidgetModal.GetByRole(AriaRole.Button, new() { Name = "Enregistrer" }).ClickAsync();
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);
    }

    /// <summary>
    /// Ouvre la modale « Modifier » du widget portant ce titre, remplace son titre et sa période,
    /// puis enregistre et attend le rechargement de la page.
    /// </summary>
    public async Task EditWidgetAsync(string widgetTitle, string newTitle, string period)
    {
        var card = WidgetCard(widgetTitle);
        await card.GetByRole(AriaRole.Button, new() { Name = $"Actions du widget {widgetTitle}" }).ClickAsync();
        await card.GetByRole(AriaRole.Button, new() { Name = "Modifier", Exact = true }).ClickAsync();
        await AddWidgetModal.GetByLabel("Titre du widget").FillAsync(newTitle);
        await AddWidgetModal.GetByLabel("Période d'analyse").SelectOptionAsync(period);
        await AddWidgetModal.GetByRole(AriaRole.Button, new() { Name = "Enregistrer" }).ClickAsync();
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);
    }

    /// <summary>
    /// Libellé de période affiché sous la valeur du KPI du widget portant ce titre.
    /// </summary>
    public ILocator KpiSubtextOf(string widgetTitle) => WidgetCard(widgetTitle).GetByTestId("kpi-subtext");

    /// <summary>
    /// Titre de la modale d'ajout et de modification de widget.
    /// </summary>
    public ILocator WidgetModalTitle => AddWidgetModal.Locator("#addWidgetModalLabel");

    /// <summary>
    /// Valeur affichée par le KPI du widget portant ce titre.
    /// </summary>
    public ILocator KpiValueOf(string widgetTitle) =>
        Page.GetByTestId("report-widget").Filter(new() { HasText = widgetTitle }).GetByTestId("kpi-value");

    /// <summary>
    /// Coche uniquement les comptes nommés dans le sélecteur du tableau de bord, puis l'enregistre comme défaut.
    /// </summary>
    public async Task SaveDashboardAccountsAsDefaultAsync(params string[] accountNames)
    {
        var form = await SelectDashboardAccountsAsync(accountNames);
        await form.GetByRole(AriaRole.Button, new() { Name = "Enregistrer par défaut" }).ClickAsync();
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);
    }

    /// <summary>
    /// Titres des widgets du tableau de bord affiché, dans l'ordre de la grille.
    /// </summary>
    public async Task<IReadOnlyList<string>> GetWidgetTitlesAsync()
    {
        var titles = await Page.GetByTestId("report-widget").GetByRole(AriaRole.Heading, new() { Level = 6 }).AllInnerTextsAsync();
        return titles.Select(t => t.Trim()).ToList();
    }

    /// <summary>
    /// Ouvre le menu du widget portant ce titre et le déplace d'un rang avec le bouton nommé (« Monter » ou « Descendre »),
    /// puis attend la réponse de l'enregistrement de l'ordre, sans rechargement de la page.
    /// </summary>
    public async Task MoveWidgetAsync(string widgetTitle, string moveButtonName)
    {
        var card = WidgetCard(widgetTitle);
        await card.GetByRole(AriaRole.Button, new() { Name = $"Actions du widget {widgetTitle}" }).ClickAsync();
        await Page.RunAndWaitForResponseAsync(
            () => card.GetByRole(AriaRole.Button, new() { Name = moveButtonName, Exact = true }).ClickAsync(),
            IsReorderResponse);
    }

    /// <summary>
    /// Glisse le widget portant ce titre par sa poignée jusqu'à la première place de la grille,
    /// puis attend la réponse de l'enregistrement de l'ordre.
    /// </summary>
    public async Task DragWidgetToFrontAsync(string widgetTitle)
    {
        var handle = WidgetCard(widgetTitle).GetByTestId("widget-drag-handle");
        var source = await handle.BoundingBoxAsync()
            ?? throw new InvalidOperationException($"La poignée du widget « {widgetTitle} » n'est pas visible.");
        var target = await Page.GetByTestId("report-widget").First.BoundingBoxAsync()
            ?? throw new InvalidOperationException("Le premier widget de la grille n'est pas visible.");

        await Page.Mouse.MoveAsync(source.X + (source.Width / 2), source.Y + (source.Height / 2));
        await Page.Mouse.DownAsync();
        await Page.Mouse.MoveAsync(target.X + 5, target.Y + (target.Height / 2), new() { Steps = 25 });
        await Page.RunAndWaitForResponseAsync(() => Page.Mouse.UpAsync(), IsReorderResponse);
    }

    /// <summary>
    /// Pose une marque sur le document courant, perdue si la page est rechargée.
    /// </summary>
    public Task MarkCurrentDocumentAsync() => Page.EvaluateAsync("() => { window.__reportsE2eMarker = true; }");

    /// <summary>
    /// Indique si le document marqué par <see cref="MarkCurrentDocumentAsync"/> est toujours celui qui est affiché.
    /// </summary>
    public Task<bool> IsMarkedDocumentStillLoadedAsync() => Page.EvaluateAsync<bool>("() => window.__reportsE2eMarker === true");

    /// <summary>
    /// Recharge la page et attend la fin des requêtes.
    /// </summary>
    public async Task ReloadAsync()
    {
        await Page.ReloadAsync();
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);
    }

    /// <summary>
    /// Fait répondre 500 à tout enregistrement de l'ordre des widgets, pour observer le retour arrière de la page.
    /// </summary>
    public Task SimulateReorderFailureAsync() =>
        Page.RouteAsync("**/*handler=ReorderWidgets*", route => route.FulfillAsync(new() { Status = 500 }));

    /// <summary>
    /// Message affiché quand le nouvel ordre des widgets n'a pas pu être enregistré.
    /// </summary>
    public ILocator WidgetOrderError => Page.GetByTestId("widget-order-error");

    private ILocator WidgetCard(string widgetTitle) =>
        Page.GetByTestId("report-widget").Filter(new() { Has = Page.GetByRole(AriaRole.Heading, new() { Name = widgetTitle, Exact = true }) });

    private static bool IsReorderResponse(IResponse response) =>
        response.Url.Contains("handler=ReorderWidgets", StringComparison.Ordinal);

    /// <summary>
    /// Coche uniquement les comptes nommés dans le sélecteur du tableau de bord, puis applique la sélection sans l'enregistrer.
    /// </summary>
    public async Task ApplyDashboardAccountsAsync(params string[] accountNames)
    {
        var form = await SelectDashboardAccountsAsync(accountNames);
        await form.GetByRole(AriaRole.Button, new() { Name = "Appliquer" }).ClickAsync();
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);
    }

    /// <summary>
    /// Bouton du sélecteur de comptes du tableau de bord, qui résume la sélection active.
    /// </summary>
    public ILocator DashboardAccountsToggle => Page.GetByTestId("dashboard-accounts-toggle");

    private async Task<ILocator> SelectDashboardAccountsAsync(string[] accountNames)
    {
        await DashboardAccountsToggle.ClickAsync();
        var form = Page.GetByTestId("dashboard-accounts-form");
        foreach (var checkbox in await form.GetByRole(AriaRole.Checkbox).AllAsync())
        {
            await checkbox.UncheckAsync();
        }

        foreach (var name in accountNames)
        {
            await form.GetByLabel(name, new() { Exact = true }).CheckAsync();
        }

        return form;
    }

    /// <summary>
    /// Indique si l'onglet TCD est actif.
    /// </summary>
    public async Task<bool> IsPivotTabActiveAsync()
    {
        var classAttr = await PivotTab.GetAttributeAsync("class");
        return classAttr != null && classAttr.Contains("active", StringComparison.Ordinal);
    }

    /// <summary>
    /// Ouvre l'onglet TCD du mois en cours avec le filtre de sens, la dimension de lignes et la métrique donnés.
    /// </summary>
    public Task NavigateToCurrentMonthPivotAsync(string baseUrl, string flowFilter, string rowDimension, string metricType = "Sum")
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(baseUrl);
        var query = $"/Reports?tab=pivot&FlowFilter={flowFilter}&RowDimension={rowDimension}&ColumnDimension=Month&MetricType={metricType}&PeriodPreset=CurrentMonth";
        return Page.GotoAsync(new Uri(new Uri(baseUrl), query).ToString());
    }

    /// <summary>
    /// Cellule « Total » d'une ligne du pied du TCD : <c>income</c>, <c>expense</c>, <c>savings</c> ou <c>balance</c>.
    /// </summary>
    public ILocator PivotFooterTotalOf(string footerRow) => Page.GetByTestId($"pivot-footer-{footerRow}-total");

    /// <summary>
    /// Ligne entière du pied du TCD : <c>income</c>, <c>expense</c>, <c>savings</c> ou <c>balance</c>.
    /// </summary>
    public ILocator PivotFooterRow(string footerRow) => Page.GetByTestId($"pivot-footer-{footerRow}");

    /// <summary>
    /// Solde signé affiché au-dessus de la grille du TCD.
    /// </summary>
    public ILocator PivotHeaderTotal => Page.GetByTestId("pivot-header-total");
}
