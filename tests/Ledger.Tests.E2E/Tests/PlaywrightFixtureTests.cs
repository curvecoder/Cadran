using AwesomeAssertions;
using Ledger.Tests.E2E.Infrastructure;
using Ledger.Tests.E2E.Pages;

namespace Ledger.Tests.E2E.Tests;

/// <summary>
/// Réglages du navigateur de test dont dépend la stabilité de toute la suite E2E.
/// </summary>
[Collection(E2ETestCollection.Name)]
public sealed class PlaywrightFixtureTests(AppWebTestFixture webFixture, PlaywrightFixture playwrightFixture)
    : E2ETestBase(webFixture, playwrightFixture)
{
    [Fact]
    public async Task CreatePageAsync_WhenPageLoadsBootstrap_DisablesSmoothScrolling()
    {
        // Arrange
        var loginPage = new LoginPage(Page);
        await loginPage.NavigateAsync(BaseUrl);

        // Act
        var scrollBehavior = await Page.EvaluateAsync<string>("() => getComputedStyle(document.documentElement).scrollBehavior");

        // Assert
        scrollBehavior.Should().Be("auto");
    }
}
