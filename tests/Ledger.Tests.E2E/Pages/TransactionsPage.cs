using Microsoft.Playwright;

namespace Ledger.Tests.E2E.Pages;

/// <summary>
/// Page Object de la page /Transactions.
/// </summary>
public sealed class TransactionsPage(IPage page) : BasePage(page)
{
    /// <summary>
    /// Titre principal de la page.
    /// </summary>
    public ILocator MainHeading => Page.GetByRole(AriaRole.Heading, new() { Level = 1 });

    /// <summary>Bouton d'ouverture de la modale de saisie manuelle.</summary>
    public ManualEntryComponent ManualEntry { get; } = new(page);

    public BulkActionsComponent BulkActions { get; } = new(page);

    public ILocator ManualEntryResult => ManualEntry.Result;

    public ILocator ManualOriginBadges => Page.Locator("[data-testid^='tx-origin-manual-']");

    /// <summary>
    /// Ouvre la modale, saisit un débit et le soumet.
    /// </summary>
    public Task CreateManualDebitAsync(string label, string amount) => ManualEntry.CreateDebitAsync(label, amount);

    public Task<IResponse?> NavigateAsync(string baseUrl)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(baseUrl);
        return Page.GotoAsync(new Uri(new Uri(baseUrl), "/Transactions").ToString());
    }
}
