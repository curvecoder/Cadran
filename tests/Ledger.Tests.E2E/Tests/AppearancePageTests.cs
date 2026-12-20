using AwesomeAssertions;
using Ledger.Tests.E2E.Infrastructure;
using Ledger.Tests.E2E.Pages;
using Microsoft.AspNetCore.Http;
using static Microsoft.Playwright.Assertions;

namespace Ledger.Tests.E2E.Tests;

/// <summary>
/// Test E2E de chargement de la page Appearance.
/// </summary>
[Collection(E2ETestCollection.Name)]
public sealed class AppearancePageTests(AppWebTestFixture webFixture, PlaywrightFixture playwrightFixture)
    : AuthenticatedE2ETestBase(webFixture, playwrightFixture)
{
    [Fact]
    public async Task AppearancePage_WhenLoaded_DisplaysMainContent()
    {
        // Arrange
        await RegisterAndSignInAsync();
        var page = new AppearancePage(Page);

        // Act
        var response = await page.NavigateAsync(BaseUrl);

        // Assert
        response.Should().NotBeNull();
        response.Status.Should().Be(StatusCodes.Status200OK);
        await Expect(page.MainHeading).ToBeVisibleAsync();
    }

    [Fact]
    public async Task AppearancePage_WhenInterfaceIsInEnglish_ShowsSettingsInEnglish()
    {
        // Arrange
        await RegisterAndSignInAsync();
        await Page.GotoAsync($"{BaseUrl}/SetLanguage?culture=en&returnUrl=%2FSettings%2FAppearance");
        var page = new AppearancePage(Page);

        // Act
        var heading = page.TextSizeHeading;
        var saveButton = page.SavePreferencesButton;

        // Assert
        await Expect(heading).ToBeVisibleAsync();
        await Expect(saveButton).ToBeVisibleAsync();
    }
}
