using AwesomeAssertions;
using Ledger.Features.Accounts.Entities;
using Ledger.Features.Accounts.Pages;
using Ledger.Features.Accounts.Services;
using Ledger.Features.Categories.Entities;
using Ledger.Features.Merchants.Services;
using Ledger.Features.Recurring.Entities;
using Ledger.Features.Recurring.Services;
using Ledger.Features.RulesEngine.Entities;
using Ledger.Features.RulesEngine.Services;
using Ledger.Features.Settings.Services;
using Ledger.Infrastructure.Configuration;
using Ledger.Infrastructure.Data;
using Ledger.Tests.Fixtures;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Routing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace Ledger.Tests.Accounts;

public sealed class TransactionQuickEditHandlersTests : IDisposable
{
    private readonly AppDbContext _context;
    private readonly SqliteConnection _connection;
    private readonly RulesEngineService _rulesEngine;
    private readonly RecurringExpenseService _recurringService;
    private readonly Mock<IMerchantService> _merchantService = new();
    private readonly Guid _accountId = Guid.NewGuid();
    private readonly Guid _groceriesId = Guid.NewGuid();
    private readonly Guid _shoppingId = Guid.NewGuid();
    private readonly Guid _transactionId = Guid.NewGuid();

    public TransactionQuickEditHandlersTests()
    {
        (_context, _connection) = TestDbContextFactory.Create();
        _rulesEngine = new RulesEngineService(_context, new ConfigurationBuilder().Build(), NullLogger<RulesEngineService>.Instance);
        _recurringService = new RecurringExpenseService(_context, TimeProvider.System);

        var bank = new Bank { Id = Guid.NewGuid(), UserId = "test-user-id", Name = "Banque" };
        _context.Banks.Add(bank);
        _context.BankAccounts.Add(new BankAccount { Id = _accountId, UserId = "test-user-id", BankId = bank.Id, Name = "Courant" });
        _context.Categories.AddRange(
            new Category { Id = _groceriesId, UserId = "test-user-id", Name = "Courses" },
            new Category { Id = _shoppingId, UserId = "test-user-id", Name = "Achats" });
        _context.Transactions.Add(new Transaction
        {
            Id = _transactionId,
            UserId = "test-user-id",
            BankAccountId = _accountId,
            Label = "CB CARREFOUR MARKET",
            Amount = 42m,
            Type = TransactionType.Debit,
            Date = new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Unspecified)
        });
        _context.SaveChanges();
    }

    public void Dispose()
    {
        _context.Dispose();
        _connection.Dispose();
    }

    private TransactionsModel CreateModel()
    {
        var httpContext = new DefaultHttpContext();
        return new TransactionsModel(
            _context,
            Mock.Of<ITransactionStatusService>(),
            Mock.Of<IUiSettingsService>(),
            _rulesEngine,
            _merchantService.Object,
            _recurringService,
            Mock.Of<ILocalizedEntityService>(),
            TimeProvider.System, AppLocales.Localizer)
        {
            PageContext = new PageContext(new ActionContext(httpContext, new RouteData(), new PageActionDescriptor(), new ModelStateDictionary()))
        };
    }

    private CategorizationRule AddRule()
    {
        var rule = new CategorizationRule
        {
            Id = Guid.NewGuid(),
            UserId = "test-user-id",
            Name = "Carrefour",
            Pattern = "(?i)CARREFOUR",
            TargetCategoryId = _groceriesId,
            Priority = 10,
            IsActive = true
        };
        _context.CategorizationRules.Add(rule);
        _context.SaveChanges();
        return rule;
    }

    [Fact]
    public async Task OnGetMatchingRulesAsync_WhenRuleMatchesTransaction_ReturnsRuleWithKeyword()
    {
        var rule = AddRule();

        var result = await CreateModel().OnGetMatchingRulesAsync(_transactionId);

        var rules = result.Should().BeOfType<JsonResult>().Which.Value.Should().BeAssignableTo<IReadOnlyList<MatchingRuleView>>().Subject;
        rules.Should().ContainSingle().Which.Should().Match<MatchingRuleView>(r => r.Id == rule.Id && r.Keyword == "CARREFOUR");
    }

    [Fact]
    public async Task OnPostUpdateRuleFromTransactionAsync_WhenRuleExists_SavesChangesAndAppliesThem()
    {
        var rule = AddRule();
        var dto = new TransactionOperationsPageModelBase.QuickRuleDto
        {
            RuleId = rule.Id,
            Name = "Carrefour Market",
            Pattern = "(?i)CARREFOUR MARKET",
            TargetCategoryId = _shoppingId,
            Priority = 4,
            ApplyImmediately = true,
            OverwriteExisting = true
        };

        var result = await CreateModel().OnPostUpdateRuleFromTransactionAsync(dto);

        result.Should().BeOfType<JsonResult>();
        var saved = await _context.CategorizationRules.AsNoTracking().SingleAsync(r => r.Id == rule.Id);
        saved.Name.Should().Be("Carrefour Market");
        saved.TargetCategoryId.Should().Be(_shoppingId);
        saved.Priority.Should().Be(4);
        (await _context.Transactions.AsNoTracking().SingleAsync()).CategoryId.Should().Be(_shoppingId);
        (await _context.CategorizationRules.CountAsync()).Should().Be(1);
    }

    [Fact]
    public async Task OnPostUpdateRuleFromTransactionAsync_WhenRuleIsUnknown_ReturnsNotFound()
    {
        var dto = new TransactionOperationsPageModelBase.QuickRuleDto
        {
            RuleId = Guid.NewGuid(),
            Name = "Carrefour",
            Pattern = "(?i)CARREFOUR",
            TargetCategoryId = _groceriesId
        };

        var result = await CreateModel().OnPostUpdateRuleFromTransactionAsync(dto);

        result.Should().BeOfType<NotFoundObjectResult>();
    }

    [Fact]
    public async Task OnPostUpdateRuleFromTransactionAsync_WhenRuleIsUnknownAndNewMerchantIsNamed_CreatesNoMerchant()
    {
        var dto = new TransactionOperationsPageModelBase.QuickRuleDto
        {
            RuleId = Guid.NewGuid(),
            Name = "Carrefour",
            Pattern = "(?i)CARREFOUR",
            TargetCategoryId = _groceriesId,
            NewMerchantName = "Carrefour Market"
        };

        var result = await CreateModel().OnPostUpdateRuleFromTransactionAsync(dto);

        result.Should().BeOfType<NotFoundObjectResult>();
        _merchantService.Verify(
            m => m.GetOrCreateByNameAsync(It.IsAny<string>(), It.IsAny<Guid?>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task OnPostUpdateRuleFromTransactionAsync_WhenPatternIsInvalidRegex_ReturnsBadRequest()
    {
        var rule = AddRule();
        var dto = new TransactionOperationsPageModelBase.QuickRuleDto
        {
            RuleId = rule.Id,
            Name = "Carrefour",
            Pattern = "(CARREFOUR",
            TargetCategoryId = _groceriesId
        };

        var result = await CreateModel().OnPostUpdateRuleFromTransactionAsync(dto);

        result.Should().BeOfType<BadRequestObjectResult>();
        (await _context.CategorizationRules.AsNoTracking().SingleAsync()).Pattern.Should().Be("(?i)CARREFOUR");
    }

    [Fact]
    public async Task OnPostUpdateRecurringFromTransactionAsync_WhenExpenseExists_SavesChangesWithoutCreatingAnother()
    {
        var expense = new RecurringExpense
        {
            Id = Guid.NewGuid(),
            UserId = "test-user-id",
            Name = "Carrefour",
            Pattern = "CARREFOUR",
            ExpectedAmount = 40m
        };
        _context.RecurringExpenses.Add(expense);
        await _context.SaveChangesAsync();
        var dto = new TransactionOperationsPageModelBase.CreateRecurringDto
        {
            ExpenseId = expense.Id,
            Name = "Courses hebdo",
            Pattern = "CARREFOUR MARKET",
            ExpectedAmount = 42m,
            ExpectedDayOfMonth = 1,
            Frequency = RecurringFrequency.Monthly,
            AmountTolerancePercentage = 0.1m,
            TargetCategoryId = _groceriesId,
            TargetBankAccountId = _accountId,
            Notes = "Drive"
        };

        var result = await CreateModel().OnPostUpdateRecurringFromTransactionAsync(dto);

        result.Should().BeOfType<JsonResult>();
        var saved = await _context.RecurringExpenses.AsNoTracking().SingleAsync();
        saved.Name.Should().Be("Courses hebdo");
        saved.Pattern.Should().Be("CARREFOUR MARKET");
        saved.ExpectedAmount.Should().Be(42m);
        saved.AmountTolerancePercentage.Should().Be(0.1m);
        saved.TargetCategoryId.Should().Be(_groceriesId);
        saved.Notes.Should().Be("Drive");
        saved.IsActive.Should().BeTrue();
    }

    [Fact]
    public async Task OnPostUpdateRecurringFromTransactionAsync_WhenExpenseIsUnknown_ReturnsNotFound()
    {
        var dto = new TransactionOperationsPageModelBase.CreateRecurringDto
        {
            ExpenseId = Guid.NewGuid(),
            Name = "Courses",
            Pattern = "CARREFOUR",
            ExpectedAmount = 42m
        };

        var result = await CreateModel().OnPostUpdateRecurringFromTransactionAsync(dto);

        result.Should().BeOfType<NotFoundObjectResult>();
    }

    [Theory]
    [InlineData("(?i)CARREFOUR", "Rule not found.")]
    [InlineData("(CARREFOUR", "The rule pattern is invalid.")]
    public async Task OnPostUpdateRuleFromTransactionAsync_WhenInterfaceIsInEnglish_ExplainsRefusalInEnglish(string pattern, string expectedMessage)
    {
        // Arrange
        var dto = new TransactionOperationsPageModelBase.QuickRuleDto
        {
            RuleId = Guid.NewGuid(),
            Name = "Carrefour",
            Pattern = pattern,
            TargetCategoryId = _groceriesId
        };
        using var culture = new UiCultureScope("en");

        // Act
        var result = await CreateModel().OnPostUpdateRuleFromTransactionAsync(dto);

        // Assert
        result.Should().BeAssignableTo<ObjectResult>().Which.Value.Should().Be(expectedMessage);
    }

    [Fact]
    public async Task OnPostUpdateRecurringFromTransactionAsync_WhenInterfaceIsInEnglishAndExpenseIsUnknown_ExplainsRefusalInEnglish()
    {
        // Arrange
        var dto = new TransactionOperationsPageModelBase.CreateRecurringDto
        {
            ExpenseId = Guid.NewGuid(),
            Name = "Courses",
            Pattern = "CARREFOUR",
            ExpectedAmount = 42m
        };
        using var culture = new UiCultureScope("en");

        // Act
        var result = await CreateModel().OnPostUpdateRecurringFromTransactionAsync(dto);

        // Assert
        result.Should().BeOfType<NotFoundObjectResult>().Which.Value.Should().Be("Recurring expense not found.");
    }

    [Fact]
    public async Task OnGetMatchingRecurringAsync_WhenExpenseMatchesTransaction_ReturnsIt()
    {
        var expense = new RecurringExpense
        {
            Id = Guid.NewGuid(),
            UserId = "test-user-id",
            Name = "Carrefour",
            Pattern = "CARREFOUR",
            ExpectedAmount = 42m
        };
        _context.RecurringExpenses.Add(expense);
        await _context.SaveChangesAsync();

        var result = await CreateModel().OnGetMatchingRecurringAsync(_transactionId);

        var expenses = result.Should().BeOfType<JsonResult>().Which.Value.Should().BeAssignableTo<IReadOnlyList<MatchingRecurringExpenseView>>().Subject;
        expenses.Should().ContainSingle().Which.Id.Should().Be(expense.Id);
    }
}
