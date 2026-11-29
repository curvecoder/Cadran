using System.Text.RegularExpressions;
using AwesomeAssertions;
using Ledger.Features.Accounts.Entities;
using Ledger.Features.Categories.Entities;
using Ledger.Infrastructure.Data;
using Ledger.Tests.E2E.Infrastructure;
using Ledger.Tests.E2E.Pages;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using static Microsoft.Playwright.Assertions;

namespace Ledger.Tests.E2E.Tests;

/// <summary>
/// Tests E2E Playwright pour le module de rapports et tableaux de bord.
/// </summary>
[Collection(E2ETestCollection.Name)]
public sealed class ReportsPageTests(AppWebTestFixture webFixture, PlaywrightFixture playwrightFixture)
    : AuthenticatedE2ETestBase(webFixture, playwrightFixture)
{
    [Fact]
    public async Task ReportsPage_WhenLoadedByAuthenticatedUser_DisplaysTitleAndDashboardsTab()
    {
        // Arrange
        var registerPage = new RegisterPage(Page);
        var reportsPage = new ReportsPage(Page);

        await registerPage.NavigateAsync(BaseUrl);
        var uniqueEmail = $"rep_{Guid.NewGuid():N}@Ledger.local";
        await registerPage.RegisterAsync("Emma Leroy", uniqueEmail, "Password123", "Password123");
        await Page.WaitForURLAsync("**/Accounts*");

        // Act
        await reportsPage.NavigateAsync(BaseUrl);
        var isLoaded = await reportsPage.IsPageLoadedAsync();
        var title = await reportsPage.GetTitleTextAsync();
        var isDashboardsActive = await reportsPage.IsDashboardsTabActiveAsync();

        // Assert
        isLoaded.Should().BeTrue();
        title.Should().NotBeNullOrWhiteSpace();
        isDashboardsActive.Should().BeTrue();
    }

    [Fact]
    public async Task PivotTab_WhenClicked_NavigatesToPivotTabAndActivatesView()
    {
        // Arrange
        var registerPage = new RegisterPage(Page);
        var reportsPage = new ReportsPage(Page);

        await registerPage.NavigateAsync(BaseUrl);
        var uniqueEmail = $"pivot_{Guid.NewGuid():N}@Ledger.local";
        await registerPage.RegisterAsync("Felix Roux", uniqueEmail, "Password123", "Password123");
        await Page.WaitForURLAsync("**/Accounts*");

        await reportsPage.NavigateAsync(BaseUrl);

        // Act
        await reportsPage.ClickPivotTabAsync();
        await Page.WaitForURLAsync("**/Reports*tab=pivot*");

        // Assert
        Page.Url.Should().Contain("tab=pivot");
        var isPivotActive = await reportsPage.IsPivotTabActiveAsync();
        isPivotActive.Should().BeTrue();
    }

    [Fact]
    public async Task AddWidget_WhenSubcategoryIsMarkedSavings_DisplaysDepositsMinusWithdrawalsOfThatSubcategory()
    {
        // Arrange
        await RegisterAndSignInAsync();
        var checkingId = await CreateAccountAndGetIdAsync();
        var savingsSubcategoryId = await SeedSavingsTransfersAsync(checkingId);
        var editCategoryPage = new EditCategoryPage(Page);
        await editCategoryPage.NavigateAsync(BaseUrl, savingsSubcategoryId);
        await editCategoryPage.MarkAsSavingsAndSaveAsync();
        var reportsPage = new ReportsPage(Page);
        await reportsPage.NavigateAsync(BaseUrl);

        // Act
        await reportsPage.AddWidgetAsync("Épargne E2E", "KpiSavingsAccounts", "current_month");

        // Assert
        await Expect(reportsPage.KpiValueOf("Épargne E2E")).ToHaveTextAsync(new Regex(@"^\s*\+400,00\s€\s*$", RegexOptions.None, TimeSpan.FromSeconds(1)));
    }

    // Le compte courant verse 500 sur le livret puis en récupère 100, sous la sous-catégorie à marquer : 400 mis de côté.
    // Le crédit côté livret reste sans catégorie, comme le recommande l'aide du marqueur, et le salaire n'est pas de l'épargne.
    private async Task<Guid> SeedSavingsTransfersAsync(Guid checkingId)
    {
        using var scope = WebFixture.KestrelServices.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var checking = await db.BankAccounts.IgnoreQueryFilters().SingleAsync(a => a.Id == checkingId);
        var livret = new BankAccount { UserId = checking.UserId, BankId = checking.BankId, Name = "Livret A E2E", Type = AccountType.LivretA };
        var parent = new Category { UserId = checking.UserId, Name = "Mouvements E2E" };
        var savingsTransfer = new Category { UserId = checking.UserId, Name = "Virement livret E2E", ParentCategoryId = parent.Id };
        db.BankAccounts.Add(livret);
        db.Categories.AddRange(parent, savingsTransfer);
        var today = DateTime.Today;
        db.Transactions.AddRange(
            new Transaction { UserId = checking.UserId, BankAccountId = checking.Id, Date = today, Amount = 2000m, Type = TransactionType.Credit, Label = "Salaire" },
            new Transaction { UserId = checking.UserId, BankAccountId = checking.Id, Date = today, Amount = 500m, Type = TransactionType.Debit, Label = "Virement vers livret", CategoryId = savingsTransfer.Id },
            new Transaction { UserId = checking.UserId, BankAccountId = checking.Id, Date = today, Amount = 100m, Type = TransactionType.Credit, Label = "Retour du livret", CategoryId = savingsTransfer.Id },
            new Transaction { UserId = checking.UserId, BankAccountId = livret.Id, Date = today, Amount = 500m, Type = TransactionType.Credit, Label = "Virement reçu" });
        await db.SaveChangesAsync();
        return savingsTransfer.Id;
    }
}
