using System.Text.RegularExpressions;
using AwesomeAssertions;
using Ledger.Features.Accounts.Entities;
using Ledger.Features.Accounts.Services;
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
    public async Task StatusBadge_WhenManualOperationIsShownInEnglish_ShowsStatusNameInEnglish()
    {
        // Arrange
        await RegisterAndSignInAsync();
        var accountId = await CreateAccountAndGetIdAsync();
        var page = new AccountDetailsPage(Page);
        await page.NavigateAsync(BaseUrl, accountId);
        await page.ManualEntry.CreateDebitAsync("Fromagerie statut E2E", "6,20");
        await Expect(page.ManualEntry.Result).ToContainTextAsync("L'opération a été ajoutée.");
        await Page.GotoAsync($"{BaseUrl}/SetLanguage?culture=en&returnUrl=%2F");

        // Act
        await page.NavigateAsync(BaseUrl, accountId);

        // Assert
        await Expect(page.StatusButtonForLabel("Fromagerie statut E2E")).ToHaveTextAsync("Cleared");
    }

    [Fact]
    public async Task StatusBadge_WhenStatusIsChangedFromRowMenuInEnglish_ShowsNewStatusNameInEnglish()
    {
        // Arrange
        var email = await RegisterAndSignInAsync();
        var accountId = await CreateAccountAndGetIdAsync();
        var ids = await SeedDebitsOfTodayAsync(email, accountId, "CAVISTE STATUT E2E");
        await Page.GotoAsync($"{BaseUrl}/SetLanguage?culture=en&returnUrl=%2F");
        var page = new AccountDetailsPage(Page);
        await page.NavigateAsync(BaseUrl, accountId);

        // Act
        await page.ChangeStatusAsync(ids[0], "Pending");

        // Assert
        await Expect(page.StatusButton(ids[0])).ToHaveTextAsync("Pending");
    }

    [Fact]
    public async Task StatusBadge_WhenStatusIsAppliedToSelectionInEnglish_ShowsNewStatusNameInEnglish()
    {
        // Arrange
        var email = await RegisterAndSignInAsync();
        var accountId = await CreateAccountAndGetIdAsync();
        var ids = await SeedDebitsOfTodayAsync(email, accountId, "ENCADREUR STATUT E2E");
        await Page.GotoAsync($"{BaseUrl}/SetLanguage?culture=en&returnUrl=%2F");
        var page = new AccountDetailsPage(Page);
        await page.NavigateAsync(BaseUrl, accountId);
        await page.BulkActions.SelectAsync("ENCADREUR STATUT E2E");

        // Act
        await page.BulkActions.ApplyStatusAsync("Pending");

        // Assert
        await Expect(page.StatusButton(ids[0])).ToHaveTextAsync("Pending");
    }

    [Fact]
    public async Task StatusBadge_WhenCategoryIsChangedInEnglish_KeepsStatusNameInEnglish()
    {
        // Arrange
        var email = await RegisterAndSignInAsync();
        var accountId = await CreateAccountAndGetIdAsync();
        var ids = await SeedDebitsOfTodayAsync(email, accountId, "PRIMEUR STATUT E2E");
        await Page.GotoAsync($"{BaseUrl}/SetLanguage?culture=en&returnUrl=%2F");
        var page = new AccountDetailsPage(Page);
        await page.NavigateAsync(BaseUrl, accountId);

        // Act
        await page.ChangeCategoryAsync(ids[0], "Groceries", "Groceries & Supermarket");

        // Assert
        await Expect(page.StatusButton(ids[0])).ToHaveTextAsync("Cleared");
    }

    [Fact]
    public async Task NavigateAsync_WhenWindowIs1024PixelsWide_HasNoHorizontalScroll()
    {
        // Arrange
        await RegisterAndSignInAsync();
        var accountId = await CreateAccountAndGetIdAsync();
        var page = new AccountDetailsPage(Page);
        await Page.SetViewportSizeAsync(1024, 768);

        // Act
        await page.NavigateAsync(BaseUrl, accountId);

        // Assert
        (await page.HasHorizontalOverflowAsync()).Should().BeFalse();
    }

    [Fact]
    public async Task ExpensesKpi_WhenAccountHasNoDebit_ShowsZeroWithoutMinusSign()
    {
        // Arrange
        await RegisterAndSignInAsync();
        var accountId = await CreateAccountAndGetIdAsync();
        var page = new AccountDetailsPage(Page);

        // Act
        await page.NavigateAsync(BaseUrl, accountId);

        // Assert
        await Expect(page.ExpensesKpi).ToHaveTextAsync("0,00 €");
    }

    [Fact]
    public async Task FiltersAppliedBadge_WhenAccountOpensOnDefaultPeriod_IsHidden()
    {
        // Arrange
        await RegisterAndSignInAsync();
        var accountId = await CreateAccountAndGetIdAsync();
        var page = new AccountDetailsPage(Page);

        // Act
        await page.NavigateAsync(BaseUrl, accountId);

        // Assert
        await Expect(page.FiltersAppliedBadge).ToBeHiddenAsync();
    }

    [Fact]
    public async Task FiltersAppliedBadge_WhenAnotherPeriodIsChosen_IsShown()
    {
        // Arrange
        await RegisterAndSignInAsync();
        var accountId = await CreateAccountAndGetIdAsync();
        var page = new AccountDetailsPage(Page);

        // Act
        await page.NavigateWithPeriodAsync(BaseUrl, accountId, BudgetPeriodCalculator.LastMonth);

        // Assert
        await Expect(page.FiltersAppliedBadge).ToBeVisibleAsync();
    }

    [Fact]
    public async Task QuickRule_WhenInterfaceIsInEnglishAndNoRuleMatches_SaysSoInEnglish()
    {
        // Arrange
        var email = await RegisterAndSignInAsync();
        var accountId = await CreateAccountAndGetIdAsync();
        var ids = await SeedDebitsOfTodayAsync(email, accountId, "LIBRAIRIE SANS REGLE E2E");
        await Page.GotoAsync($"{BaseUrl}/SetLanguage?culture=en&returnUrl=%2F");
        var page = new AccountDetailsPage(Page);
        await page.NavigateAsync(BaseUrl, accountId);

        // Act
        await page.OpenQuickRuleAsync(ids[0]);

        // Assert
        await Expect(page.QuickRuleExistingRules).ToHaveTextAsync("No rule currently categorizes this kind of operation.");
    }

    [Fact]
    public async Task AccountTypeBadge_WhenInterfaceIsInEnglishAndAccountHasStandardType_ShowsTypeNameInEnglish()
    {
        // Arrange
        var email = await RegisterAndSignInAsync();
        var accountId = await CreateAccountAndGetIdAsync();
        await SeedForUserAsync(email, async (db, _) =>
        {
            var account = await db.BankAccounts.IgnoreQueryFilters().SingleAsync(a => a.Id == accountId);
            account.CustomAccountTypeId = null;
            account.Type = AccountType.Pea;
            await db.SaveChangesAsync();
        });
        await Page.GotoAsync($"{BaseUrl}/SetLanguage?culture=en&returnUrl=%2F");
        var page = new AccountDetailsPage(Page);

        // Act
        await page.NavigateAsync(BaseUrl, accountId);

        // Assert
        await Expect(page.AccountTypeBadge).ToHaveTextAsync("Equity Savings Plan (PEA)");
    }

    [Fact]
    public async Task Split_WhenInterfaceIsInEnglish_FormatsAmountsInEnglish()
    {
        // Arrange
        var email = await RegisterAndSignInAsync();
        var accountId = await CreateAccountAndGetIdAsync();
        var ids = await SeedDebitsOfTodayAsync(email, accountId, "QUINCAILLERIE E2E");
        await Page.GotoAsync($"{BaseUrl}/SetLanguage?culture=en&returnUrl=%2F");
        var page = new AccountDetailsPage(Page);
        await page.NavigateAsync(BaseUrl, accountId);

        // Act
        await page.OpenSplitAsync(ids[0]);

        // Assert
        await Expect(page.SplitTotalAmount).ToHaveTextAsync("-€10.00");
    }

    [Fact]
    public async Task Split_WhenAccountIsInDollars_ShowsTheSameSymbolAsTheTable()
    {
        // Arrange
        var email = await RegisterAndSignInAsync();
        var accountId = await CreateAccountAndGetIdAsync();
        var ids = await SeedDebitsOfTodayAsync(email, accountId, "LIBRAIRIE DOLLARS E2E");
        await SeedForUserAsync(email, async (db, _) =>
        {
            var account = await db.BankAccounts.IgnoreQueryFilters().SingleAsync(a => a.Id == accountId);
            account.Currency = "USD";
            await db.SaveChangesAsync();
        });
        var page = new AccountDetailsPage(Page);
        await page.NavigateAsync(BaseUrl, accountId);

        // Act
        await page.OpenSplitAsync(ids[0]);

        // Assert
        await Expect(page.SplitTotalAmount).ToHaveTextAsync("-10,00 $");
    }

    [Fact]
    public async Task AmountFilter_WhenAccountIsInDollars_ShowsDollarSymbolInLabel()
    {
        // Arrange
        var email = await RegisterAndSignInAsync();
        var accountId = await CreateAccountAndGetIdAsync();
        await SeedForUserAsync(email, async (db, _) =>
        {
            var account = await db.BankAccounts.IgnoreQueryFilters().SingleAsync(a => a.Id == accountId);
            account.Currency = "USD";
            await db.SaveChangesAsync();
        });
        var page = new AccountDetailsPage(Page);

        // Act
        await page.NavigateAsync(BaseUrl, accountId);

        // Assert
        await Expect(page.AmountFilterLabel).ToHaveTextAsync("Filtre sur le montant ($)");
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
    public async Task RowActionsMenu_WhenOperationMatchesRuleAndExpense_ShowsTheirNames()
    {
        // Arrange
        var email = await RegisterAndSignInAsync();
        var accountId = await CreateAccountAndGetIdAsync();
        var transactionId = await SeedMatchedTransactionAsync(email, accountId, (db, userId, categoryId) =>
        {
            db.CategorizationRules.Add(new CategorizationRule { Id = Guid.NewGuid(), UserId = userId, Name = "Port E2E", Pattern = "(?i)DU PORT", TargetCategoryId = categoryId, Priority = 10, IsActive = true });
            db.RecurringExpenses.Add(new RecurringExpense { Id = Guid.NewGuid(), UserId = userId, Name = "Port, hebdo E2E", Pattern = "DU PORT", ExpectedAmount = 12.50m, AmountTolerancePercentage = 0.10m, IsActive = true });
        });
        var page = new AccountDetailsPage(Page);
        await page.NavigateAsync(BaseUrl, accountId);

        // Act
        await page.OpenRowActionsAsync(transactionId);

        // Assert
        await Expect(page.RowAction(transactionId, "rule")).ToContainTextAsync("Port E2E");
        await Expect(page.RowAction(transactionId, "recurring")).ToHaveTextAsync(new Regex(@"^\s*Charge récurrente\s*Port, hebdo E2E\s*$", RegexOptions.None, TimeSpan.FromSeconds(1)));
        await Expect(page.RowAction(transactionId, "split")).ToBeVisibleAsync();
        await Expect(page.RowAction(transactionId, "delete")).ToBeVisibleAsync();
    }

    [Fact]
    public async Task BulkDelete_WhenTwoOperationsAreSelectedAndConfirmed_RemovesOnlyThem()
    {
        // Arrange
        var email = await RegisterAndSignInAsync();
        var accountId = await CreateAccountAndGetIdAsync();
        var ids = await SeedDebitsOfTodayAsync(email, accountId, "SUPPRIMER A E2E", "SUPPRIMER B E2E", "GARDER C E2E");
        var page = new AccountDetailsPage(Page);
        await page.NavigateAsync(BaseUrl, accountId);
        await page.BulkActions.SelectAsync("SUPPRIMER A E2E");
        await page.BulkActions.SelectAsync("SUPPRIMER B E2E");

        // Act
        var confirmation = await page.BulkActions.DeleteSelectedAsync();

        // Assert
        await Expect(page.BulkActions.SelectionCheckbox("SUPPRIMER A E2E")).ToHaveCountAsync(0);
        await Expect(page.BulkActions.SelectionCheckbox("GARDER C E2E")).ToBeVisibleAsync();
        var remaining = await QueryDatabaseAsync(db => db.Transactions.IgnoreQueryFilters().Where(t => ids.Contains(t.Id)).Select(t => t.Id).ToListAsync());
        remaining.Should().Equal(ids[2]);
        confirmation.Should().StartWith("Supprimer définitivement les 2 opérations sélectionnées ?");
    }

    [Fact]
    public async Task DeleteAction_WhenConfirmed_RemovesOperationFromAccount()
    {
        // Arrange
        var email = await RegisterAndSignInAsync();
        var accountId = await CreateAccountAndGetIdAsync();
        var transactionId = await SeedMatchedTransactionAsync(email, accountId, (_, _, _) => { });
        var page = new AccountDetailsPage(Page);
        await page.NavigateAsync(BaseUrl, accountId);

        // Act
        await page.DeleteOperationAsync(transactionId);

        // Assert
        await Expect(page.RowActionsButton(transactionId)).ToHaveCountAsync(0);
        var remaining = await QueryDatabaseAsync(db => db.Transactions.IgnoreQueryFilters().CountAsync(t => t.Id == transactionId));
        remaining.Should().Be(0);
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

    [Fact]
    public async Task OperationsReturnLink_WhenLeavingFilteredAccountToEditCategory_ReturnsToAccountWithItsFilter()
    {
        // Arrange
        var email = await RegisterAndSignInAsync();
        var accountId = await CreateAccountAndGetIdAsync();
        var categoryId = Guid.NewGuid();
        await SeedForUserAsync(email, async (db, userId) =>
        {
            db.Categories.Add(new Category { Id = categoryId, UserId = userId, Name = "Épargne E2E" });
            await db.SaveChangesAsync();
        });
        var accountPage = new AccountDetailsPage(Page);
        await accountPage.NavigateWithSearchAsync(BaseUrl, accountId, "boulangerie");
        var editCategoryPage = new EditCategoryPage(Page);
        await editCategoryPage.NavigateAsync(BaseUrl, categoryId);
        await editCategoryPage.MarkAsSavingsAndSaveAsync();
        var returnComponent = new OperationsReturnComponent(Page);

        // Act
        await Expect(returnComponent.Link).ToContainTextAsync("Compte courant E2E");
        await returnComponent.Link.ClickAsync();

        // Assert
        await Page.WaitForURLAsync(url => url.Contains($"/Accounts/Details/{accountId}", StringComparison.Ordinal));
        Page.Url.Should().Contain("SearchTerm=boulangerie");
        await Expect(accountPage.SearchTermInput).ToHaveValueAsync("boulangerie");
        await Expect(returnComponent.Link).ToBeHiddenAsync();
    }

    [Fact]
    public async Task AccountsListLink_WhenAccountWasViewedWithFilter_ReopensAccountWithThatFilter()
    {
        // Arrange
        await RegisterAndSignInAsync();
        var accountId = await CreateAccountAndGetIdAsync();
        var accountPage = new AccountDetailsPage(Page);
        await accountPage.NavigateWithSearchAsync(BaseUrl, accountId, "loyer");
        var accountsList = new AccountsListPage(Page);
        await accountsList.NavigateAsync(BaseUrl);

        // Act
        await accountsList.OpenAccountAsync(accountId);

        // Assert
        await Page.WaitForURLAsync(url => url.Contains($"/Accounts/Details/{accountId}", StringComparison.Ordinal));
        Page.Url.Should().Contain("SearchTerm=loyer");
        await Expect(accountPage.SearchTermInput).ToHaveValueAsync("loyer");
    }

    [Fact]
    public async Task OperationsReturnLink_WhenAnotherUserSignsInInSameTab_IsNotShown()
    {
        // Arrange
        await RegisterAndSignInAsync();
        var accountId = await CreateAccountAndGetIdAsync();
        await new AccountDetailsPage(Page).NavigateWithSearchAsync(BaseUrl, accountId, "boulangerie");
        await new AccountsListPage(Page).NavigateAsync(BaseUrl);
        var returnComponent = new OperationsReturnComponent(Page);
        await Expect(returnComponent.Link).ToBeVisibleAsync();

        // Act
        await new NavbarComponent(Page).ClickLogoutAsync();
        await RegisterAndSignInAsync();

        // Assert
        await Expect(returnComponent.Link).ToBeHiddenAsync();
    }

    [Fact]
    public async Task StatusMenu_WhenStatusIsChosenOnARow_UpdatesBadgeAndSavesStatus()
    {
        // Arrange
        var email = await RegisterAndSignInAsync();
        var accountId = await CreateAccountAndGetIdAsync();
        var transactionId = await SeedMatchedTransactionAsync(email, accountId, (_, _, _) => { });
        var page = new AccountDetailsPage(Page);
        await page.NavigateAsync(BaseUrl, accountId);

        // Act
        await page.ChangeStatusAsync(transactionId, "En attente");

        // Assert
        await Expect(page.StatusButton(transactionId)).ToContainTextAsync("En attente");
        await Expect(page.StatusButton(transactionId)).ToHaveAttributeAsync("aria-expanded", "false");
        var status = await QueryDatabaseAsync(db => db.Transactions.IgnoreQueryFilters().Where(t => t.Id == transactionId).Select(t => t.Status).SingleAsync());
        status.Should().Be(TransactionStatus.Pending);
    }

    [Fact]
    public async Task ColumnsMenu_WhenStatusColumnIsHidden_HidesItInHeaderAndRowsAfterReload()
    {
        // Arrange
        await ResetAccountDetailsColumnsAsync();
        try
        {
            var email = await RegisterAndSignInAsync();
            var accountId = await CreateAccountAndGetIdAsync();
            await SeedMatchedTransactionAsync(email, accountId, (_, _, _) => { });
            var page = new AccountDetailsPage(Page);
            await page.NavigateAsync(BaseUrl, accountId);

            // Act
            await page.HideColumnAsync("Statut");
            await page.NavigateAsync(BaseUrl, accountId);

            // Assert
            string[] expected = ["select", "date", "label", "category", "amount", "actions"];
            (await page.HeaderColumnKeysAsync()).Should().Equal(expected);
            (await page.FirstRowColumnKeysAsync()).Should().Equal(expected);
        }
        finally
        {
            await ResetAccountDetailsColumnsAsync();
        }
    }

    [Fact]
    public async Task ColumnHeaders_WhenAmountIsDraggedOntoDate_ShowsAmountBeforeDateAfterReload()
    {
        // Arrange
        await ResetAccountDetailsColumnsAsync();
        try
        {
            var email = await RegisterAndSignInAsync();
            var accountId = await CreateAccountAndGetIdAsync();
            await SeedMatchedTransactionAsync(email, accountId, (_, _, _) => { });
            var page = new AccountDetailsPage(Page);
            await page.NavigateAsync(BaseUrl, accountId);

            // Act
            await page.DragColumnOntoAsync("Montant", "Date");
            await page.NavigateAsync(BaseUrl, accountId);

            // Assert
            string[] expected = ["select", "amount", "date", "label", "category", "status", "actions"];
            (await page.HeaderColumnKeysAsync()).Should().Equal(expected);
            (await page.FirstRowColumnKeysAsync()).Should().Equal(expected);
        }
        finally
        {
            await ResetAccountDetailsColumnsAsync();
        }
    }

    [Fact]
    public async Task CategoryModal_WhenCategoryIsChosenInTree_SavesCategory()
    {
        // Arrange
        var email = await RegisterAndSignInAsync();
        var accountId = await CreateAccountAndGetIdAsync();
        var transactionId = await SeedMatchedTransactionAsync(email, accountId, (_, _, _) => { });
        var page = new AccountDetailsPage(Page);
        await page.NavigateAsync(BaseUrl, accountId);

        // Act
        await page.ChangeCategoryAsync(transactionId, "supermarché", "Alimentation, supermarché");

        // Assert
        var categoryName = await QueryDatabaseAsync(db => db.Transactions.IgnoreQueryFilters()
            .Where(t => t.Id == transactionId)
            .Select(t => t.Category == null ? null : t.Category.Name)
            .SingleAsync());
        categoryName.Should().Be("Alimentation, supermarché");
    }

    [Fact]
    public async Task CategoryModal_WhenDebitHasIncomeCategory_ShowsAnomalyAlertOnOpening()
    {
        // Arrange
        var email = await RegisterAndSignInAsync();
        var accountId = await CreateAccountAndGetIdAsync();
        var transactionId = Guid.NewGuid();
        await SeedForUserAsync(email, async (db, userId) =>
        {
            var income = new Category { Id = Guid.NewGuid(), UserId = userId, Name = "Revenus E2E", IsIncome = true };
            db.Categories.Add(income);
            db.Transactions.Add(new Transaction
            {
                Id = transactionId,
                UserId = userId,
                BankAccountId = accountId,
                Label = "CB LIBRAIRIE",
                Amount = 20m,
                Type = TransactionType.Debit,
                Date = DateTime.Today,
                CategoryId = income.Id
            });
            await db.SaveChangesAsync();
        });
        var page = new AccountDetailsPage(Page);
        await page.NavigateAsync(BaseUrl, accountId);

        // Act
        await page.OpenOperationAsync(transactionId);

        // Assert
        await Expect(page.CategoryAnomalyAlert).ToBeVisibleAsync();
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

    // La disposition des colonnes est un réglage de toute l'application : sans remise à zéro, ces tests changeraient l'affichage des suivants.
    private Task<int> ResetAccountDetailsColumnsAsync() =>
        QueryDatabaseAsync(db => db.AppSettings.Where(s => s.Key == "Ui.TableColumns.AccountDetails").ExecuteDeleteAsync());

    [Fact]
    public async Task AccountDetailsPage_WhenInterfaceIsInEnglish_ShowsApplyRulesModalInEnglish()
    {
        // Arrange
        await RegisterAndSignInAsync();
        var accountId = await CreateAccountAndGetIdAsync();
        await Page.GotoAsync($"{BaseUrl}/SetLanguage?culture=en&returnUrl=%2F");
        var page = new AccountDetailsPage(Page);
        await page.NavigateAsync(BaseUrl, accountId);

        // Act
        var title = page.ApplyRulesModalTitle;

        // Assert
        await Expect(title).ToHaveTextAsync("Apply rules to this account");
    }

    [Fact]
    public async Task CategoryModal_WhenInterfaceIsInEnglishAndBudgetMonthIsShifted_ShowsMonthNameInBadgeTooltipAfterSave()
    {
        // Arrange
        var email = await RegisterAndSignInAsync();
        var accountId = await CreateAccountAndGetIdAsync();
        var transactionId = Guid.NewGuid();
        var budgetMonth = DateTime.Today.AddDays(1 - DateTime.Today.Day).AddMonths(1);
        await SeedForUserAsync(email, async (db, userId) =>
        {
            db.Categories.Add(new Category { Id = Guid.NewGuid(), UserId = userId, Name = "Courses budget E2E" });
            db.Transactions.Add(new Transaction
            {
                Id = transactionId,
                UserId = userId,
                BankAccountId = accountId,
                Label = "CB BOULANGERIE DU PORT",
                Amount = 12.50m,
                Type = TransactionType.Debit,
                Date = DateTime.Today,
                BudgetDate = budgetMonth
            });
            await db.SaveChangesAsync();
        });
        await Page.GotoAsync($"{BaseUrl}/SetLanguage?culture=en&returnUrl=%2F");
        var page = new AccountDetailsPage(Page);
        await page.NavigateWithAllDatesAsync(BaseUrl, accountId);

        // Act
        await page.ChangeCategoryAsync(transactionId, "Courses budget", "Courses budget E2E");

        // Assert
        var expectedMonth = budgetMonth.ToString("MMMM yyyy", System.Globalization.CultureInfo.GetCultureInfo("en-US"));
        await Expect(page.BudgetBadge(transactionId)).ToHaveAttributeAsync("title", $"Counted in the budget of {expectedMonth}");
    }

    [Fact]
    public async Task CategoryModal_WhenInterfaceIsInSpanishAndBudgetMonthIsShifted_KeepsBadgeTooltipOfPageLoadAfterSave()
    {
        // Arrange
        var email = await RegisterAndSignInAsync();
        var accountId = await CreateAccountAndGetIdAsync();
        var transactionId = Guid.NewGuid();
        var budgetMonth = DateTime.Today.AddDays(1 - DateTime.Today.Day).AddMonths(1);
        await SeedForUserAsync(email, async (db, userId) =>
        {
            db.Categories.Add(new Category { Id = Guid.NewGuid(), UserId = userId, Name = "Courses budget E2E" });
            db.Transactions.Add(new Transaction
            {
                Id = transactionId,
                UserId = userId,
                BankAccountId = accountId,
                Label = "CB BOULANGERIE DU PORT",
                Amount = 12.50m,
                Type = TransactionType.Debit,
                Date = DateTime.Today,
                BudgetDate = budgetMonth
            });
            await db.SaveChangesAsync();
        });
        await Page.GotoAsync($"{BaseUrl}/SetLanguage?culture=es&returnUrl=%2F");
        var page = new AccountDetailsPage(Page);
        await page.NavigateWithAllDatesAsync(BaseUrl, accountId);
        var titleOnLoad = await page.BudgetBadge(transactionId).GetAttributeAsync("title");

        // Act
        await page.ChangeCategoryAsync(transactionId, "Courses budget", "Courses budget E2E");

        // Assert
        titleOnLoad.Should().NotBeNullOrEmpty();
        titleOnLoad.Should().EndWith(budgetMonth.ToString("Y", System.Globalization.CultureInfo.GetCultureInfo("es")));
        await Expect(page.BudgetBadge(transactionId)).ToHaveAttributeAsync("title", titleOnLoad ?? string.Empty);
    }

    [Fact]
    public async Task CategoryModal_WhenInterfaceIsInEnglishAndTransactionHasNote_ShowsNoteTooltipInEnglishAfterSave()
    {
        // Arrange
        var email = await RegisterAndSignInAsync();
        var accountId = await CreateAccountAndGetIdAsync();
        var transactionId = Guid.NewGuid();
        var budgetMonth = DateTime.Today.AddDays(1 - DateTime.Today.Day).AddMonths(1);
        await SeedForUserAsync(email, async (db, userId) =>
        {
            db.Categories.Add(new Category { Id = Guid.NewGuid(), UserId = userId, Name = "Courses budget E2E" });
            db.Transactions.Add(new Transaction
            {
                Id = transactionId,
                UserId = userId,
                BankAccountId = accountId,
                Label = "CB BOULANGERIE DU PORT",
                Amount = 12.50m,
                Type = TransactionType.Debit,
                Date = DateTime.Today,
                BudgetDate = budgetMonth,
                Notes = "Ticket conservé"
            });
            await db.SaveChangesAsync();
        });
        await Page.GotoAsync($"{BaseUrl}/SetLanguage?culture=en&returnUrl=%2F");
        var page = new AccountDetailsPage(Page);
        await page.NavigateWithAllDatesAsync(BaseUrl, accountId);

        // Act
        await page.ChangeCategoryAsync(transactionId, "Courses budget", "Courses budget E2E");

        // Assert
        await Expect(page.NoteBadge(transactionId)).ToHaveAttributeAsync("title", "Click to edit the note");
    }
}
