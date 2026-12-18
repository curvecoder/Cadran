using Microsoft.Playwright;

namespace Ledger.Tests.E2E.Pages;

/// <summary>
/// Bouton, modale et message de la saisie manuelle d'une opération, communs à la page Opérations et au détail d'un compte.
/// </summary>
public sealed class ManualEntryComponent(IPage page)
{
    public ILocator OpenButton => page.GetByTestId("manual-entry-open");

    public ILocator Modal => page.GetByTestId("manual-entry-modal");

    public ILocator Result => page.GetByTestId("manual-entry-result");

    public async Task CreateDebitAsync(string label, string amount)
    {
        await OpenButton.ClickAsync();
        await Assertions.Expect(Modal).ToBeVisibleAsync();
        await Modal.GetByLabel("Libellé").FillAsync(label);
        await Modal.GetByLabel("Montant").FillAsync(amount);
        await Modal.GetByTestId("manual-entry-submit").ClickAsync();
    }
}
