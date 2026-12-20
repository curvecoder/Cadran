using Microsoft.Playwright;

namespace Ledger.Tests.E2E.Pages;

/// <summary>
/// Page Object de la page /RulesEngine.
/// </summary>
public sealed class RulesEnginePage(IPage page) : BasePage(page)
{
    /// <summary>
    /// Titre principal de la page.
    /// </summary>
    public ILocator MainHeading => Page.GetByRole(AriaRole.Heading, new() { Level = 1 });

    public ILocator GuideToggle => Page.GetByRole(AriaRole.Button, new() { Name = "Help Guide & Tips" });

    public ILocator GuideHeading => Page.GetByTestId("rules-guide-heading");

    public ILocator AddRuleToggle => Page.GetByTestId("btn-toggle-new-rule");

    public ILocator CreateRuleSubmit => Page.GetByTestId("create-rule-submit");
    /// <summary>Libellé du montant minimum du formulaire de création.</summary>
    public ILocator CreateRuleMinAmountLabel => Page.Locator("label[for='Input_MinAmount']");

    /// <summary>
    /// Ouvre le guide d'aide et le formulaire de création de règle.
    /// </summary>
    public async Task OpenGuideAndCreateFormAsync()
    {
        await GuideToggle.ClickAsync();
        await AddRuleToggle.ClickAsync();
    }

    public ILocator SearchInput => Page.GetByTestId("rules-search-input");

    public ILocator RuleRow(Guid ruleId) => Page.GetByTestId($"rule-row-{ruleId}");

    public async Task EditRuleNameAsync(Guid ruleId, string newName)
    {
        await Page.GetByTestId($"edit-rule-{ruleId}").ClickAsync();
        var editDialog = Page.GetByRole(AriaRole.Dialog, new() { Name = "Modifier la règle de catégorisation" });
        var nameInput = editDialog.GetByLabel("Nom de la règle", new() { Exact = true });
        await Assertions.Expect(nameInput).ToBeVisibleAsync();
        await nameInput.FillAsync(newName);
        await editDialog.GetByTestId("edit-rule-submit").ClickAsync();
    }

    /// <summary>
    /// Navigue vers la page et renvoie la réponse HTTP du serveur.
    /// </summary>
    public Task<IResponse?> NavigateAsync(string baseUrl)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(baseUrl);
        return Page.GotoAsync(new Uri(new Uri(baseUrl), "/RulesEngine").ToString());
    }
}
