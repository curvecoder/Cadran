using Microsoft.Playwright;

namespace Ledger.Tests.E2E.Pages;

/// <summary>
/// Page Object de la page d'édition d'une catégorie /Categories/CreateOrEdit/{id}.
/// </summary>
public sealed class EditCategoryPage(IPage page) : BasePage(page)
{
    private ILocator SavingsSwitch => Page.GetByTestId("category-is-savings");
    private ILocator SaveButton => Page.Locator("#categoryForm button[type='submit']");
    private ILocator IconPickerToggle => Page.GetByTestId("icon-picker-toggle");
    private ILocator IconSearch => Page.GetByTestId("icon-picker-search");

    public ILocator IconTile(string iconClassName) => Page.Locator($"#icon-grid-container button[data-icon='{iconClassName}']");

    public Task<IResponse?> NavigateToCreateAsync(string baseUrl)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(baseUrl);
        return Page.GotoAsync(new Uri(new Uri(baseUrl), "/Categories/CreateOrEdit").ToString());
    }

    public async Task SearchIconsAsync(string term)
    {
        await IconPickerToggle.ClickAsync();
        await IconSearch.FillAsync(term);
    }

    /// <summary>
    /// Navigue vers la page d'édition de la catégorie indiquée.
    /// </summary>
    public Task<IResponse?> NavigateAsync(string baseUrl, Guid categoryId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(baseUrl);
        return Page.GotoAsync(new Uri(new Uri(baseUrl), $"/Categories/CreateOrEdit/{categoryId}").ToString());
    }

    /// <summary>
    /// Coche le marqueur « Épargne » puis enregistre la catégorie et attend le retour à la liste.
    /// </summary>
    public async Task MarkAsSavingsAndSaveAsync()
    {
        await SavingsSwitch.CheckAsync();
        await SaveButton.ClickAsync();
        await Page.WaitForURLAsync("**/Categories");
    }
}
