using AwesomeAssertions;
using Ledger.Tests.E2E.Infrastructure;
using Ledger.Tests.E2E.Pages;
using Microsoft.AspNetCore.Http;
using static Microsoft.Playwright.Assertions;

namespace Ledger.Tests.E2E.Tests;

/// <summary>
/// Test E2E de chargement de la page Recurring.
/// </summary>
[Collection(E2ETestCollection.Name)]
public sealed class RecurringPageTests(AppWebTestFixture webFixture, PlaywrightFixture playwrightFixture)
    : AuthenticatedE2ETestBase(webFixture, playwrightFixture)
{
    [Fact]
    public async Task RecurringPage_WhenLoaded_DisplaysMainContent()
    {
        // Arrange
        await RegisterAndSignInAsync();
        var page = new RecurringPage(Page);

        // Act
        var response = await page.NavigateAsync(BaseUrl);

        // Assert
        response.Should().NotBeNull();
        response.Status.Should().Be(StatusCodes.Status200OK);
        await Expect(page.MainHeading).ToBeVisibleAsync();
    }

    [Fact]
    public async Task SaveExpense_WhenAmountIsZero_ReopensModalWithLocalizedValidationError()
    {
        // Arrange
        await RegisterAndSignInAsync();
        var page = new RecurringPage(Page);
        await page.NavigateAsync(BaseUrl);

        // Act
        await page.SubmitCreateAsync("Abonnement E2E", "ABO E2E", "0");

        // Assert
        await Expect(page.EditDialog).ToBeVisibleAsync();
        await Expect(page.ValidationSummary).ToContainTextAsync("Le montant spécifié est invalide.");
    }

    [Fact]
    public async Task EditModal_WhenPatternIsChangedWithDefaultTolerance_PersistsNewPattern()
    {
        // Arrange
        await RegisterAndSignInAsync();
        var page = new RecurringPage(Page);
        await page.NavigateAsync(BaseUrl);
        await page.CreateAsync("Pret", "*REMBOURSEMENT DE PRET 10000979437*", "100");

        // Act
        await page.EditFirstPatternAsync("*REMBOURSEMENT DE * 10000979437*");

        // Assert
        await Expect(page.FirstRowPattern).ToHaveTextAsync("*REMBOURSEMENT DE * 10000979437*");
    }
}
