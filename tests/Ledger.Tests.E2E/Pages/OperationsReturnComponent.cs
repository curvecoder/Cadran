using Microsoft.Playwright;

namespace Ledger.Tests.E2E.Pages;

/// <summary>
/// Bouton de retour vers le dernier compte ou la dernière liste d'opérations consultés, affiché par la mise en page sur les autres pages.
/// </summary>
public sealed class OperationsReturnComponent(IPage page) : BasePage(page)
{
    public ILocator Link => Page.GetByTestId("operations-return-link");
}
