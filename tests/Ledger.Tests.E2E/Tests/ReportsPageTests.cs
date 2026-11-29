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

    [Fact]
    public async Task MoveWidget_WhenSecondWidgetIsMovedUp_SwapsTheFirstTwoWidgetsAndKeepsTheRest()
    {
        // Arrange
        await RegisterAndSignInAsync();
        var reportsPage = new ReportsPage(Page);
        await reportsPage.NavigateAsync(BaseUrl);
        var before = await reportsPage.GetWidgetTitlesAsync();
        before.Should().HaveCountGreaterThan(2);

        // Act
        await reportsPage.MoveWidgetAsync(before[1], "Monter");

        // Assert
        var expected = new List<string> { before[1], before[0] };
        expected.AddRange(before.Skip(2));
        (await reportsPage.GetWidgetTitlesAsync()).Should().Equal(expected);
    }

    [Fact]
    public async Task MoveWidget_WhenMovedUp_SavesOrderWithoutReloadingThePage()
    {
        // Arrange
        await RegisterAndSignInAsync();
        var reportsPage = new ReportsPage(Page);
        await reportsPage.NavigateAsync(BaseUrl);
        var before = await reportsPage.GetWidgetTitlesAsync();
        await reportsPage.MarkCurrentDocumentAsync();

        // Act
        await reportsPage.MoveWidgetAsync(before[2], "Monter");

        // Assert
        (await reportsPage.IsMarkedDocumentStillLoadedAsync()).Should().BeTrue();
        var expected = new List<string> { before[0], before[2], before[1] };
        expected.AddRange(before.Skip(3));
        (await reportsPage.GetWidgetTitlesAsync()).Should().Equal(expected);
        await reportsPage.ReloadAsync();
        (await reportsPage.GetWidgetTitlesAsync()).Should().Equal(expected);
    }

    [Fact]
    public async Task MoveWidget_WhenSavingFails_RestoresPreviousOrderAndShowsError()
    {
        // Arrange
        await RegisterAndSignInAsync();
        var reportsPage = new ReportsPage(Page);
        await reportsPage.NavigateAsync(BaseUrl);
        var before = await reportsPage.GetWidgetTitlesAsync();
        await reportsPage.SimulateReorderFailureAsync();

        // Act
        await reportsPage.MoveWidgetAsync(before[1], "Monter");

        // Assert
        await Expect(reportsPage.WidgetOrderError).ToBeVisibleAsync();
        (await reportsPage.GetWidgetTitlesAsync()).Should().Equal(before);
    }

    [Fact]
    public async Task DragWidget_WhenSecondWidgetIsDroppedFirst_KeepsExactOrderAfterReload()
    {
        // Arrange
        await RegisterAndSignInAsync();
        var reportsPage = new ReportsPage(Page);
        await reportsPage.NavigateAsync(BaseUrl);
        var before = await reportsPage.GetWidgetTitlesAsync();
        before.Should().HaveCountGreaterThan(2);

        // Act
        await reportsPage.DragWidgetToFrontAsync(before[1]);
        await reportsPage.ReloadAsync();

        // Assert
        var expected = new List<string> { before[1], before[0] };
        expected.AddRange(before.Skip(2));
        (await reportsPage.GetWidgetTitlesAsync()).Should().Equal(expected);
    }

    [Fact]
    public async Task EditWidget_WhenTitleAndPeriodAreChanged_DisplaysNewTitlePeriodAndAmount()
    {
        // Arrange
        await RegisterAndSignInAsync();
        var checkingId = await CreateAccountAndGetIdAsync();
        await SeedExpensesThisMonthAndLastMonthAsync(checkingId);
        var reportsPage = new ReportsPage(Page);
        await reportsPage.NavigateAsync(BaseUrl);
        await reportsPage.AddWidgetAsync("Dépenses E2E", "KpiExpenses", "current_month");
        await Expect(reportsPage.KpiValueOf("Dépenses E2E")).ToHaveTextAsync(ExactAmount("30,00"));

        // Act
        await reportsPage.EditWidgetAsync("Dépenses E2E", "Dépenses du mois précédent", "last_month");

        // Assert
        (await reportsPage.GetWidgetTitlesAsync()).Should().Contain("Dépenses du mois précédent").And.NotContain("Dépenses E2E");
        await Expect(reportsPage.KpiSubtextOf("Dépenses du mois précédent")).ToHaveTextAsync("Mois précédent");
        await Expect(reportsPage.KpiValueOf("Dépenses du mois précédent")).ToHaveTextAsync(ExactAmount("70,00"));
    }

    [Fact]
    public async Task DashboardAccounts_WhenOneAccountIsSavedAsDefault_ExpensesKpiCountsOnlyThatAccount()
    {
        // Arrange
        await RegisterAndSignInAsync();
        var checkingId = await CreateAccountAndGetIdAsync();
        await SeedExpensesOnThreeAccountsAsync(checkingId);
        var reportsPage = new ReportsPage(Page);
        await reportsPage.NavigateAsync(BaseUrl);
        await reportsPage.AddWidgetAsync("Dépenses E2E", "KpiExpenses", "current_month");

        // Sans réglage enregistré, seuls les comptes courants comptent : le débit du livret (900) est exclu.
        await Expect(reportsPage.KpiValueOf("Dépenses E2E")).ToHaveTextAsync(ExactAmount("200,00"));

        // Act
        await reportsPage.SaveDashboardAccountsAsDefaultAsync("Compte joint E2E");
        await reportsPage.NavigateAsync(BaseUrl);

        // Assert
        await Expect(reportsPage.KpiValueOf("Dépenses E2E")).ToHaveTextAsync(ExactAmount("80,00"));
        await Expect(reportsPage.DashboardAccountsToggle).ToContainTextAsync("1 compte(s)");
    }

    [Fact]
    public async Task DashboardAccounts_WhenSelectionIsAppliedWithoutSaving_ExpensesKpiCountsOnlySelectedAccount()
    {
        // Arrange
        await RegisterAndSignInAsync();
        var checkingId = await CreateAccountAndGetIdAsync();
        await SeedExpensesOnThreeAccountsAsync(checkingId);
        var reportsPage = new ReportsPage(Page);
        await reportsPage.NavigateAsync(BaseUrl);
        await reportsPage.AddWidgetAsync("Dépenses E2E", "KpiExpenses", "current_month");

        // Act
        await reportsPage.ApplyDashboardAccountsAsync("Compte courant E2E", "Livret A E2E");

        // Assert
        await Expect(reportsPage.KpiValueOf("Dépenses E2E")).ToHaveTextAsync(ExactAmount("1 020,00"));
        await Expect(reportsPage.DashboardAccountsToggle).ToContainTextAsync("Sélection non enregistrée");
    }

    // Le séparateur de milliers français est une espace fine insécable : toute espace du montant attendu accepte un blanc Unicode.
    private static Regex ExactAmount(string amount) =>
        new($@"^\s*{Regex.Escape(amount).Replace(@"\ ", @"\s", StringComparison.Ordinal)}\s€\s*$", RegexOptions.None, TimeSpan.FromSeconds(1));

    // 30 ce mois-ci, 70 le mois précédent : changer la période du widget doit faire passer le KPI de l'un à l'autre.
    private async Task SeedExpensesThisMonthAndLastMonthAsync(Guid checkingId)
    {
        using var scope = WebFixture.KestrelServices.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var checking = await db.BankAccounts.IgnoreQueryFilters().SingleAsync(a => a.Id == checkingId);
        var today = DateTime.Today;
        var lastMonth = new DateTime(today.Year, today.Month, 1, 0, 0, 0, DateTimeKind.Unspecified).AddMonths(-1).AddDays(14);
        db.Transactions.AddRange(
            new Transaction { UserId = checking.UserId, BankAccountId = checking.Id, Date = today, Amount = 30m, Type = TransactionType.Debit, Label = "Boulangerie" },
            new Transaction { UserId = checking.UserId, BankAccountId = checking.Id, Date = lastMonth, Amount = 70m, Type = TransactionType.Debit, Label = "Pharmacie" });
        await db.SaveChangesAsync();
    }

    // Compte courant 120, compte joint 80, livret 900 : seuls les deux premiers sont des comptes courants.
    private async Task SeedExpensesOnThreeAccountsAsync(Guid checkingId)
    {
        using var scope = WebFixture.KestrelServices.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var checking = await db.BankAccounts.IgnoreQueryFilters().SingleAsync(a => a.Id == checkingId);
        var joint = new BankAccount { UserId = checking.UserId, BankId = checking.BankId, Name = "Compte joint E2E", Type = AccountType.Checking };
        var livret = new BankAccount { UserId = checking.UserId, BankId = checking.BankId, Name = "Livret A E2E", Type = AccountType.LivretA };
        db.BankAccounts.AddRange(joint, livret);
        var today = DateTime.Today;
        db.Transactions.AddRange(
            new Transaction { UserId = checking.UserId, BankAccountId = checking.Id, Date = today, Amount = 120m, Type = TransactionType.Debit, Label = "Courses" },
            new Transaction { UserId = checking.UserId, BankAccountId = joint.Id, Date = today, Amount = 80m, Type = TransactionType.Debit, Label = "Restaurant" },
            new Transaction { UserId = checking.UserId, BankAccountId = livret.Id, Date = today, Amount = 900m, Type = TransactionType.Debit, Label = "Retrait livret" });
        await db.SaveChangesAsync();
    }

    [Fact]
    public async Task PivotTab_WhenCategoriesMixIncomeAndExpenses_DisplaysIncomeExpenseAndSignedBalance()
    {
        // Arrange
        await RegisterAndSignInAsync();
        var checkingId = await CreateAccountAndGetIdAsync();
        await SeedCategorizedFlowsAsync(checkingId);
        var reportsPage = new ReportsPage(Page);

        // Act
        await reportsPage.NavigateToCurrentMonthPivotAsync(BaseUrl, "All", "Category");

        // Assert
        await Expect(reportsPage.PivotFooterTotalOf("income")).ToHaveTextAsync(Amount(@"\+\s2\s000,00"));
        await Expect(reportsPage.PivotFooterTotalOf("expense")).ToHaveTextAsync(Amount(@"-\s950,00"));
        await Expect(reportsPage.PivotFooterTotalOf("balance")).ToHaveTextAsync(Amount(@"\+\s1\s050,00"));
        await Expect(reportsPage.PivotHeaderTotal).ToContainTextAsync(Amount(@"\+\s1\s050,00", anchored: false));
    }

    [Fact]
    public async Task PivotTab_WhenGroupedByAccount_SplitsGrossCreditsAndDebits()
    {
        // Arrange
        await RegisterAndSignInAsync();
        var checkingId = await CreateAccountAndGetIdAsync();
        await SeedUncategorizedAccountFlowsAsync(checkingId);
        var reportsPage = new ReportsPage(Page);

        // Act
        await reportsPage.NavigateToCurrentMonthPivotAsync(BaseUrl, "All", "Account");

        // Assert
        await Expect(reportsPage.PivotFooterTotalOf("income")).ToHaveTextAsync(Amount(@"\+\s2\s500,00"));
        await Expect(reportsPage.PivotFooterTotalOf("expense")).ToHaveTextAsync(Amount(@"-\s600,00"));
        await Expect(reportsPage.PivotFooterTotalOf("balance")).ToHaveTextAsync(Amount(@"\+\s1\s900,00"));
    }

    [Fact]
    public async Task PivotTab_WhenSubcategoryIsMarkedSavings_DisplaysSavingsLineAndBalanceNetOfSavings()
    {
        // Arrange
        await RegisterAndSignInAsync();
        var checkingId = await CreateAccountAndGetIdAsync();
        await SeedSalaryRentAndSavingsAsync(checkingId);
        var reportsPage = new ReportsPage(Page);

        // Act
        await reportsPage.NavigateToCurrentMonthPivotAsync(BaseUrl, "All", "Category");

        // Assert
        await Expect(reportsPage.PivotFooterTotalOf("income")).ToHaveTextAsync(Amount(@"\+\s2\s000,00"));
        await Expect(reportsPage.PivotFooterTotalOf("expense")).ToHaveTextAsync(Amount(@"-\s800,00"));
        await Expect(reportsPage.PivotFooterTotalOf("savings")).ToHaveTextAsync(Amount(@"-\s500,00"));
        await Expect(reportsPage.PivotFooterTotalOf("balance")).ToHaveTextAsync(Amount(@"\+\s700,00"));
    }

    [Fact]
    public async Task PivotTab_WhenMetricIsAverage_DisplaysAverageAmountPerDirectionWithoutBalance()
    {
        // Arrange
        await RegisterAndSignInAsync();
        var checkingId = await CreateAccountAndGetIdAsync();
        await SeedCategorizedFlowsAsync(checkingId);
        var reportsPage = new ReportsPage(Page);

        // Act
        await reportsPage.NavigateToCurrentMonthPivotAsync(BaseUrl, "All", "Category", "Average");

        // Assert
        await Expect(reportsPage.PivotFooterTotalOf("income")).ToHaveTextAsync(Amount(@"\+\s2\s000,00"));
        await Expect(reportsPage.PivotFooterTotalOf("expense")).ToHaveTextAsync(Amount(@"-\s475,00"));
        await Expect(reportsPage.PivotFooterRow("balance")).ToHaveCountAsync(0);
    }

    // Salaire en revenu, loyer en dépense, virement vers le livret sous une sous-catégorie marquée Épargne : solde 2 000 - 800 - 500 = +700.
    private async Task SeedSalaryRentAndSavingsAsync(Guid checkingId)
    {
        using var scope = WebFixture.KestrelServices.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var checking = await db.BankAccounts.IgnoreQueryFilters().SingleAsync(a => a.Id == checkingId);
        var salary = new Category { UserId = checking.UserId, Name = "Salaire E2E", IsIncome = true };
        var rent = new Category { UserId = checking.UserId, Name = "Loyer E2E" };
        var movements = new Category { UserId = checking.UserId, Name = "Mouvements E2E" };
        var livret = new Category { UserId = checking.UserId, Name = "Virement livret E2E", ParentCategoryId = movements.Id, IsSavings = true };
        db.Categories.AddRange(salary, rent, movements, livret);
        var today = DateTime.Today;
        db.Transactions.AddRange(
            new Transaction { UserId = checking.UserId, BankAccountId = checking.Id, Date = today, Amount = 2000m, Type = TransactionType.Credit, Label = "Salaire", CategoryId = salary.Id },
            new Transaction { UserId = checking.UserId, BankAccountId = checking.Id, Date = today, Amount = 800m, Type = TransactionType.Debit, Label = "Loyer", CategoryId = rent.Id },
            new Transaction { UserId = checking.UserId, BankAccountId = checking.Id, Date = today, Amount = 500m, Type = TransactionType.Debit, Label = "Virement vers livret", CategoryId = livret.Id });
        await db.SaveChangesAsync();
    }

    private static Regex Amount(string signedNumber, bool anchored = true)
    {
        var pattern = $@"{signedNumber}\s€";
        return new Regex(anchored ? $@"^\s*{pattern}\s*$" : pattern, RegexOptions.None, TimeSpan.FromSeconds(1));
    }

    // Salaire en revenu, loyer et courses en dépenses : le solde attendu est 2 000 - 950 = +1 050.
    private async Task SeedCategorizedFlowsAsync(Guid checkingId)
    {
        using var scope = WebFixture.KestrelServices.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var checking = await db.BankAccounts.IgnoreQueryFilters().SingleAsync(a => a.Id == checkingId);
        var salary = new Category { UserId = checking.UserId, Name = "Salaire E2E", IsIncome = true };
        var rent = new Category { UserId = checking.UserId, Name = "Loyer E2E" };
        var groceries = new Category { UserId = checking.UserId, Name = "Courses E2E" };
        db.Categories.AddRange(salary, rent, groceries);
        var today = DateTime.Today;
        db.Transactions.AddRange(
            new Transaction { UserId = checking.UserId, BankAccountId = checking.Id, Date = today, Amount = 2000m, Type = TransactionType.Credit, Label = "Salaire", CategoryId = salary.Id },
            new Transaction { UserId = checking.UserId, BankAccountId = checking.Id, Date = today, Amount = 800m, Type = TransactionType.Debit, Label = "Loyer", CategoryId = rent.Id },
            new Transaction { UserId = checking.UserId, BankAccountId = checking.Id, Date = today, Amount = 150m, Type = TransactionType.Debit, Label = "Courses", CategoryId = groceries.Id });
        await db.SaveChangesAsync();
    }

    // Sans catégorie : le courant reçoit 2 000 et verse 500, le livret reçoit 500 et rend 100 (flux bruts +2 500 / -600).
    private async Task SeedUncategorizedAccountFlowsAsync(Guid checkingId)
    {
        using var scope = WebFixture.KestrelServices.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var checking = await db.BankAccounts.IgnoreQueryFilters().SingleAsync(a => a.Id == checkingId);
        var livret = new BankAccount { UserId = checking.UserId, BankId = checking.BankId, Name = "Livret A E2E", Type = AccountType.LivretA };
        db.BankAccounts.Add(livret);
        var today = DateTime.Today;
        db.Transactions.AddRange(
            new Transaction { UserId = checking.UserId, BankAccountId = checking.Id, Date = today, Amount = 2000m, Type = TransactionType.Credit, Label = "Salaire" },
            new Transaction { UserId = checking.UserId, BankAccountId = checking.Id, Date = today, Amount = 500m, Type = TransactionType.Debit, Label = "Virement vers livret" },
            new Transaction { UserId = checking.UserId, BankAccountId = livret.Id, Date = today, Amount = 500m, Type = TransactionType.Credit, Label = "Virement reçu" },
            new Transaction { UserId = checking.UserId, BankAccountId = livret.Id, Date = today, Amount = 100m, Type = TransactionType.Debit, Label = "Retrait" });
        await db.SaveChangesAsync();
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
