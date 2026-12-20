using AwesomeAssertions;
using Ledger.Features.Accounts.Entities;
using Ledger.Features.Accounts.Pages;
using Ledger.Features.Accounts.Services;
using Ledger.Features.Categories.Entities;
using Ledger.Features.Merchants.Services;
using Ledger.Features.Recurring.Services;
using Ledger.Features.RulesEngine.Services;
using Ledger.Features.Settings.Services;
using Ledger.Infrastructure.Configuration;
using Ledger.Infrastructure.Data;
using Ledger.Tests.Fixtures;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Metadata;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Routing;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using Moq;
using Xunit;

namespace Ledger.Tests.Accounts;

/// <summary>
/// Garde-fous de performance : le solde et la liste d'un compte ne doivent pas charger toutes ses opérations comme entités.
/// </summary>
public sealed class TransactionLoadBudgetTests : IDisposable
{
    private const int TransactionCount = 40;
    private const int PageSize = 10;
    private readonly FakeTimeProvider _clock = new(new DateTimeOffset(2026, 6, 15, 12, 0, 0, TimeSpan.Zero));
    private readonly MaterializationCounter<Transaction> _counter = new();
    private readonly AppDbContext _context;
    private readonly SqliteConnection _connection;
    private readonly Mock<ILocalizedEntityService> _localized = new();
    private readonly Guid _accountId = Guid.NewGuid();
    private readonly Guid _salaryCategoryId = Guid.NewGuid();

    public TransactionLoadBudgetTests()
    {
        (_context, _connection) = TestDbContextFactory.Create(interceptor: _counter);
        _localized
            .Setup(l => l.GetTranslationsAsync(It.IsAny<string>(), It.IsAny<IEnumerable<Guid>>(), It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, string>());

        var bank = new Bank { UserId = "test-user-id", Name = "LCL" };
        _context.Banks.Add(bank);
        _context.BankAccounts.Add(new BankAccount { Id = _accountId, UserId = "test-user-id", BankId = bank.Id, Name = "Compte", Type = AccountType.Checking, InitialBalance = 100m });
        _context.Categories.Add(new Category { Id = _salaryCategoryId, UserId = "test-user-id", Name = "Salaire", IsSalary = true });

        // Une opération par jour en remontant depuis le 14/06/2026 ; une sur quatre est un crédit de salaire, la dernière est en attente.
        for (var i = 0; i < TransactionCount; i++)
        {
            var isCredit = i % 4 == 0;
            _context.Transactions.Add(new Transaction
            {
                UserId = "test-user-id",
                BankAccountId = _accountId,
                Date = new DateTime(2026, 6, 14, 0, 0, 0, DateTimeKind.Unspecified).AddDays(-i),
                Amount = 10m + i,
                Type = isCredit ? TransactionType.Credit : TransactionType.Debit,
                CategoryId = isCredit ? _salaryCategoryId : null,
                Status = i == 0 ? TransactionStatus.Pending : TransactionStatus.Cleared,
                Label = $"Opération {i:D2}"
            });
        }

        _context.SaveChanges();
        _context.ChangeTracker.Clear();
        _counter.Reset();
    }

    public void Dispose()
    {
        _context.Dispose();
        _connection.Dispose();
    }

    // Crédits : i = 0, 4, ..., 36 → 10 opérations, somme 10×10 + (0+4+...+36) = 280 ; débits : les 30 autres, somme 30×10 + (780 − 180) = 900.
    private const decimal ExpectedCredits = 280m;
    private const decimal ExpectedDebits = 900m;

    [Fact]
    public async Task GetAccountBalanceAsync_WhenAccountHasManyTransactions_ComputesBalancesWithoutLoadingTransactionEntities()
    {
        // Arrange
        var service = new AccountBalanceService(_context, _localized.Object);

        // Act
        var summary = await service.GetAccountBalanceAsync(_accountId);

        // Assert
        summary.CurrentBalance.Should().Be(100m + ExpectedCredits - ExpectedDebits);
        summary.ClearedBalance.Should().Be(100m + ExpectedCredits - 10m - ExpectedDebits);
        _counter.Count.Should().Be(0);
    }

    [Fact]
    public async Task GetDashboardSummaryAsync_WhenAccountHasManyTransactions_ComputesBalancesWithoutLoadingTransactionEntities()
    {
        // Arrange
        var service = new AccountBalanceService(_context, _localized.Object);

        // Act
        var dashboard = await service.GetDashboardSummaryAsync();

        // Assert
        dashboard.Accounts.Should().ContainSingle().Which.CurrentBalance.Should().Be(100m + ExpectedCredits - ExpectedDebits);
        _counter.Count.Should().Be(0);
    }

    [Fact]
    public async Task CalculateBalanceAtDateAsync_WhenAccountHasManyTransactions_DoesNotLoadTransactionEntities()
    {
        // Arrange
        var service = new AccountBalanceService(_context, _localized.Object);

        // Act — arrêt au 11/06 : les opérations i = 0 (crédit 10), 1 (débit 11) et 2 (débit 12) sont postérieures et exclues.
        var balance = await service.CalculateBalanceAtDateAsync(_accountId, new DateTime(2026, 6, 11, 0, 0, 0, DateTimeKind.Unspecified));

        // Assert
        balance.Should().Be(100m + (ExpectedCredits - 10m) - (ExpectedDebits - 11m - 12m));
        _counter.Count.Should().Be(0);
    }

    [Fact]
    public async Task DetailsOnGetAsync_WhenPeriodHoldsMoreTransactionsThanOnePage_LoadsOnlyThatPageAndKeepsTotals()
    {
        // Arrange
        var model = CreateDetailsModel();
        model.Period = "all";
        model.PageSize = PageSize;
        model.PageNumber = 2;

        // Act
        await model.OnGetAsync(_accountId);

        // Assert
        model.TotalFilteredCount.Should().Be(TransactionCount);
        model.TotalFilteredCredits.Should().Be(ExpectedCredits);
        model.TotalFilteredDebits.Should().Be(ExpectedDebits);
        model.TotalFilteredSalaryCredits.Should().Be(ExpectedCredits);
        model.Transactions.Select(t => t.Label).Should().Equal(Enumerable.Range(PageSize, PageSize).Select(i => $"Opération {i:D2}"));
        _counter.Count.Should().Be(PageSize);
    }

    [Fact]
    public async Task CalculateBalanceAtDateAsync_WhenTransactionIsLateOnTargetDay_IncludesIt()
    {
        // Arrange
        _context.Transactions.Add(new Transaction
        {
            UserId = "test-user-id",
            BankAccountId = _accountId,
            Date = new DateTime(2026, 6, 11, 23, 30, 0, DateTimeKind.Unspecified),
            Amount = 5m,
            Type = TransactionType.Debit,
            Label = "Fin de journée"
        });
        await _context.SaveChangesAsync();
        var service = new AccountBalanceService(_context, _localized.Object);

        // Act
        var balance = await service.CalculateBalanceAtDateAsync(_accountId, new DateTime(2026, 6, 11, 0, 0, 0, DateTimeKind.Unspecified));

        // Assert
        balance.Should().Be(100m + (ExpectedCredits - 10m) - (ExpectedDebits - 11m - 12m) - 5m);
    }

    [Fact]
    public async Task OnGetCategoryTreeAsync_WhenCalled_ReturnsTreePartialWithoutLoadingTransactions()
    {
        // Arrange
        var model = CreateDetailsModel();

        // Act
        var result = await model.OnGetCategoryTreeAsync();

        // Assert
        var partial = result.Should().BeOfType<PartialViewResult>().Subject;
        partial.ViewName.Should().Be("_CategoryTreeNodes");
        model.ParentCategories.Select(c => c.Name).Should().Equal("Salaire");
        _counter.Count.Should().Be(0);
    }

    private DetailsModel CreateDetailsModel()
    {
        var balance = new Mock<IAccountBalanceService>();
        balance.Setup(b => b.GetAccountBalanceAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AccountBalanceSummaryDto(_accountId, "Compte", "LCL", AccountType.Checking, 0m, 0m, 0m, "EUR"));
        var status = new Mock<ITransactionStatusService>();
        status.Setup(s => s.GetAllStatusesAsync(It.IsAny<CancellationToken>())).ReturnsAsync([]);
        var merchants = new Mock<IMerchantService>();
        merchants.Setup(m => m.GetAllMerchantsAsync(It.IsAny<CancellationToken>())).ReturnsAsync([]);
        var rules = new Mock<IRulesEngineService>();
        rules.Setup(r => r.GetMatchesForTransactionsAsync(It.IsAny<IEnumerable<Transaction>>(), It.IsAny<CancellationToken>())).ReturnsAsync([]);
        var recurring = new Mock<IRecurringExpenseService>();
        recurring.Setup(r => r.GetMatchesForTransactionsAsync(It.IsAny<IEnumerable<Transaction>>(), It.IsAny<CancellationToken>())).ReturnsAsync([]);

        var httpContext = new DefaultHttpContext
        {
            RequestServices = new ServiceCollection()
                .AddSingleton<IModelMetadataProvider, EmptyModelMetadataProvider>()
                .BuildServiceProvider()
        };
        var actionContext = new ActionContext(httpContext, new RouteData(), new PageActionDescriptor(), new ModelStateDictionary());
        return new DetailsModel(_context, balance.Object, rules.Object, status.Object, Mock.Of<IUiSettingsService>(), recurring.Object, _localized.Object, merchants.Object, _clock, AppLocales.Localizer)
        {
            PageContext = new PageContext(actionContext)
            {
                ViewData = new Microsoft.AspNetCore.Mvc.ViewFeatures.ViewDataDictionary(new EmptyModelMetadataProvider(), new ModelStateDictionary())
            },
            TempData = new Microsoft.AspNetCore.Mvc.ViewFeatures.TempDataDictionary(httpContext, Mock.Of<Microsoft.AspNetCore.Mvc.ViewFeatures.ITempDataProvider>())
        };
    }
}
