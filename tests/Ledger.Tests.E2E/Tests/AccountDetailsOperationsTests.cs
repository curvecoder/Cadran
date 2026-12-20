using System.Text.RegularExpressions;
using AwesomeAssertions;
using Ledger.Features.Accounts.Entities;
using Ledger.Features.Categories.Entities;
using Ledger.Features.Merchants.Entities;
using Ledger.Features.Recurring.Entities;
using Ledger.Tests.E2E.Infrastructure;
using Ledger.Tests.E2E.Pages;
using Microsoft.EntityFrameworkCore;
using static Microsoft.Playwright.Assertions;

namespace Ledger.Tests.E2E.Tests;

/// <summary>
/// Tests E2E des actions sur les opérations de la page AccountDetails : ventilation, statut groupé, modale de modification,
/// règle et charge récurrente rapides, période, pagination et modes d'affichage.
/// </summary>
[Collection(E2ETestCollection.Name)]
public sealed class AccountDetailsOperationsTests(AppWebTestFixture webFixture, PlaywrightFixture playwrightFixture)
    : AuthenticatedE2ETestBase(webFixture, playwrightFixture)
{
    [Fact]
    public async Task SaveSplits_WhenTwoLinesBalanceTheAmount_StoresBothSplits()
    {
        // Arrange
        var email = await RegisterAndSignInAsync();
        var accountId = await CreateAccountAndGetIdAsync();
        var transactionId = (await SeedDebitsOfTodayAsync(email, accountId, "VENTILATION DEUX PARTS E2E"))[0];
        var categories = await SeedCategoriesAsync(email, "Bricolage E2E", "Jardin E2E");
        var page = new AccountDetailsPage(Page);
        await page.NavigateAsync(BaseUrl, accountId);
        await page.OpenSplitAsync(transactionId);
        await Expect(page.SplitLines).ToHaveCountAsync(2);

        // Act
        await page.SplitAmountInput(0).FillAsync("6.00");
        await page.SplitCategorySelect(0).SelectOptionAsync(categories[0].ToString());
        await page.SplitAmountInput(1).FillAsync("4.00");
        await page.SplitCategorySelect(1).SelectOptionAsync(categories[1].ToString());
        await page.SplitNotesInput(1).FillAsync("Peinture");
        await Expect(page.SplitSaveButton).ToBeEnabledAsync();
        await page.SaveSplitsAndWaitForReloadAsync();

        // Assert
        var splits = await QueryDatabaseAsync(db => db.TransactionSplits.IgnoreQueryFilters().Where(s => s.TransactionId == transactionId).ToListAsync());
        splits.Should().HaveCount(2);
        splits.Should().ContainSingle(s => s.Amount == 6.00m && s.CategoryId == categories[0] && s.Notes == null);
        splits.Should().ContainSingle(s => s.Amount == 4.00m && s.CategoryId == categories[1] && s.Notes == "Peinture");
        var isSplit = await QueryDatabaseAsync(db => db.Transactions.IgnoreQueryFilters().Where(t => t.Id == transactionId).Select(t => t.IsSplit).SingleAsync());
        isSplit.Should().BeTrue();
    }

    [Fact]
    public async Task SaveSplits_WhenALineIsAddedAndAmountsBalance_StoresThreeSplits()
    {
        // Arrange
        var email = await RegisterAndSignInAsync();
        var accountId = await CreateAccountAndGetIdAsync();
        var transactionId = (await SeedDebitsOfTodayAsync(email, accountId, "VENTILATION TROIS PARTS E2E"))[0];
        var categories = await SeedCategoriesAsync(email, "Courses E2E", "Loisirs E2E", "Santé E2E");
        var page = new AccountDetailsPage(Page);
        await page.NavigateAsync(BaseUrl, accountId);
        await page.OpenSplitAsync(transactionId);
        await Expect(page.SplitLines).ToHaveCountAsync(2);

        // Act
        await page.SplitAddLineButton.ClickAsync();
        await Expect(page.SplitLines).ToHaveCountAsync(3);
        await page.SplitAmountInput(0).FillAsync("4.00");
        await page.SplitAmountInput(1).FillAsync("3.50");
        await page.SplitAmountInput(2).FillAsync("2.50");
        await Expect(page.SplitRemainingBadge).ToContainTextAsync("équilibré");
        for (var index = 0; index < categories.Length; index++)
        {
            await page.SplitCategorySelect(index).SelectOptionAsync(categories[index].ToString());
        }

        await page.SaveSplitsAndWaitForReloadAsync();

        // Assert
        var splits = await QueryDatabaseAsync(db => db.TransactionSplits.IgnoreQueryFilters().Where(s => s.TransactionId == transactionId).ToListAsync());
        splits.Should().HaveCount(3);
        splits.Should().ContainSingle(s => s.Amount == 4.00m && s.CategoryId == categories[0]);
        splits.Should().ContainSingle(s => s.Amount == 3.50m && s.CategoryId == categories[1]);
        splits.Should().ContainSingle(s => s.Amount == 2.50m && s.CategoryId == categories[2]);
    }

    [Fact]
    public async Task SaveSplits_WhenAmountsDoNotBalanceTheOperation_DisablesSaveAndShowsRemainder()
    {
        // Arrange
        var email = await RegisterAndSignInAsync();
        var accountId = await CreateAccountAndGetIdAsync();
        var transactionId = (await SeedDebitsOfTodayAsync(email, accountId, "VENTILATION DESEQUILIBRE E2E"))[0];
        var page = new AccountDetailsPage(Page);
        await page.NavigateAsync(BaseUrl, accountId);
        await page.OpenSplitAsync(transactionId);
        await Expect(page.SplitLines).ToHaveCountAsync(2);

        // Act
        await page.SplitAmountInput(0).FillAsync("3.00");

        // Assert
        await Expect(page.SplitSaveButton).ToBeDisabledAsync();
        await Expect(page.SplitRemainingBadge).ToContainTextAsync("2,00");
        await Expect(page.SplitRemainingBadge).ToContainTextAsync("restant");
    }

    [Fact]
    public async Task RemoveSplitLine_WhenAFilledLineIsRemoved_RecalculatesTheRemainder()
    {
        // Arrange
        var email = await RegisterAndSignInAsync();
        var accountId = await CreateAccountAndGetIdAsync();
        var transactionId = (await SeedDebitsOfTodayAsync(email, accountId, "VENTILATION LIGNE RETIREE E2E"))[0];
        var page = new AccountDetailsPage(Page);
        await page.NavigateAsync(BaseUrl, accountId);
        await page.OpenSplitAsync(transactionId);
        await Expect(page.SplitLines).ToHaveCountAsync(2);
        await page.SplitAddLineButton.ClickAsync();
        await Expect(page.SplitLines).ToHaveCountAsync(3);
        await page.SplitAmountInput(0).FillAsync("4.00");
        await page.SplitAmountInput(1).FillAsync("3.00");
        await page.SplitAmountInput(2).FillAsync("3.00");
        await Expect(page.SplitRemainingBadge).ToContainTextAsync("équilibré");

        // Act
        await page.SplitRemoveLineButton(2).ClickAsync();

        // Assert
        await Expect(page.SplitLines).ToHaveCountAsync(2);
        await Expect(page.SplitRemainingBadge).ToContainTextAsync("3,00");
        await Expect(page.SplitRemainingBadge).ToContainTextAsync("restant");
        await Expect(page.SplitSaveButton).ToBeDisabledAsync();
    }

    [Fact]
    public async Task RemoveSplitLine_WhenOnlyTwoLinesRemain_KeepsBothLines()
    {
        // Arrange
        var email = await RegisterAndSignInAsync();
        var accountId = await CreateAccountAndGetIdAsync();
        var transactionId = (await SeedDebitsOfTodayAsync(email, accountId, "VENTILATION DEUX LIGNES MINIMUM E2E"))[0];
        var page = new AccountDetailsPage(Page);
        await page.NavigateAsync(BaseUrl, accountId);
        await page.OpenSplitAsync(transactionId);
        await Expect(page.SplitLines).ToHaveCountAsync(2);

        // Act
        var alertMessage = await page.RemoveSplitLineAndCaptureAlertAsync(1);

        // Assert
        await Expect(page.SplitLines).ToHaveCountAsync(2);
        alertMessage.Should().Be("Il faut au moins 2 sous-opérations pour scinder une opération.");
    }

    [Fact]
    public async Task RemoveSplits_WhenOperationIsSplitAndConfirmed_RestoresSingleOperation()
    {
        // Arrange
        var email = await RegisterAndSignInAsync();
        var accountId = await CreateAccountAndGetIdAsync();
        var transactionId = Guid.NewGuid();
        await SeedForUserAsync(email, async (db, userId) =>
        {
            db.Transactions.Add(new Transaction
            {
                Id = transactionId,
                UserId = userId,
                BankAccountId = accountId,
                Label = "VENTILATION A ANNULER E2E",
                Amount = 10m,
                Type = TransactionType.Debit,
                Date = DateTime.Today,
                IsSplit = true,
                Splits =
                [
                    new TransactionSplit { Id = Guid.NewGuid(), UserId = userId, Amount = 6m },
                    new TransactionSplit { Id = Guid.NewGuid(), UserId = userId, Amount = 4m }
                ]
            });
            await db.SaveChangesAsync();
        });
        var page = new AccountDetailsPage(Page);
        await page.NavigateAsync(BaseUrl, accountId);
        await page.OpenSplitAsync(transactionId);
        await Expect(page.SplitLines).ToHaveCountAsync(2);

        // Act
        await page.RemoveSplitsAndWaitForReloadAsync();

        // Assert
        var splitCount = await QueryDatabaseAsync(db => db.TransactionSplits.IgnoreQueryFilters().CountAsync(s => s.TransactionId == transactionId));
        splitCount.Should().Be(0);
        var isSplit = await QueryDatabaseAsync(db => db.Transactions.IgnoreQueryFilters().Where(t => t.Id == transactionId).Select(t => t.IsSplit).SingleAsync());
        isSplit.Should().BeFalse();
    }

    [Fact]
    public async Task ApplyBulkStatus_WhenTwoOfThreeOperationsAreSelected_UpdatesOnlyThoseTwo()
    {
        // Arrange
        var email = await RegisterAndSignInAsync();
        var accountId = await CreateAccountAndGetIdAsync();
        var ids = await SeedDebitsOfTodayAsync(email, accountId, "STATUT GROUPE A E2E", "STATUT GROUPE B E2E", "STATUT GROUPE C E2E");
        var page = new AccountDetailsPage(Page);
        await page.NavigateAsync(BaseUrl, accountId);
        await page.BulkActions.SelectAsync("STATUT GROUPE A E2E");
        await page.BulkActions.SelectAsync("STATUT GROUPE B E2E");
        await Expect(page.BulkActions.SelectedCount).ToHaveTextAsync("2");

        // Act
        await page.BulkActions.ApplyStatusAsync("En attente");

        // Assert
        await Expect(page.StatusButton(ids[0])).ToContainTextAsync("En attente");
        await Expect(page.StatusButton(ids[1])).ToContainTextAsync("En attente");
        await Expect(page.StatusButton(ids[2])).Not.ToContainTextAsync("En attente");
        await Expect(page.BulkActions.Bar).ToBeHiddenAsync();
        var statuses = await QueryDatabaseAsync(db => db.Transactions.IgnoreQueryFilters()
            .Where(t => ids.Contains(t.Id))
            .Select(t => new { t.Id, t.Status, StatusCode = t.CustomStatus == null ? null : t.CustomStatus.Code })
            .ToListAsync());
        statuses.Single(t => t.Id == ids[0]).Status.Should().Be(TransactionStatus.Pending);
        statuses.Single(t => t.Id == ids[0]).StatusCode.Should().Be("Pending");
        statuses.Single(t => t.Id == ids[1]).Status.Should().Be(TransactionStatus.Pending);
        statuses.Single(t => t.Id == ids[1]).StatusCode.Should().Be("Pending");
        statuses.Single(t => t.Id == ids[2]).Status.Should().Be(TransactionStatus.Cleared);
        statuses.Single(t => t.Id == ids[2]).StatusCode.Should().Be("Cleared");
    }

    [Fact]
    public async Task ToggleSelectAll_WhenHeaderCheckboxIsChecked_SelectsEveryOperation()
    {
        // Arrange
        var email = await RegisterAndSignInAsync();
        var accountId = await CreateAccountAndGetIdAsync();
        await SeedDebitsOfTodayAsync(email, accountId, "SELECTION A E2E", "SELECTION B E2E", "SELECTION C E2E");
        var page = new AccountDetailsPage(Page);
        await page.NavigateAsync(BaseUrl, accountId);

        // Act
        await page.BulkActions.SelectAllCheckbox.CheckAsync();

        // Assert
        await Expect(page.BulkActions.Bar).ToBeVisibleAsync();
        await Expect(page.BulkActions.SelectedCount).ToHaveTextAsync("3");
        await Expect(page.BulkActions.SelectionCheckbox("SELECTION A E2E")).ToBeCheckedAsync();
        await Expect(page.BulkActions.SelectionCheckbox("SELECTION C E2E")).ToBeCheckedAsync();
    }

    [Fact]
    public async Task ToggleSelectAll_WhenOneOperationIsUncheckedAfterSelectAll_ShowsIndeterminateHeader()
    {
        // Arrange
        var email = await RegisterAndSignInAsync();
        var accountId = await CreateAccountAndGetIdAsync();
        await SeedDebitsOfTodayAsync(email, accountId, "SELECTION A E2E", "SELECTION B E2E", "SELECTION C E2E");
        var page = new AccountDetailsPage(Page);
        await page.NavigateAsync(BaseUrl, accountId);
        await page.BulkActions.SelectAllCheckbox.CheckAsync();
        await Expect(page.BulkActions.SelectedCount).ToHaveTextAsync("3");

        // Act
        await page.BulkActions.SelectionCheckbox("SELECTION B E2E").UncheckAsync();

        // Assert
        await Expect(page.BulkActions.SelectedCount).ToHaveTextAsync("2");
        await Expect(page.BulkActions.SelectAllCheckbox).ToHaveJSPropertyAsync("indeterminate", true);
    }

    [Fact]
    public async Task ClearSelection_WhenUnselectIsClicked_HidesBarAndUnchecksEveryOperation()
    {
        // Arrange
        var email = await RegisterAndSignInAsync();
        var accountId = await CreateAccountAndGetIdAsync();
        await SeedDebitsOfTodayAsync(email, accountId, "SELECTION A E2E", "SELECTION B E2E", "SELECTION C E2E");
        var page = new AccountDetailsPage(Page);
        await page.NavigateAsync(BaseUrl, accountId);
        await page.BulkActions.SelectAllCheckbox.CheckAsync();
        await Expect(page.BulkActions.Bar).ToBeVisibleAsync();

        // Act
        await page.BulkActions.UnselectButton.ClickAsync();

        // Assert
        await Expect(page.BulkActions.Bar).ToBeHiddenAsync();
        await Expect(page.BulkActions.SelectionCheckbox("SELECTION A E2E")).Not.ToBeCheckedAsync();
        await Expect(page.BulkActions.SelectionCheckbox("SELECTION C E2E")).Not.ToBeCheckedAsync();
        await Expect(page.BulkActions.SelectAllCheckbox).Not.ToBeCheckedAsync();
    }

    [Fact]
    public async Task CategoryModal_WhenExistingMerchantIsPickedInList_LinksMerchantToOperation()
    {
        // Arrange
        var email = await RegisterAndSignInAsync();
        var accountId = await CreateAccountAndGetIdAsync();
        var transactionId = (await SeedDebitsOfTodayAsync(email, accountId, "CB TIERS EXISTANT E2E"))[0];
        var merchantId = await SeedMerchantAsync(email, "Boulanger E2E");
        var page = new AccountDetailsPage(Page);
        await page.NavigateAsync(BaseUrl, accountId);
        await page.OpenOperationAsync(transactionId);

        // Act
        await page.MerchantSearchInput.FillAsync("Boulang");
        await page.MerchantOption("Boulanger E2E").ClickAsync();
        await Expect(page.MerchantSearchInput).ToHaveValueAsync("Boulanger E2E");
        await page.SaveCategoryModalAsync();

        // Assert
        var linkedMerchantId = await QueryDatabaseAsync(db => db.Transactions.IgnoreQueryFilters().Where(t => t.Id == transactionId).Select(t => t.MerchantId).SingleAsync());
        linkedMerchantId.Should().Be(merchantId);
    }

    [Fact]
    public async Task CategoryModal_WhenNewMerchantNameIsChosenInList_CreatesAndLinksMerchant()
    {
        // Arrange
        var email = await RegisterAndSignInAsync();
        var accountId = await CreateAccountAndGetIdAsync();
        var transactionId = (await SeedDebitsOfTodayAsync(email, accountId, "CB TIERS NOUVEAU E2E"))[0];
        var merchantName = $"Fromagerie E2E {Guid.NewGuid():N}"[..24];
        var page = new AccountDetailsPage(Page);
        await page.NavigateAsync(BaseUrl, accountId);
        await page.OpenOperationAsync(transactionId);

        // Act
        await page.MerchantSearchInput.FillAsync(merchantName);
        await page.CreateMerchantOption.ClickAsync();
        await Expect(page.MerchantSearchInput).ToHaveValueAsync(merchantName);
        await page.SaveCategoryModalAsync();

        // Assert
        var merchants = await QueryDatabaseAsync(db => db.Merchants.IgnoreQueryFilters().Where(m => m.Name == merchantName).ToListAsync());
        var merchant = merchants.Should().ContainSingle().Subject;
        var linkedMerchantId = await QueryDatabaseAsync(db => db.Transactions.IgnoreQueryFilters().Where(t => t.Id == transactionId).Select(t => t.MerchantId).SingleAsync());
        linkedMerchantId.Should().Be(merchant.Id);
    }

    [Fact]
    public async Task CategoryModal_WhenBudgetIsShiftedToNextMonth_StoresFirstDayOfNextMonth()
    {
        // Arrange
        var email = await RegisterAndSignInAsync();
        var accountId = await CreateAccountAndGetIdAsync();
        var transactionId = (await SeedDebitsOfTodayAsync(email, accountId, "CB DECALAGE BUDGET E2E"))[0];
        var nextMonthStart = DateTime.Today.AddDays(1 - DateTime.Today.Day).AddMonths(1);
        var page = new AccountDetailsPage(Page);
        await page.NavigateAsync(BaseUrl, accountId);
        await page.OpenOperationAsync(transactionId);

        // Act
        await page.ShiftBudgetToNextMonthButton.ClickAsync();
        await Expect(page.BudgetDateInput).ToHaveValueAsync(nextMonthStart.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture));
        await page.SaveCategoryModalAsync();

        // Assert
        await Expect(page.BudgetBadge(transactionId)).ToBeVisibleAsync();
        var budgetDate = await QueryDatabaseAsync(db => db.Transactions.IgnoreQueryFilters().Where(t => t.Id == transactionId).Select(t => t.BudgetDate).SingleAsync());
        budgetDate.Should().Be(nextMonthStart);
    }

    [Fact]
    public async Task QuickRule_WhenNoRuleMatchesAndExistingMerchantIsPicked_CreatesRuleWithCategoryAndMerchant()
    {
        // Arrange
        var email = await RegisterAndSignInAsync();
        var accountId = await CreateAccountAndGetIdAsync();
        var transactionId = (await SeedDebitsOfTodayAsync(email, accountId, "CB LIBRAIRIE REGLE E2E"))[0];
        var categoryId = (await SeedCategoriesAsync(email, "Culture E2E"))[0];
        var merchantId = await SeedMerchantAsync(email, "Librairie du Port E2E");
        var page = new AccountDetailsPage(Page);
        await page.NavigateAsync(BaseUrl, accountId);
        await page.OpenQuickRuleAsync(transactionId);
        await Expect(page.QuickRuleExistingRules).ToHaveTextAsync("Aucune règle ne catégorise actuellement ce type d'opération.");

        // Act
        await page.QuickRuleNameInput.FillAsync("Règle librairie E2E");
        await page.QuickRuleKeywordInput.FillAsync("LIBRAIRIE REGLE E2E");
        await page.QuickRuleCategorySelect.SelectOptionAsync(categoryId.ToString());
        await page.QuickRuleMerchantInput.FillAsync("Librairie du");
        await page.QuickRuleMerchantOption("Librairie du Port E2E").ClickAsync();
        await Expect(page.QuickRuleMerchantInput).ToHaveValueAsync("Librairie du Port E2E");
        await page.SubmitQuickRuleAndWaitForReloadAsync();

        // Assert
        var operation = await QueryDatabaseAsync(db => db.Transactions.IgnoreQueryFilters().SingleAsync(t => t.Id == transactionId));
        operation.CategoryId.Should().Be(categoryId);
        operation.MerchantId.Should().Be(merchantId);
        var rules = await QueryDatabaseAsync(db => db.CategorizationRules.IgnoreQueryFilters().Where(r => r.Name == "Règle librairie E2E").ToListAsync());
        var rule = rules.Should().ContainSingle().Subject;
        rule.Pattern.Should().Be("(?i)LIBRAIRIE REGLE E2E");
        rule.TargetCategoryId.Should().Be(categoryId);
        rule.TargetMerchantId.Should().Be(merchantId);
        rule.TargetBankAccountId.Should().Be(accountId);
        rule.IsActive.Should().BeTrue();
    }

    [Fact]
    public async Task QuickRule_WhenNewMerchantNameIsChosenInList_CreatesMerchantAndLinksItToRule()
    {
        // Arrange
        var email = await RegisterAndSignInAsync();
        var accountId = await CreateAccountAndGetIdAsync();
        var transactionId = (await SeedDebitsOfTodayAsync(email, accountId, "CB PRIMEUR REGLE E2E"))[0];
        var categoryId = (await SeedCategoriesAsync(email, "Primeur E2E"))[0];
        var merchantName = $"Primeur E2E {Guid.NewGuid():N}"[..20];
        var page = new AccountDetailsPage(Page);
        await page.NavigateAsync(BaseUrl, accountId);
        await page.OpenQuickRuleAsync(transactionId);

        // Act
        await page.QuickRuleNameInput.FillAsync("Règle primeur E2E");
        await page.QuickRuleCategorySelect.SelectOptionAsync(categoryId.ToString());
        await page.QuickRuleMerchantInput.FillAsync(merchantName);
        await page.QuickRuleCreateMerchantOption.ClickAsync();
        await page.SubmitQuickRuleAndWaitForReloadAsync();

        // Assert
        var merchants = await QueryDatabaseAsync(db => db.Merchants.IgnoreQueryFilters().Where(m => m.Name == merchantName).ToListAsync());
        var merchant = merchants.Should().ContainSingle().Subject;
        var rules = await QueryDatabaseAsync(db => db.CategorizationRules.IgnoreQueryFilters().Where(r => r.Name == "Règle primeur E2E").ToListAsync());
        var rule = rules.Should().ContainSingle().Subject;
        rule.TargetCategoryId.Should().Be(categoryId);
        rule.TargetMerchantId.Should().Be(merchant.Id);
    }

    [Fact]
    public async Task QuickRecurring_WhenNoExpenseMatches_CreatesRecurringExpenseWithEnteredValues()
    {
        // Arrange
        var email = await RegisterAndSignInAsync();
        var accountId = await CreateAccountAndGetIdAsync();
        var transactionId = (await SeedDebitsOfTodayAsync(email, accountId, "PRLV SALLE SPORT E2E"))[0];
        var categoryId = (await SeedCategoriesAsync(email, "Sport E2E"))[0];
        var page = new AccountDetailsPage(Page);
        await page.NavigateAsync(BaseUrl, accountId);
        await page.OpenQuickRecurringAsync(transactionId);

        // Act
        await page.QuickRecurringNameInput.FillAsync("Abonnement salle E2E");
        await page.QuickRecurringPatternInput.FillAsync("SALLE SPORT E2E");
        await page.QuickRecurringAmountInput.FillAsync("29.90");
        await page.QuickRecurringFrequencySelect.SelectOptionAsync(new Microsoft.Playwright.SelectOptionValue { Label = "Trimestriel" });
        await page.QuickRecurringToleranceSelect.SelectOptionAsync(new Microsoft.Playwright.SelectOptionValue { Label = "± 10%" });
        await page.QuickRecurringCategorySelect.SelectOptionAsync(categoryId.ToString());
        await page.QuickRecurringNotesInput.FillAsync("Résiliable en juin");
        await page.SubmitQuickRecurringAndWaitForResponseAsync();

        // Assert
        var expenses = await QueryDatabaseAsync(db => db.RecurringExpenses.IgnoreQueryFilters().Where(e => e.Name == "Abonnement salle E2E").ToListAsync());
        var expense = expenses.Should().ContainSingle().Subject;
        expense.Pattern.Should().Be("SALLE SPORT E2E");
        expense.ExpectedAmount.Should().Be(29.90m);
        expense.Frequency.Should().Be(RecurringFrequency.Quarterly);
        expense.AmountTolerancePercentage.Should().Be(0.10m);
        expense.TargetCategoryId.Should().Be(categoryId);
        expense.TargetBankAccountId.Should().Be(accountId);
        expense.Notes.Should().Be("Résiliable en juin");
    }

    [Fact]
    public async Task PeriodSelect_WhenAllDatesIsChosen_ShowsOlderOperations()
    {
        // Arrange
        var email = await RegisterAndSignInAsync();
        var accountId = await CreateAccountAndGetIdAsync();
        await SeedOperationsAsync(email, accountId, ("PERIODE RECENTE E2E", DateTime.Today), ("PERIODE ANCIENNE E2E", DateTime.Today.AddDays(-40)));
        var page = new AccountDetailsPage(Page);
        await page.NavigateAsync(BaseUrl, accountId);
        await Expect(page.TransactionsTable.GetByText("PERIODE RECENTE E2E")).ToBeVisibleAsync();
        await Expect(page.TransactionsTable.GetByText("PERIODE ANCIENNE E2E")).ToHaveCountAsync(0);

        // Act
        await page.ChoosePeriodAsync("Toutes les dates", "all");

        // Assert
        Page.Url.Should().Contain("Period=all");
        await Expect(page.TransactionsTable.GetByText("PERIODE ANCIENNE E2E")).ToBeVisibleAsync();
        await Expect(page.TransactionsTable.GetByText("PERIODE RECENTE E2E")).ToBeVisibleAsync();
    }

    [Fact]
    public async Task PeriodSelect_WhenTwoWeeksIsChosen_FillsDatesAndHidesOlderOperations()
    {
        // Arrange
        var email = await RegisterAndSignInAsync();
        var accountId = await CreateAccountAndGetIdAsync();
        await SeedOperationsAsync(email, accountId, ("QUINZAINE RECENTE E2E", DateTime.Today), ("QUINZAINE ANCIENNE E2E", DateTime.Today.AddDays(-40)));
        var page = new AccountDetailsPage(Page);
        await page.NavigateWithAllDatesAsync(BaseUrl, accountId);
        await Expect(page.TransactionsTable.GetByText("QUINZAINE ANCIENNE E2E")).ToBeVisibleAsync();

        // Act
        await page.ChoosePeriodAsync("2 dernières semaines", "two-weeks");

        // Assert
        var expectedStart = DateTime.Today.AddDays(-14).ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
        var expectedEnd = DateTime.Today.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
        Page.Url.Should().Contain("Period=two-weeks");
        Page.Url.Should().Contain($"StartDate={expectedStart}");
        Page.Url.Should().Contain($"EndDate={expectedEnd}");
        await Expect(page.StartDateInput).ToHaveValueAsync(expectedStart);
        await Expect(page.EndDateInput).ToHaveValueAsync(expectedEnd);
        await Expect(page.TransactionsTable.GetByText("QUINZAINE RECENTE E2E")).ToBeVisibleAsync();
        await Expect(page.TransactionsTable.GetByText("QUINZAINE ANCIENNE E2E")).ToHaveCountAsync(0);
    }

    [Fact]
    public async Task ChangePageSize_WhenSmallerSizeIsChosen_ReloadsWithThatPageSize()
    {
        // Arrange
        var email = await RegisterAndSignInAsync();
        var accountId = await CreateAccountAndGetIdAsync();
        await SeedDebitsOfTodayAsync(email, accountId, [.. Enumerable.Range(1, 26).Select(n => $"LIGNE PAGINATION {n:00} E2E")]);
        var page = new AccountDetailsPage(Page);
        await page.NavigateAsync(BaseUrl, accountId);
        await Expect(page.TransactionRows).ToHaveCountAsync(26);

        // Act
        await page.ChoosePageSizeAsync("25");

        // Assert
        Page.Url.Should().Contain("PageSize=25");
        Page.Url.Should().Contain("PageNumber=1");
        await Expect(page.PageSizeSelect).ToHaveValueAsync("25");
        await Expect(page.TransactionRows).ToHaveCountAsync(25);
    }

    [Fact]
    public async Task SetDisplayMode_WhenComfortIsChosen_KeepsComfortModeAfterReload()
    {
        // Arrange
        await RegisterAndSignInAsync();
        var accountId = await CreateAccountAndGetIdAsync();
        var page = new AccountDetailsPage(Page);
        await page.NavigateAsync(BaseUrl, accountId);
        await Expect(page.TransactionsTable).ToHaveClassAsync(TableMode("table-compact"));

        // Act
        await page.ComfortModeButton.ClickAsync();
        await Expect(page.TransactionsTable).ToHaveClassAsync(TableMode("table-comfort"));
        await Page.ReloadAsync();

        // Assert
        await Expect(page.TransactionsTable).ToHaveClassAsync(TableMode("table-comfort"));
        await Expect(page.TransactionsTable).Not.ToHaveClassAsync(TableMode("table-compact"));
    }

    [Fact]
    public async Task SetDisplayMode_WhenCompactIsChosenAfterComfort_KeepsCompactModeAfterReload()
    {
        // Arrange
        await RegisterAndSignInAsync();
        var accountId = await CreateAccountAndGetIdAsync();
        var page = new AccountDetailsPage(Page);
        await page.NavigateAsync(BaseUrl, accountId);
        await page.ComfortModeButton.ClickAsync();
        await Expect(page.TransactionsTable).ToHaveClassAsync(TableMode("table-comfort"));

        // Act
        await page.CompactModeButton.ClickAsync();
        await Expect(page.TransactionsTable).ToHaveClassAsync(TableMode("table-compact"));
        await Page.ReloadAsync();

        // Assert
        await Expect(page.TransactionsTable).ToHaveClassAsync(TableMode("table-compact"));
        await Expect(page.TransactionsTable).Not.ToHaveClassAsync(TableMode("table-comfort"));
    }

    [Fact]
    public async Task ToggleTxDetails_WhenToggleIsClicked_ShowsRawLabelAndReference()
    {
        // Arrange
        var (accountId, transactionId) = await SeedOperationWithDetailsAsync();
        var page = new AccountDetailsPage(Page);
        await page.NavigateAsync(BaseUrl, accountId);
        await Expect(page.DetailsPanel(transactionId)).ToBeHiddenAsync();

        // Act
        await page.DetailsToggle(transactionId).ClickAsync();

        // Assert
        await Expect(page.DetailsPanel(transactionId)).ToBeVisibleAsync();
        await Expect(page.DetailsPanel(transactionId)).ToContainTextAsync("PRLV SEPA DETAIL BRUT E2E 4521");
        await Expect(page.DetailsPanel(transactionId)).ToContainTextAsync("Ref: REF-E2E-77");
    }

    [Fact]
    public async Task ToggleTxDetails_WhenToggleIsClickedTwice_HidesDetailsAgain()
    {
        // Arrange
        var (accountId, transactionId) = await SeedOperationWithDetailsAsync();
        var page = new AccountDetailsPage(Page);
        await page.NavigateAsync(BaseUrl, accountId);
        await page.DetailsToggle(transactionId).ClickAsync();
        await Expect(page.DetailsPanel(transactionId)).ToBeVisibleAsync();

        // Act
        await page.DetailsToggle(transactionId).ClickAsync();

        // Assert
        await Expect(page.DetailsPanel(transactionId)).ToBeHiddenAsync();
    }

    private async Task<(Guid AccountId, Guid TransactionId)> SeedOperationWithDetailsAsync()
    {
        var email = await RegisterAndSignInAsync();
        var accountId = await CreateAccountAndGetIdAsync();
        var transactionId = Guid.NewGuid();
        await SeedForUserAsync(email, async (db, userId) =>
        {
            db.Transactions.Add(new Transaction
            {
                Id = transactionId,
                UserId = userId,
                BankAccountId = accountId,
                Label = "Prélèvement détail E2E",
                RawLabel = "PRLV SEPA DETAIL BRUT E2E 4521",
                Reference = "REF-E2E-77",
                Amount = 15m,
                Type = TransactionType.Debit,
                Date = DateTime.Today
            });
            await db.SaveChangesAsync();
        });
        return (accountId, transactionId);
    }

    private async Task<Guid[]> SeedCategoriesAsync(string email, params string[] names)
    {
        var ids = names.Select(_ => Guid.NewGuid()).ToArray();
        await SeedForUserAsync(email, async (db, userId) =>
        {
            for (var index = 0; index < names.Length; index++)
            {
                db.Categories.Add(new Category { Id = ids[index], UserId = userId, Name = names[index] });
            }

            await db.SaveChangesAsync();
        });
        return ids;
    }

    private async Task<Guid> SeedMerchantAsync(string email, string name)
    {
        var id = Guid.NewGuid();
        await SeedForUserAsync(email, async (db, userId) =>
        {
            db.Merchants.Add(new Merchant { Id = id, UserId = userId, Name = name, NormalizedName = name.ToLowerInvariant() });
            await db.SaveChangesAsync();
        });
        return id;
    }

    private Task SeedOperationsAsync(string email, Guid accountId, params (string Label, DateTime Date)[] operations) =>
        SeedForUserAsync(email, async (db, userId) =>
        {
            foreach (var (label, date) in operations)
            {
                db.Transactions.Add(new Transaction { Id = Guid.NewGuid(), UserId = userId, BankAccountId = accountId, Label = label, Amount = 20m, Type = TransactionType.Debit, Date = date });
            }

            await db.SaveChangesAsync();
        });

    private static Regex TableMode(string cssClass) => new($"(^|\\s){cssClass}(\\s|$)", RegexOptions.None, TimeSpan.FromSeconds(1));
}
