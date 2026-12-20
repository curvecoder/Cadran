using AwesomeAssertions;
using Ledger.Tests.E2E.Infrastructure;
using Ledger.Tests.E2E.Pages;
using Microsoft.AspNetCore.Http;
using static Microsoft.Playwright.Assertions;

namespace Ledger.Tests.E2E.Tests;

/// <summary>
/// Test E2E de chargement de la page AccountTypes.
/// </summary>
[Collection(E2ETestCollection.Name)]
public sealed class AccountTypesPageTests(AppWebTestFixture webFixture, PlaywrightFixture playwrightFixture)
    : AuthenticatedE2ETestBase(webFixture, playwrightFixture)
{
    [Fact]
    public async Task AccountTypesPage_WhenLoaded_DisplaysMainContent()
    {
        // Arrange
        await RegisterAndSignInAsync();
        var page = new AccountTypesPage(Page);

        // Act
        var response = await page.NavigateAsync(BaseUrl);

        // Assert
        response.Should().NotBeNull();
        response.Status.Should().Be(StatusCodes.Status200OK);
        await Expect(page.MainHeading).ToBeVisibleAsync();
    }

    [Fact]
    public async Task TypesPage_WhenInterfaceIsInEnglish_ShowsTypeFormInEnglish()
    {
        // Arrange
        await RegisterAndSignInAsync();
        await Page.GotoAsync($"{BaseUrl}/SetLanguage?culture=en&returnUrl=%2FAccounts%2FTypes");
        var page = new AccountTypesPage(Page);

        // Act
        var nameInput = page.TypeNameInput;
        var codeLabel = page.TypeCodeLabel;

        // Assert
        await Expect(nameInput).ToHaveAttributeAsync("placeholder", "E.g.: Savings account, Checking account...");
        await Expect(codeLabel).ToHaveTextAsync("Short code / Identifier (optional)");
    }
}
