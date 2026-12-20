using AwesomeAssertions;
using Ledger.Tests.E2E.Infrastructure;
using Ledger.Tests.E2E.Pages;
using Microsoft.AspNetCore.Http;
using static Microsoft.Playwright.Assertions;

namespace Ledger.Tests.E2E.Tests;

/// <summary>
/// Test E2E de chargement de la page Statuses.
/// </summary>
[Collection(E2ETestCollection.Name)]
public sealed class AccountStatusesPageTests(AppWebTestFixture webFixture, PlaywrightFixture playwrightFixture)
    : AuthenticatedE2ETestBase(webFixture, playwrightFixture)
{
    [Fact]
    public async Task StatusesPage_WhenLoaded_DisplaysMainContent()
    {
        // Arrange
        await RegisterAndSignInAsync();
        var page = new StatusesPage(Page);

        // Act
        var response = await page.NavigateAsync(BaseUrl);

        // Assert
        response.Should().NotBeNull();
        response.Status.Should().Be(StatusCodes.Status200OK);
        await Expect(page.MainHeading).ToBeVisibleAsync();
    }

    [Fact]
    public async Task StatusesPage_WhenInterfaceIsInEnglish_ShowsStatusFormInEnglish()
    {
        // Arrange
        await RegisterAndSignInAsync();
        await Page.GotoAsync($"{BaseUrl}/SetLanguage?culture=en&returnUrl=%2FAccounts%2FStatuses");
        var page = new StatusesPage(Page);

        // Act
        var nameInput = page.StatusNameInput;
        var colorLabel = page.BadgeColorLabel;

        // Assert
        await Expect(nameInput).ToHaveAttributeAsync("placeholder", "E.g.: To review, Cleared...");
        await Expect(colorLabel).ToHaveTextAsync("Badge color");
    }
}
