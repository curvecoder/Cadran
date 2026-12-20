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

    /// <summary>Badge du type standard d’un compte sans type personnalisé.</summary>
    public ILocator AccountTypeBadge => Page.GetByTestId("account-type-badge");

    public ManualEntryComponent ManualEntry { get; } = new(page);

    public ILocator SearchTermInput => Page.GetByPlaceholder("Libellé, référence, note...");

    public Task<IResponse?> NavigateWithSearchAsync(string baseUrl, Guid accountId, string searchTerm) =>
        Page.GotoAsync($"{baseUrl}/Accounts/Details/{accountId}?SearchTerm={Uri.EscapeDataString(searchTerm)}");

    /// <summary>Titre de la modale d'application des règles sur le compte.</summary>
    public ILocator ApplyRulesModalTitle => Page.Locator("#applyAccountRulesModalLabel");

    /// <summary>Ouvre le compte sans filtre de période, pour retrouver une opération dont le mois budgétaire est décalé.</summary>
    public Task<IResponse?> NavigateWithAllDatesAsync(string baseUrl, Guid accountId) =>
        Page.GotoAsync($"{baseUrl}/Accounts/Details/{accountId}?Period=all");

    public ILocator EditRuleDialog => Page.GetByRole(AriaRole.Dialog, new() { Name = "Modifier la règle automatique" });

    public ILocator EditRecurringDialog => Page.GetByRole(AriaRole.Dialog, new() { Name = "Modifier la charge récurrente" });

    public ILocator QuickRuleSelect => Page.GetByTestId("quick-rule-select");

    public ILocator QuickRuleNameInput => Page.GetByLabel("Nom de la règle");

    /// <summary>Message de la modale de règle rapide sur les règles qui couvrent déjà l'opération.</summary>
    public ILocator QuickRuleExistingRules => Page.GetByTestId("quick-rule-existing");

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

    public BulkActionsComponent BulkActions { get; } = new(page);

    public ILocator CategoryTree => Page.GetByTestId("category-tree");

    public ILocator CategoryAnomalyAlert => Page.GetByTestId("category-anomaly-alert");

    public Task OpenOperationAsync(Guid transactionId) => ChooseRowActionAsync(transactionId, "edit");

    /// <summary>Entrée du menu « ⋯ » d'une ligne, avec l'état affiché (règle ou charge correspondante, parts).</summary>
    public ILocator RowAction(Guid transactionId, string action) => Page.GetByTestId($"row-actions-{transactionId}").GetByTestId($"row-action-{action}");

    /// <summary>Ouvre le menu « ⋯ » de la ligne.</summary>
    public Task OpenRowActionsAsync(Guid transactionId) => RowActionsButton(transactionId).ClickAsync();

    public ILocator RowActionsButton(Guid transactionId) =>
        Page.GetByTestId($"row-actions-toggle-{transactionId}");

    /// <summary>Supprime l'opération par le menu « ⋯ » en acceptant la confirmation, puis attend le rechargement de la page.</summary>
    public async Task DeleteOperationAsync(Guid transactionId)
    {
        Page.Dialog += AcceptDialog;
        try
        {
            await OpenRowActionsAsync(transactionId);
            await Page.RunAndWaitForResponseAsync(
                () => RowAction(transactionId, "delete").ClickAsync(),
                r => r.Url.Contains("handler=DeleteTransaction", StringComparison.Ordinal));
            await Page.WaitForLoadStateAsync(LoadState.DOMContentLoaded);
        }
        finally
        {
            Page.Dialog -= AcceptDialog;
        }
    }

    private static void AcceptDialog(object? sender, IDialog dialog) => _ = dialog.AcceptAsync();

    private async Task ChooseRowActionAsync(Guid transactionId, string action)
    {
        await OpenRowActionsAsync(transactionId);
        await RowAction(transactionId, action).ClickAsync();
    }

    /// <summary>Ouvre la modale d'une opération, cherche une catégorie dans l'arbre, la choisit et enregistre.</summary>
    public async Task ChangeCategoryAsync(Guid transactionId, string searchTerm, string categoryName)
    {
        await OpenOperationAsync(transactionId);
        await Page.Locator("#categoryTreeSearch").FillAsync(searchTerm);
        await CategoryTree.GetByRole(AriaRole.Button, new() { Name = categoryName }).ClickAsync();
        await Page.RunAndWaitForResponseAsync(
            () => Page.GetByTestId("category-modal-submit").ClickAsync(),
            response => response.Url.Contains("handler=UpdateCategory", StringComparison.Ordinal));
    }

    /// <summary>Libellé du filtre de montant, suivi du symbole de la devise du compte.</summary>
    public ILocator AmountFilterLabel => Page.Locator("label[for='amountOperatorSelect']");

    /// <summary>Pastille du mois budgétaire de la ligne, présente seulement quand le mois budgétaire diffère du mois de l'opération.</summary>
    public ILocator BudgetBadge(Guid transactionId) => Page.Locator($"#budget-badge-{transactionId} span.badge");

    /// <summary>Badge de la note d'une opération, reconstruit par le script après un enregistrement.</summary>
    public ILocator NoteBadge(Guid transactionId) => Page.Locator($"#notes-badge-{transactionId} [title]");

    public Task OpenQuickRuleAsync(Guid transactionId) => ChooseRowActionAsync(transactionId, "rule");

    /// <summary>Ouvre la modale de ventilation de l'opération par le menu « ⋯ ».</summary>
    public Task OpenSplitAsync(Guid transactionId) => ChooseRowActionAsync(transactionId, "split");

    /// <summary>Montant total de l'opération affiché dans la modale de ventilation.</summary>
    public ILocator SplitTotalAmount => Page.GetByTestId("split-total-amount");

    public Task OpenQuickRecurringAsync(Guid transactionId) => ChooseRowActionAsync(transactionId, "recurring");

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
