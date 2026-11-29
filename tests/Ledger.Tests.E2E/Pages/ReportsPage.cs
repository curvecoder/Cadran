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
    /// Valeur affichée par le KPI du widget portant ce titre.
    /// </summary>
    public ILocator KpiValueOf(string widgetTitle) =>
        Page.GetByTestId("report-widget").Filter(new() { HasText = widgetTitle }).GetByTestId("kpi-value");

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
    /// puis attend le rechargement de la page.
    /// </summary>
    public async Task MoveWidgetAsync(string widgetTitle, string moveButtonName)
    {
        var card = Page.GetByTestId("report-widget").Filter(new() { Has = Page.GetByRole(AriaRole.Heading, new() { Name = widgetTitle, Exact = true }) });
        await card.GetByRole(AriaRole.Button, new() { Name = $"Actions du widget {widgetTitle}" }).ClickAsync();
        await card.GetByRole(AriaRole.Button, new() { Name = moveButtonName, Exact = true }).ClickAsync();
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);
    }

    /// <summary>
    /// Indique si l'onglet TCD est actif.
    /// </summary>
    public async Task<bool> IsPivotTabActiveAsync()
    {
        var classAttr = await PivotTab.GetAttributeAsync("class");
        return classAttr != null && classAttr.Contains("active", StringComparison.Ordinal);
    }
}
