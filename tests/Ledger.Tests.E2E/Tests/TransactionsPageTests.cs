using AwesomeAssertions;
using Ledger.Tests.E2E.Infrastructure;
using Ledger.Tests.E2E.Pages;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using static Microsoft.Playwright.Assertions;

namespace Ledger.Tests.E2E.Tests;

/// <summary>
/// Test E2E de chargement de la page Transactions.
/// </summary>
[Collection(E2ETestCollection.Name)]
public sealed class TransactionsPageTests(AppWebTestFixture webFixture, PlaywrightFixture playwrightFixture)
    : AuthenticatedE2ETestBase(webFixture, playwrightFixture)
{
    [Fact]
    public async Task TransactionsPage_WhenLoaded_DisplaysMainContent()
    {
        // Arrange
        await RegisterAndSignInAsync();
        var page = new TransactionsPage(Page);

        // Act
        var response = await page.NavigateAsync(BaseUrl);

        // Assert
        response.Should().NotBeNull();
        response.Status.Should().Be(StatusCodes.Status200OK);
        await Expect(page.MainHeading).ToBeVisibleAsync();
    }

    [Fact]
    public async Task BulkDelete_WhenTwoOperationsAreSelectedAndConfirmed_RemovesOnlyThem()
    {
        // Arrange
        var email = await RegisterAndSignInAsync();
        var accountId = await CreateAccountAndGetIdAsync();
        var ids = await SeedDebitsOfTodayAsync(email, accountId, "EFFACER A E2E", "EFFACER B E2E", "CONSERVER C E2E");
        var page = new TransactionsPage(Page);
        await page.NavigateAsync(BaseUrl);
        await page.BulkActions.SelectAsync("EFFACER A E2E");
        await page.BulkActions.SelectAsync("EFFACER B E2E");

        // Act
        var confirmation = await page.BulkActions.DeleteSelectedAsync();

        // Assert
        await Expect(page.BulkActions.SelectionCheckbox("EFFACER B E2E")).ToHaveCountAsync(0);
        await Expect(page.BulkActions.SelectionCheckbox("CONSERVER C E2E")).ToBeVisibleAsync();
        var remaining = await QueryDatabaseAsync(db => db.Transactions.IgnoreQueryFilters().Where(t => ids.Contains(t.Id)).Select(t => t.Id).ToListAsync());
        remaining.Should().Equal(ids[2]);
        confirmation.Should().StartWith("Supprimer définitivement les 2 opérations sélectionnées ?");
    }

    [Fact]
    public async Task ManualEntryModal_WhenDebitIsSubmitted_ShowsOperationWithManualBadge()
    {
        // Arrange
        await RegisterAndSignInAsync();
        await CreateAccountAndGetIdAsync();
        var page = new TransactionsPage(Page);
        await page.NavigateAsync(BaseUrl);

        // Act
        await page.CreateManualDebitAsync("Boulangerie E2E", "12,50");

        // Assert
        await Expect(page.ManualEntryResult).ToContainTextAsync("L'opération a été ajoutée.");
        await Expect(page.ManualOriginBadges).ToHaveCountAsync(1);
        await Expect(page.ManualOriginBadges.First).ToContainTextAsync("Saisie manuelle");
        await Expect(Page.GetByText("Boulangerie E2E")).ToBeVisibleAsync();
    }
}
