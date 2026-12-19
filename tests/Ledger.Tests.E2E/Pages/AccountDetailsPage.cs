using Microsoft.Playwright;

namespace Ledger.Tests.E2E.Pages;

/// <summary>
/// Page Object de la page /Accounts/Details/{id}.
/// </summary>
public sealed class AccountDetailsPage(IPage page) : BasePage(page)
{
    /// <summary>
    /// Titre principal de la page.
    /// </summary>
    public ILocator MainHeading => Page.GetByRole(AriaRole.Heading, new() { Level = 1 });

    public ManualEntryComponent ManualEntry { get; } = new(page);

    public ILocator SearchTermInput => Page.GetByPlaceholder("Libellé, référence, note...");

    public Task<IResponse?> NavigateWithSearchAsync(string baseUrl, Guid accountId, string searchTerm) =>
        Page.GotoAsync($"{baseUrl}/Accounts/Details/{accountId}?SearchTerm={Uri.EscapeDataString(searchTerm)}");

    public ILocator EditRuleDialog => Page.GetByRole(AriaRole.Dialog, new() { Name = "Modifier la règle automatique" });

    public ILocator EditRecurringDialog => Page.GetByRole(AriaRole.Dialog, new() { Name = "Modifier la charge récurrente" });

    public ILocator QuickRuleSelect => Page.GetByTestId("quick-rule-select");

    public ILocator QuickRuleNameInput => Page.GetByLabel("Nom de la règle");

    public ILocator QuickRecurringNameInput => Page.GetByLabel("Nom usuel ou descriptif");

    public ILocator StatusButton(Guid transactionId) => Page.GetByTestId($"status-open-{transactionId}");

    /// <summary>Ouvre le menu des statuts de la ligne et choisit un statut par son nom.</summary>
    public async Task ChangeStatusAsync(Guid transactionId, string statusName)
    {
        await StatusButton(transactionId).ClickAsync();
        await Page.Locator($"#status-dropdown-{transactionId}").GetByRole(AriaRole.Button, new() { Name = statusName }).ClickAsync();
    }

    public ILocator ColumnHeader(string name) => Page.GetByRole(AriaRole.Columnheader, new() { Name = name, Exact = true });

    /// <summary>Clés des colonnes de la première ligne d'opération, dans l'ordre affiché.</summary>
    public Task<string[]> FirstRowColumnKeysAsync() =>
        Page.GetByTestId("transactions-table").Locator("tbody tr").First.Locator("td[data-col-key]")
            .EvaluateAllAsync<string[]>("cells => cells.filter(c => !c.classList.contains('d-none')).map(c => c.dataset.colKey)");

    /// <summary>Clés des en-têtes visibles, dans l'ordre affiché.</summary>
    public Task<string[]> HeaderColumnKeysAsync() =>
        Page.GetByTestId("transactions-table").Locator("thead th[data-col-key]")
            .EvaluateAllAsync<string[]>("cells => cells.filter(c => !c.classList.contains('d-none')).map(c => c.dataset.colKey)");

    public async Task HideColumnAsync(string label)
    {
        await Page.GetByRole(AriaRole.Button, new() { Name = "Colonnes" }).ClickAsync();
        var saved = Page.WaitForResponseAsync(r => r.Url.Contains("handler=SaveColumnsConfig", StringComparison.Ordinal));
        await Page.GetByTestId("columns-menu").GetByLabel(label, new() { Exact = true }).UncheckAsync();
        await saved;
    }

    public async Task DragColumnOntoAsync(string draggedName, string targetName)
    {
        var saved = Page.WaitForResponseAsync(r => r.Url.Contains("handler=SaveColumnsConfig", StringComparison.Ordinal));
        await ColumnHeader(draggedName).DragToAsync(ColumnHeader(targetName), new() { TargetPosition = new() { X = 2, Y = 5 } });
        await saved;
    }

    public ILocator CategoryTree => Page.GetByTestId("category-tree");

    public ILocator CategoryAnomalyAlert => Page.GetByTestId("category-anomaly-alert");

    public Task OpenOperationAsync(Guid transactionId) => Page.GetByTestId($"edit-operation-{transactionId}").ClickAsync();

    /// <summary>Ouvre la modale d'une opération, cherche une catégorie dans l'arbre, la choisit et enregistre.</summary>
    public async Task ChangeCategoryAsync(Guid transactionId, string searchTerm, string categoryName)
    {
        await OpenOperationAsync(transactionId);
        await Page.GetByPlaceholder("Rechercher une catégorie").FillAsync(searchTerm);
        await CategoryTree.GetByRole(AriaRole.Button, new() { Name = categoryName }).ClickAsync();
        await Page.RunAndWaitForResponseAsync(
            () => Page.GetByTestId("category-modal-submit").ClickAsync(),
            response => response.Url.Contains("handler=UpdateCategory", StringComparison.Ordinal));
    }

    public Task OpenQuickRuleAsync(Guid transactionId) => Page.GetByTestId($"quick-rule-open-{transactionId}").ClickAsync();

    public Task OpenQuickRecurringAsync(Guid transactionId) => Page.GetByTestId($"quick-recurring-open-{transactionId}").ClickAsync();

    /// <summary>Enregistre la règle, ferme l'alerte de confirmation et attend le rechargement de la page.</summary>
    public Task SubmitQuickRuleAndWaitForReloadAsync() => SubmitAndWaitForReloadAsync("quick-rule-submit");

    /// <summary>Enregistre la charge, ferme l'alerte de confirmation et attend le rechargement de la page.</summary>
    public Task SubmitQuickRecurringAndWaitForReloadAsync() => SubmitAndWaitForReloadAsync("quick-recurring-submit");

    // Playwright ferme d'office l'alerte de confirmation (aucun gestionnaire de dialogue) ; le script recharge alors la page.
    private Task SubmitAndWaitForReloadAsync(string submitTestId) =>
        Page.RunAndWaitForResponseAsync(
            () => Page.GetByTestId(submitTestId).ClickAsync(),
            response => string.Equals(response.Request.ResourceType, "document", StringComparison.Ordinal));

    /// <summary>
    /// Navigue vers la page du compte indiqué et renvoie la réponse HTTP du serveur.
    /// </summary>
    public Task<IResponse?> NavigateAsync(string baseUrl, Guid accountId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(baseUrl);
        return Page.GotoAsync(new Uri(new Uri(baseUrl), $"/Accounts/Details/{accountId}").ToString());
    }
}
