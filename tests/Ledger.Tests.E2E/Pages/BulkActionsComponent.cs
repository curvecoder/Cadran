using Microsoft.Playwright;

namespace Ledger.Tests.E2E.Pages;

/// <summary>
/// Cases de sélection des opérations et barre d'actions groupées, communes à la page Opérations et au détail d'un compte.
/// </summary>
public sealed class BulkActionsComponent(IPage page)
{
    public ILocator SelectionCheckbox(string label) => page.GetByRole(AriaRole.Checkbox, new() { Name = label, Exact = true });

    public ILocator DeleteButton => page.GetByTestId("bulk-delete");

    public Task SelectAsync(string label) => SelectionCheckbox(label).CheckAsync();

    /// <summary>Case d'en-tête qui coche ou décoche toutes les opérations de la page.</summary>
    public ILocator SelectAllCheckbox => page.GetByRole(AriaRole.Checkbox, new() { Name = "Tout sélectionner", Exact = true });

    /// <summary>Barre d'actions groupées, visible dès qu'au moins une opération est cochée.</summary>
    public ILocator Bar => page.Locator("#bulkActionsBar");

    /// <summary>Compteur d'opérations cochées affiché dans la barre.</summary>
    public ILocator SelectedCount => page.Locator("#selectedCountBadge");

    /// <summary>Bouton qui vide la sélection.</summary>
    public ILocator UnselectButton => Bar.GetByRole(AriaRole.Button, new() { Name = "Désélectionner", Exact = true });

    /// <summary>Applique un statut aux opérations cochées par la barre et attend la réponse du serveur.</summary>
    public Task ApplyStatusAsync(string statusName) =>
        page.RunAndWaitForResponseAsync(
            () => Bar.GetByRole(AriaRole.Button, new() { Name = statusName }).ClickAsync(),
            response => response.Url.Contains("handler=BulkUpdateStatus", StringComparison.Ordinal));

    /// <summary>Supprime les opérations cochées en acceptant la confirmation, attend le rechargement de la page et renvoie le texte de la confirmation.</summary>
    public async Task<string> DeleteSelectedAsync()
    {
        var confirmation = string.Empty;
        void AcceptDialog(object? sender, IDialog dialog)
        {
            confirmation = dialog.Message;
            _ = dialog.AcceptAsync();
        }

        page.Dialog += AcceptDialog;
        try
        {
            await page.RunAndWaitForResponseAsync(
                () => DeleteButton.ClickAsync(),
                response => response.Url.Contains("handler=BulkDeleteTransactions", StringComparison.Ordinal));
            await page.WaitForLoadStateAsync(LoadState.DOMContentLoaded);
        }
        finally
        {
            page.Dialog -= AcceptDialog;
        }

        return confirmation;
    }
}
