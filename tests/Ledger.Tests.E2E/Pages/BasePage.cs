using Microsoft.Playwright;

namespace Ledger.Tests.E2E.Pages;

/// <summary>
/// Classe de base pour tous les Page Objects de l'application.
/// </summary>
public abstract class BasePage(IPage page)
{
    /// <summary>
    /// Instance Playwright de la page courante.
    /// </summary>
    protected IPage Page { get; } = page ?? throw new ArgumentNullException(nameof(page));

    /// <summary>
    /// Indique si la page est plus large que la fenêtre, ce qui fait apparaître une barre de défilement horizontale.
    /// </summary>
    public Task<bool> HasHorizontalOverflowAsync() =>
        Page.EvaluateAsync<bool>("() => document.documentElement.scrollWidth > document.documentElement.clientWidth");
}
