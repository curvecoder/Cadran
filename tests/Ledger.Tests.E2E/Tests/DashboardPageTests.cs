using AwesomeAssertions;
using Ledger.Features.Accounts.Entities;
using Ledger.Tests.E2E.Infrastructure;
using Ledger.Tests.E2E.Pages;
using Microsoft.EntityFrameworkCore;
using static Microsoft.Playwright.Assertions;

namespace Ledger.Tests.E2E.Tests;

/// <summary>
/// Tests E2E Playwright pour le tableau de bord des comptes bancaires.
/// </summary>
[Collection(E2ETestCollection.Name)]
public sealed class DashboardPageTests(AppWebTestFixture webFixture, PlaywrightFixture playwrightFixture)
    : AuthenticatedE2ETestBase(webFixture, playwrightFixture)
{
    [Fact]
    public async Task DashboardPage_WhenAccountsHaveDifferentCurrencies_ShowsOneNetWorthPerCurrency()
    {
        // Arrange
        var email = await RegisterAndSignInAsync();
        var euroAccountId = await CreateAccountAndGetIdAsync();
        await SeedForUserAsync(email, async (db, userId) =>
        {
            var euroAccount = await db.BankAccounts.IgnoreQueryFilters().SingleAsync(a => a.Id == euroAccountId);
            euroAccount.InitialBalance = 100m;
            db.BankAccounts.Add(new BankAccount { Id = Guid.NewGuid(), UserId = userId, BankId = euroAccount.BankId, Name = "US Checking E2E", InitialBalance = 50m, Currency = "USD" });
            await db.SaveChangesAsync();
        });
        var dashboardPage = new DashboardPage(Page);

        // Act
        await dashboardPage.NavigateAsync(BaseUrl);

        // Assert
        await Expect(dashboardPage.NetWorthAmounts).ToHaveTextAsync(["100,00 €", "50,00 $"]);
    }

    [Fact]
    public async Task DashboardPage_WhenAuthenticatedUserAccessesAccounts_DisplaysKpiCardsAndEmptyState()
    {
        var registerPage = new RegisterPage(Page);
        var dashboardPage = new DashboardPage(Page);

        await registerPage.NavigateAsync(BaseUrl);
        var uniqueEmail = $"dash_{Guid.NewGuid():N}@Ledger.local";
        await registerPage.RegisterAsync("Alice Martin", uniqueEmail, "Password123", "Password123");

        await Page.WaitForURLAsync("**/Accounts*");

        var isLoaded = await dashboardPage.IsPageLoadedAsync();
        var heading = await dashboardPage.GetAccountsHeadingTextAsync();
        var isEmptyVisible = await dashboardPage.IsEmptyAccountsCardVisibleAsync();

        isLoaded.Should().BeTrue();
        heading.Should().Contain("(0)");
        isEmptyVisible.Should().BeTrue();
    }

    [Fact]
    public async Task DashboardPage_WhenLoaded_DisplaysAccurateInitialZeroBalances()
    {
        var registerPage = new RegisterPage(Page);
        var dashboardPage = new DashboardPage(Page);

        await registerPage.NavigateAsync(BaseUrl);
        var uniqueEmail = $"kpi_{Guid.NewGuid():N}@Ledger.local";
        await registerPage.RegisterAsync("Bob Dupont", uniqueEmail, "Password123", "Password123");

        await Page.WaitForURLAsync("**/Accounts*");

        var netWorth = await dashboardPage.GetNetWorthValueAsync();
        var liquid = await dashboardPage.GetLiquidAssetsValueAsync();

        netWorth.Should().Contain("0,00");
        liquid.Should().Contain("0,00");
    }
}
