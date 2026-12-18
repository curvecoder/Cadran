using AwesomeAssertions;
using Ledger.Features.Accounts.Entities;
using Ledger.Features.Categories.Entities;
using Ledger.Features.Recurring.Entities;
using Ledger.Features.RulesEngine.Entities;
using Ledger.Tests.E2E.Infrastructure;
using Ledger.Tests.E2E.Pages;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using static Microsoft.Playwright.Assertions;

namespace Ledger.Tests.E2E.Tests;

/// <summary>
/// Test E2E de chargement de la page AccountDetails.
/// </summary>
[Collection(E2ETestCollection.Name)]
public sealed class AccountDetailsPageTests(AppWebTestFixture webFixture, PlaywrightFixture playwrightFixture)
    : AuthenticatedE2ETestBase(webFixture, playwrightFixture)
{
    [Fact]
    public async Task AccountDetailsPage_WhenLoaded_DisplaysMainContent()
    {
        // Arrange
        await RegisterAndSignInAsync();
        var accountId = await CreateAccountAndGetIdAsync();
        var page = new AccountDetailsPage(Page);

        // Act
        var response = await page.NavigateAsync(BaseUrl, accountId);

        // Assert
        response.Should().NotBeNull();
        response.Status.Should().Be(StatusCodes.Status200OK);
        await Expect(page.MainHeading).ToBeVisibleAsync();
    }

    [Fact]
    public async Task ManualEntry_WhenSubmittedFromAccountDetails_AddsOperationAndStaysOnAccount()
    {
        // Arrange
        await RegisterAndSignInAsync();
        var accountId = await CreateAccountAndGetIdAsync();
        var page = new AccountDetailsPage(Page);
        await page.NavigateAsync(BaseUrl, accountId);

        // Act
        await page.ManualEntry.CreateDebitAsync("Boulangerie compte E2E", "8,40");

        // Assert
        await Expect(page.ManualEntry.Result).ToContainTextAsync("L'opération a été ajoutée.");
        await Expect(Page.GetByText("Boulangerie compte E2E")).ToBeVisibleAsync();
        Page.Url.Should().Contain($"/Accounts/Details/{accountId}");
    }

    [Fact]
    public async Task QuickRule_WhenTransactionAlreadyMatchesRule_EditsThatRuleInsteadOfCreatingOne()
    {
        // Arrange
        var email = await RegisterAndSignInAsync();
        var accountId = await CreateAccountAndGetIdAsync();
        var ruleId = Guid.NewGuid();
        var transactionId = await SeedMatchedTransactionAsync(email, accountId, (db, userId, categoryId) =>
            db.CategorizationRules.Add(new CategorizationRule { Id = ruleId, UserId = userId, Name = "Boulangerie E2E", Pattern = "(?i)BOULANGERIE", TargetCategoryId = categoryId, Priority = 10, IsActive = true }));
        var page = new AccountDetailsPage(Page);
        await page.NavigateAsync(BaseUrl, accountId);

        // Act
        await page.OpenQuickRuleAsync(transactionId);
        await Expect(page.EditRuleDialog).ToBeVisibleAsync();
        await Expect(page.QuickRuleNameInput).ToHaveValueAsync("Boulangerie E2E");
        await page.QuickRuleNameInput.FillAsync("Boulangerie du quartier E2E");
        await page.SubmitQuickRuleAndWaitForReloadAsync();

        // Assert
        var rules = await QueryDatabaseAsync(db => db.CategorizationRules.IgnoreQueryFilters().Where(r => r.Id == ruleId || r.Name.StartsWith("Boulangerie")).ToListAsync());
        rules.Should().ContainSingle().Which.Name.Should().Be("Boulangerie du quartier E2E");
    }

    [Fact]
    public async Task QuickRecurring_WhenTransactionAlreadyMatchesExpense_EditsThatExpenseInsteadOfCreatingOne()
    {
        // Arrange
        var email = await RegisterAndSignInAsync();
        var accountId = await CreateAccountAndGetIdAsync();
        var expenseId = Guid.NewGuid();
        var transactionId = await SeedMatchedTransactionAsync(email, accountId, (db, userId, _) =>
            db.RecurringExpenses.Add(new RecurringExpense { Id = expenseId, UserId = userId, Name = "Pain hebdo E2E", Pattern = "BOULANGERIE", ExpectedAmount = 12.50m, AmountTolerancePercentage = 0.10m, IsActive = true }));
        var page = new AccountDetailsPage(Page);
        await page.NavigateAsync(BaseUrl, accountId);

        // Act
        await page.OpenQuickRecurringAsync(transactionId);
        await Expect(page.EditRecurringDialog).ToBeVisibleAsync();
        await Expect(page.QuickRecurringNameInput).ToHaveValueAsync("Pain hebdo E2E");
        await page.QuickRecurringNameInput.FillAsync("Pain de la semaine E2E");
        await page.SubmitQuickRecurringAndWaitForReloadAsync();

        // Assert
        var expenses = await QueryDatabaseAsync(db => db.RecurringExpenses.IgnoreQueryFilters().Where(e => e.Id == expenseId || e.Pattern.Contains("BOULANGERIE")).ToListAsync());
        var expense = expenses.Should().ContainSingle().Subject;
        expense.Name.Should().Be("Pain de la semaine E2E");
        expense.AmountTolerancePercentage.Should().Be(0.10m);
    }

    private async Task<Guid> SeedMatchedTransactionAsync(string email, Guid accountId, Action<Ledger.Infrastructure.Data.AppDbContext, string, Guid> addMatch)
    {
        var transactionId = Guid.NewGuid();
        await SeedForUserAsync(email, async (db, userId) =>
        {
            var category = new Category { Id = Guid.NewGuid(), UserId = userId, Name = "Alimentation E2E" };
            db.Categories.Add(category);
            db.Transactions.Add(new Transaction
            {
                Id = transactionId,
                UserId = userId,
                BankAccountId = accountId,
                Label = "CB BOULANGERIE DU PORT",
                Amount = 12.50m,
                Type = TransactionType.Debit,
                Date = DateTime.Today
            });
            addMatch(db, userId, category.Id);
            await db.SaveChangesAsync();
        });
        return transactionId;
    }
}
