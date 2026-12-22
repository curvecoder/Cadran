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

    /// <summary>Total des dépenses de la période affiché dans les indicateurs du compte.</summary>
    public ILocator ExpensesKpi => Page.GetByTestId("kpi-expenses");

    /// <summary>Badge signalant qu'au moins un filtre choisi restreint la liste.</summary>
    public ILocator FiltersAppliedBadge => Page.GetByTestId("filters-applied-badge");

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

    /// <summary>Bouton de statut de la ligne dont le libellé contient le texte donné.</summary>
    public ILocator StatusButtonForLabel(string label) =>
        Page.GetByRole(AriaRole.Row).Filter(new() { HasText = label }).Locator("[data-testid^='status-open-']");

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

    /// <summary>Modale de ventilation d'une opération.</summary>
    public ILocator SplitDialog => Page.GetByRole(AriaRole.Dialog, new() { Name = "Scinder l'opération (Ventilation)" });

    /// <summary>Lignes (parts) affichées dans la modale de ventilation.</summary>
    public ILocator SplitLines => Page.Locator("#splitLinesContainer").GetByRole(AriaRole.Row);

    /// <summary>Champ montant de la part indiquée (à partir de 0).</summary>
    public ILocator SplitAmountInput(int index) => SplitLines.Nth(index).GetByRole(AriaRole.Spinbutton);

    /// <summary>Liste des catégories de la part indiquée.</summary>
    public ILocator SplitCategorySelect(int index) => SplitLines.Nth(index).GetByRole(AriaRole.Combobox).Nth(0);

    /// <summary>Champ note de la part indiquée.</summary>
    public ILocator SplitNotesInput(int index) => SplitLines.Nth(index).GetByRole(AriaRole.Textbox);

    /// <summary>Bouton de suppression de la part indiquée.</summary>
    public ILocator SplitRemoveLineButton(int index) => SplitLines.Nth(index).GetByTitle("Supprimer", new() { Exact = true });

    /// <summary>Tente de retirer la part indiquée et renvoie le message de l'alerte affichée par la page.</summary>
    public async Task<string> RemoveSplitLineAndCaptureAlertAsync(int index)
    {
        var message = string.Empty;
        void CaptureAlert(object? sender, IDialog dialog)
        {
            message = dialog.Message;
            _ = dialog.AcceptAsync();
        }

        Page.Dialog += CaptureAlert;
        try
        {
            await SplitRemoveLineButton(index).ClickAsync();
        }
        finally
        {
            Page.Dialog -= CaptureAlert;
        }

        return message;
    }

    /// <summary>Bouton qui ajoute une part vide à la ventilation.</summary>
    public ILocator SplitAddLineButton => SplitDialog.GetByRole(AriaRole.Button, new() { Name = "Ajouter une ligne" });

    /// <summary>Bouton d'enregistrement de la ventilation, inactif tant que les parts ne totalisent pas le montant.</summary>
    public ILocator SplitSaveButton => SplitDialog.GetByRole(AriaRole.Button, new() { Name = "Enregistrer" });

    /// <summary>Pastille du reste à ventiler.</summary>
    public ILocator SplitRemainingBadge => Page.Locator("#splitModalRemainingBadge");

    /// <summary>Enregistre la ventilation et attend le rechargement de la page.</summary>
    public Task SaveSplitsAndWaitForReloadAsync() =>
        Page.RunAndWaitForResponseAsync(
            () => SplitSaveButton.ClickAsync(),
            response => string.Equals(response.Request.ResourceType, "document", StringComparison.Ordinal));

    /// <summary>Rétablit l'opération unique en acceptant la confirmation, puis attend le rechargement de la page.</summary>
    public async Task RemoveSplitsAndWaitForReloadAsync()
    {
        Page.Dialog += AcceptDialog;
        try
        {
            await Page.RunAndWaitForResponseAsync(
                () => SplitDialog.GetByRole(AriaRole.Button, new() { Name = "Dé-scinder" }).ClickAsync(),
                response => string.Equals(response.Request.ResourceType, "document", StringComparison.Ordinal));
        }
        finally
        {
            Page.Dialog -= AcceptDialog;
        }
    }

    /// <summary>Modale de modification d'une opération.</summary>
    public ILocator CategoryModal => Page.Locator("#categoryModal");

    /// <summary>Champ de recherche de marchand de la modale de modification.</summary>
    public ILocator MerchantSearchInput => CategoryModal.GetByLabel("Marchands / Tiers");

    /// <summary>Marchand existant proposé par la liste de la modale de modification.</summary>
    public ILocator MerchantOption(string merchantName) =>
        Page.Locator("#modalMerchantList").GetByRole(AriaRole.Button, new() { Name = merchantName });

    /// <summary>Entrée « Créer » proposée par la liste quand le nom saisi ne correspond à aucun marchand.</summary>
    public ILocator CreateMerchantOption => Page.Locator("#modalMerchantList").GetByRole(AriaRole.Button).Filter(new() { HasText = "Créer" });

    /// <summary>Date budgétaire de la modale de modification.</summary>
    public ILocator BudgetDateInput => CategoryModal.GetByLabel("Date budgétaire");

    /// <summary>Bouton qui reporte la date budgétaire au premier jour du mois suivant.</summary>
    public ILocator ShiftBudgetToNextMonthButton => CategoryModal.GetByRole(AriaRole.Button, new() { Name = "+1 mois" });

    /// <summary>Enregistre la modale de modification sans toucher à l'arbre des catégories et attend la réponse du serveur.</summary>
    public Task SaveCategoryModalAsync() =>
        Page.RunAndWaitForResponseAsync(
            () => Page.GetByTestId("category-modal-submit").ClickAsync(),
            response => response.Url.Contains("handler=UpdateCategory", StringComparison.Ordinal));

    /// <summary>Modale de règle rapide.</summary>
    public ILocator QuickRuleModal => Page.Locator("#quickRuleModal");

    /// <summary>Champ « mots-clés » de la règle rapide.</summary>
    public ILocator QuickRuleKeywordInput => QuickRuleModal.GetByLabel("Mots-clés recherchés");

    /// <summary>Liste des catégories assignables par la règle rapide.</summary>
    public ILocator QuickRuleCategorySelect => QuickRuleModal.GetByLabel("Catégorie assignée");

    /// <summary>Champ de recherche de marchand de la règle rapide.</summary>
    public ILocator QuickRuleMerchantInput => QuickRuleModal.GetByLabel("Marchands / Tiers");

    /// <summary>Marchand existant proposé par la liste de la règle rapide.</summary>
    public ILocator QuickRuleMerchantOption(string merchantName) =>
        Page.Locator("#qrMerchantList").GetByRole(AriaRole.Button, new() { Name = merchantName });

    /// <summary>Entrée « Créer » proposée par la liste de marchands de la règle rapide.</summary>
    public ILocator QuickRuleCreateMerchantOption => Page.Locator("#qrMerchantList").GetByRole(AriaRole.Button).Filter(new() { HasText = "Créer" });

    /// <summary>Modale de charge récurrente rapide.</summary>
    public ILocator QuickRecurringModal => Page.Locator("#quickRecurringModal");

    /// <summary>Champ « motif de rapprochement » de la charge récurrente rapide.</summary>
    public ILocator QuickRecurringPatternInput => QuickRecurringModal.GetByLabel("Motif de rapprochement bancaire");

    /// <summary>Champ « montant prévu » de la charge récurrente rapide.</summary>
    public ILocator QuickRecurringAmountInput => QuickRecurringModal.GetByLabel("Montant prévu");

    /// <summary>Liste des fréquences de la charge récurrente rapide.</summary>
    public ILocator QuickRecurringFrequencySelect => QuickRecurringModal.GetByLabel("Fréquence de prélèvement");

    /// <summary>Liste des tolérances de la charge récurrente rapide.</summary>
    public ILocator QuickRecurringToleranceSelect => QuickRecurringModal.GetByLabel("Tolérance de variation");

    /// <summary>Liste des catégories de la charge récurrente rapide.</summary>
    public ILocator QuickRecurringCategorySelect => QuickRecurringModal.GetByLabel("Catégorie", new() { Exact = true });

    /// <summary>Champ de notes de la charge récurrente rapide.</summary>
    public ILocator QuickRecurringNotesInput => QuickRecurringModal.GetByLabel("Notes ou date de résiliation");

    /// <summary>Crée la charge récurrente rapide et attend la réponse du serveur ; l'alerte de confirmation est fermée d'office par Playwright.</summary>
    public Task SubmitQuickRecurringAndWaitForResponseAsync() =>
        Page.RunAndWaitForResponseAsync(
            () => Page.GetByTestId("quick-recurring-submit").ClickAsync(),
            response => response.Url.Contains("handler=CreateRecurringFromTransaction", StringComparison.Ordinal));

    /// <summary>Liste de choix de la période du filtre.</summary>
    public ILocator PeriodSelect => Page.GetByLabel("Période", new() { Exact = true });

    /// <summary>Ouvre le compte sur la période dont le code est donné.</summary>
    public Task<IResponse?> NavigateWithPeriodAsync(string baseUrl, Guid accountId, string periodCode) =>
        Page.GotoAsync($"{baseUrl}/Accounts/Details/{accountId}?Period={periodCode}");

    /// <summary>Date de début de la période personnalisée, remplie par le choix d'une période.</summary>
    public ILocator StartDateInput => Page.Locator("#startDateInput");

    /// <summary>Date de fin de la période personnalisée, remplie par le choix d'une période.</summary>
    public ILocator EndDateInput => Page.Locator("#endDateInput");

    /// <summary>Choisit une période du filtre et attend le rechargement de la page filtrée sur le code de période indiqué.</summary>
    public async Task ChoosePeriodAsync(string periodLabel, string periodCode)
    {
        await PeriodSelect.SelectOptionAsync(new SelectOptionValue { Label = periodLabel });
        await Page.WaitForURLAsync(url => url.Contains($"Period={periodCode}", StringComparison.Ordinal));
    }

    /// <summary>Lignes d'opérations du tableau (sans l'en-tête).</summary>
    public ILocator TransactionRows => Page.GetByTestId("transactions-table").Locator("tbody").GetByRole(AriaRole.Row);

    /// <summary>Tableau des opérations.</summary>
    public ILocator TransactionsTable => Page.GetByTestId("transactions-table");

    /// <summary>Liste du nombre d'opérations par page.</summary>
    public ILocator PageSizeSelect => Page.GetByLabel("Par page :");

    /// <summary>Choisit un nombre d'opérations par page et attend le rechargement de la page.</summary>
    public async Task ChoosePageSizeAsync(string size)
    {
        await PageSizeSelect.SelectOptionAsync(size);
        await Page.WaitForURLAsync(url => url.Contains($"PageSize={size}", StringComparison.Ordinal));
    }

    /// <summary>Bouton du mode d'affichage compact.</summary>
    public ILocator CompactModeButton => Page.GetByRole(AriaRole.Button, new() { Name = "Compact" });

    /// <summary>Bouton du mode d'affichage confortable.</summary>
    public ILocator ComfortModeButton => Page.GetByRole(AriaRole.Button, new() { Name = "Confort" });

    /// <summary>Bouton qui déplie ou replie les détails bruts d'une ligne.</summary>
    public ILocator DetailsToggle(Guid transactionId) => Page.Locator($"#btn-toggle-{transactionId}");

    /// <summary>Panneau de détails (libellé brut, référence) d’une opération.</summary>
    public ILocator DetailsPanel(Guid transactionId) => Page.Locator($"#tx-details-panel-{transactionId}");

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
