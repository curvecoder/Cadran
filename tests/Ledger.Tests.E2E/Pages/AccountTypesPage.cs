using Microsoft.Playwright;

namespace Ledger.Tests.E2E.Pages;

/// <summary>
/// Page Object de la page /Accounts/Types.
/// </summary>
public sealed class AccountTypesPage(IPage page) : BasePage(page)
{
    /// <summary>
    /// Titre principal de la page.
    /// </summary>
    public ILocator MainHeading => Page.GetByRole(AriaRole.Heading, new() { Level = 1 });

    /// <summary>Champ du nom dans la modale de création d'un type de compte.</summary>
    public ILocator TypeNameInput => Page.Locator("#typeNameInput");

    /// <summary>Libellé du champ du code court dans la modale.</summary>
    public ILocator TypeCodeLabel => Page.Locator("label[for='typeCodeInput']");

    /// <summary>
    /// Navigue vers la page et renvoie la réponse HTTP du serveur.
    /// </summary>
    public Task<IResponse?> NavigateAsync(string baseUrl)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(baseUrl);
        return Page.GotoAsync(new Uri(new Uri(baseUrl), "/Accounts/Types").ToString());
    }
}
