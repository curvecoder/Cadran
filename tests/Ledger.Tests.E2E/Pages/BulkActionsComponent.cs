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

    /// <summary>Supprime les opérations cochées en acceptant la confirmation, puis attend le rechargement de la page.</summary>
    public async Task DeleteSelectedAsync()
    {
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
    }

    private static void AcceptDialog(object? sender, IDialog dialog) => _ = dialog.AcceptAsync();
}
