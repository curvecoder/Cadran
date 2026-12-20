using Microsoft.Playwright;

namespace Ledger.Tests.E2E.Pages;

/// <summary>
/// Page Object de la page /Settings/Appearance.
/// </summary>
public sealed class AppearancePage(IPage page) : BasePage(page)
{
    /// <summary>
    /// Titre principal de la page.
    /// </summary>
    public ILocator MainHeading => Page.GetByRole(AriaRole.Heading, new() { Level = 1 });

    /// <summary>Titre de la carte du choix de la taille du texte.</summary>
    public ILocator TextSizeHeading => Page.GetByRole(AriaRole.Heading, new() { Level = 2, Name = "Text size" });

    /// <summary>Bouton d'enregistrement des préférences d'affichage.</summary>
    public ILocator SavePreferencesButton => Page.GetByRole(AriaRole.Button, new() { Name = "Save preferences" });

    /// <summary>
    /// Navigue vers la page et renvoie la réponse HTTP du serveur.
    /// </summary>
    public Task<IResponse?> NavigateAsync(string baseUrl)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(baseUrl);
        return Page.GotoAsync(new Uri(new Uri(baseUrl), "/Settings/Appearance").ToString());
    }
}
