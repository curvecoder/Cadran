using Microsoft.Playwright;

namespace Ledger.Tests.E2E.Pages;

/// <summary>
/// Page Object de la page /Accounts/Statuses.
/// </summary>
public sealed class StatusesPage(IPage page) : BasePage(page)
{
    /// <summary>
    /// Titre principal de la page.
    /// </summary>
    public ILocator MainHeading => Page.GetByRole(AriaRole.Heading, new() { Level = 1 });

    /// <summary>Champ du nom dans la modale de création d'un statut.</summary>
    public ILocator StatusNameInput => Page.Locator("#statusNameInput");

    /// <summary>Libellé du choix de la couleur du badge dans la modale.</summary>
    public ILocator BadgeColorLabel => Page.Locator("label[for='statusColorHex']");

    /// <summary>
    /// Navigue vers la page et renvoie la réponse HTTP du serveur.
    /// </summary>
    public Task<IResponse?> NavigateAsync(string baseUrl)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(baseUrl);
        return Page.GotoAsync(new Uri(new Uri(baseUrl), "/Accounts/Statuses").ToString());
    }
}
