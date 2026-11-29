using AwesomeAssertions;
using Ledger.Features.Accounts.Entities;
using Ledger.Features.Categories.Entities;
using Ledger.Features.Recurring.Services;
using Ledger.Features.Reports.Entities;
using Ledger.Features.Reports.Services;
using Ledger.Infrastructure.Configuration;
using Ledger.Infrastructure.Data;
using Ledger.Tests.Fixtures;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Time.Testing;
using Moq;
using Xunit;

namespace Ledger.Tests.Reports;

public sealed class ReportServiceSavingsTests : IDisposable
{
    private const string TestUserId = "test-user-id";
    private readonly FakeTimeProvider _clock = new(new DateTimeOffset(2026, 10, 15, 12, 0, 0, TimeSpan.Zero));
    private readonly AppDbContext _context;
    private readonly SqliteConnection _connection;
    private readonly ReportService _reportService;
    private readonly Bank _bank = new() { UserId = TestUserId, Name = "Banque Test" };

    public ReportServiceSavingsTests()
    {
        (_context, _connection) = TestDbContextFactory.Create(TestUserId);

        var localizedService = new Mock<ILocalizedEntityService>();
        localizedService
            .Setup(s => s.GetTranslationsAsync(It.IsAny<string>(), It.IsAny<IEnumerable<Guid>>(), It.IsAny<string>(), It.IsAny<string>()))
            .ReturnsAsync(new Dictionary<Guid, string>());

        var localizer = new Mock<IStringLocalizer>();
        localizer.Setup(l => l[It.IsAny<string>()]).Returns((string key) => new LocalizedString(key, key));

        _reportService = new ReportService(
            _context,
            localizedService.Object,
            new RecurringExpenseService(_context, _clock),
            localizer.Object,
            _clock);

        _context.Banks.Add(_bank);
    }

    public void Dispose()
    {
        _context.Dispose();
        _connection.Dispose();
    }

    [Fact]
    public async Task ComputeWidgetDataAsync_WhenChartLineSavings_ReturnsRunningTotalOfMonthlyNetBalance()
    {
        // Arrange
        var checking = AddAccount("Compte courant", AccountType.Checking);
        AddTransaction(checking, new DateTime(2026, 5, 3, 0, 0, 0, DateTimeKind.Utc), 300m, TransactionType.Credit);
        AddTransaction(checking, new DateTime(2026, 5, 9, 0, 0, 0, DateTimeKind.Utc), 200m, TransactionType.Debit);
        AddTransaction(checking, new DateTime(2026, 7, 12, 0, 0, 0, DateTimeKind.Utc), 50m, TransactionType.Debit);
        AddTransaction(checking, new DateTime(2026, 8, 1, 0, 0, 0, DateTimeKind.Utc), 200m, TransactionType.Credit);
        AddTransaction(checking, new DateTime(2026, 10, 2, 0, 0, 0, DateTimeKind.Utc), 10m, TransactionType.Credit);
        await _context.SaveChangesAsync();

        // Act
        var result = await _reportService.ComputeWidgetDataAsync(Widget("ChartLineSavings", "{}"));

        // Assert
        result.Datasets.Should().ContainSingle();
        result.Datasets[0].Data.Should().Equal(100m, 100m, 50m, 250m, 250m, 260m);
    }

    [Fact]
    public async Task ComputeWidgetDataAsync_WhenKpiSavingsAccounts_SumsDebitsMinusCreditsOfSavingsMarkedCategoriesOnly()
    {
        // Arrange
        var checking = AddAccount("Compte courant", AccountType.Checking);
        var livret = AddAccount("Livret A", AccountType.LivretA);
        var salary = AddCategory("Salaire", isIncome: true);
        var groceries = AddCategory("Courses");
        var savingsTransfer = AddCategory("Virement épargne", isSavings: true);

        AddTransaction(checking, new DateTime(2026, 10, 1, 0, 0, 0, DateTimeKind.Utc), 2000m, TransactionType.Credit, salary);
        AddTransaction(checking, new DateTime(2026, 10, 2, 0, 0, 0, DateTimeKind.Utc), 500m, TransactionType.Debit, savingsTransfer);
        AddTransaction(checking, new DateTime(2026, 10, 3, 0, 0, 0, DateTimeKind.Utc), 80m, TransactionType.Debit, groceries);
        AddTransaction(checking, new DateTime(2026, 10, 8, 0, 0, 0, DateTimeKind.Utc), 100m, TransactionType.Credit, savingsTransfer);
        AddTransaction(livret, new DateTime(2026, 10, 2, 0, 0, 0, DateTimeKind.Utc), 500m, TransactionType.Credit);
        await _context.SaveChangesAsync();

        // Act
        var result = await _reportService.ComputeWidgetDataAsync(Widget("KpiSavingsAccounts", "{\"Period\":\"current_month\"}"));

        // Assert
        result.KpiValue.Should().Be(400m);
        result.KpiFormattedValue.Should().StartWith("+");
    }

    [Fact]
    public async Task ComputeWidgetDataAsync_WhenKpiSavingsAccountsIsFilteredOnAccounts_KeepsOnlySavingsOperationsOfSelectedAccounts()
    {
        // Arrange
        var checking = AddAccount("Compte courant", AccountType.Checking);
        var joint = AddAccount("Compte joint", AccountType.Checking);
        var savingsTransfer = AddCategory("Virement épargne", isSavings: true);
        AddTransaction(checking, new DateTime(2026, 10, 2, 0, 0, 0, DateTimeKind.Utc), 300m, TransactionType.Debit, savingsTransfer);
        AddTransaction(joint, new DateTime(2026, 10, 5, 0, 0, 0, DateTimeKind.Utc), 45m, TransactionType.Debit, savingsTransfer);
        await _context.SaveChangesAsync();

        // Act
        var result = await _reportService.ComputeWidgetDataAsync(
            Widget("KpiSavingsAccounts", $"{{\"Period\":\"current_month\",\"AccountIds\":[\"{checking.Id}\"]}}"));

        // Assert
        result.KpiValue.Should().Be(300m);
    }

    [Fact]
    public async Task ComputeWidgetDataAsync_WhenNoCategoryIsMarkedSavings_ReturnsZeroEvenWithSavingsAccountFlows()
    {
        // Arrange
        var livret = AddAccount("Livret A", AccountType.LivretA);
        AddTransaction(livret, new DateTime(2026, 10, 2, 0, 0, 0, DateTimeKind.Utc), 500m, TransactionType.Credit);
        await _context.SaveChangesAsync();

        // Act
        var result = await _reportService.ComputeWidgetDataAsync(Widget("KpiSavingsAccounts", "{\"Period\":\"current_month\"}"));

        // Assert
        result.KpiValue.Should().Be(0m);
    }

    private Category AddCategory(string name, bool isIncome = false, bool isSavings = false)
    {
        var category = new Category { UserId = TestUserId, Name = name, IsIncome = isIncome, IsSavings = isSavings };
        _context.Categories.Add(category);
        return category;
    }

    private BankAccount AddAccount(string name, AccountType type)
    {
        var account = new BankAccount { UserId = TestUserId, BankId = _bank.Id, Name = name, Type = type };
        _context.BankAccounts.Add(account);
        return account;
    }

    private void AddTransaction(BankAccount account, DateTime date, decimal amount, TransactionType type, Category? category = null)
    {
        _context.Transactions.Add(new Transaction
        {
            UserId = TestUserId,
            BankAccountId = account.Id,
            Date = date,
            Amount = amount,
            Type = type,
            CategoryId = category?.Id,
            Label = "Opération"
        });
    }

    private static ReportWidget Widget(string widgetType, string configJson) => new()
    {
        DashboardId = Guid.NewGuid(),
        Title = widgetType,
        WidgetType = widgetType,
        ConfigJson = configJson
    };
}
