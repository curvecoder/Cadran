using Microsoft.Playwright;

namespace Ledger.Tests.E2E.Pages;

/// <summary>
/// Page Object de la page /Merchants.
/// </summary>
public sealed class MerchantsPage(IPage page) : BasePage(page)
{
    /// <summary>
    /// Titre principal de la page.
    /// </summary>
    public ILocator MainHeading => Page.GetByRole(AriaRole.Heading, new() { Level = 1 });

    /// <summary>Champ du nom dans la modale de création d'un tiers.</summary>
    public ILocator MerchantNameInput => Page.Locator("#modalMerchantName");

    /// <summary>Libellé du choix du tiers cible dans la modale de fusion.</summary>
    public ILocator MergeTargetLabel => Page.Locator("label[for='mergeTargetSelect']");

    /// <summary>
    /// Navigue vers la page et renvoie la réponse HTTP du serveur.
    /// </summary>
    public Task<IResponse?> NavigateAsync(string baseUrl)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(baseUrl);
        return Page.GotoAsync(new Uri(new Uri(baseUrl), "/Merchants").ToString());
    }
}
