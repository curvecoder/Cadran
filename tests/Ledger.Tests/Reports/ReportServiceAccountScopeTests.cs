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

public sealed class ReportServiceAccountScopeTests : IDisposable
{
    private const string TestUserId = "test-user-id";
    private readonly FakeTimeProvider _clock = new(new DateTimeOffset(2026, 10, 15, 12, 0, 0, TimeSpan.Zero));
    private readonly AppDbContext _context;
    private readonly SqliteConnection _connection;
    private readonly ReportService _reportService;
    private readonly Bank _bank = new() { UserId = TestUserId, Name = "Banque Test" };
    private readonly ReportDashboard _dashboard = new() { UserId = TestUserId, Name = "Budget" };

    public ReportServiceAccountScopeTests()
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
        _context.ReportDashboards.Add(_dashboard);
    }

    public void Dispose()
    {
        _context.Dispose();
        _connection.Dispose();
    }

    [Fact]
    public async Task GetDashboardAccountIdsAsync_WhenNoSelectionSaved_ReturnsActiveLiquidAccountsOnly()
    {
        // Arrange
        var checking = AddAccount("Compte courant", AccountType.Checking);
        AddAccount("Livret A", AccountType.LivretA);
        AddAccount("PEL", AccountType.Pel);
        var archived = AddAccount("Ancien compte", AccountType.Checking);
        archived.IsArchived = true;
        await _context.SaveChangesAsync();

        // Act
        var accountIds = await _reportService.GetDashboardAccountIdsAsync(_dashboard.Id);

        // Assert
        accountIds.Should().Equal(checking.Id);
    }

    [Fact]
    public async Task SaveDashboardAccountIdsAsync_WhenSelectionSaved_IsReturnedAsDashboardDefault()
    {
        // Arrange
        AddAccount("Compte courant", AccountType.Checking);
        var livret = AddAccount("Livret A", AccountType.LivretA);
        await _context.SaveChangesAsync();

        // Act
        var saved = await _reportService.SaveDashboardAccountIdsAsync(_dashboard.Id, [livret.Id]);
        var accountIds = await _reportService.GetDashboardAccountIdsAsync(_dashboard.Id);

        // Assert
        saved.Should().BeTrue();
        accountIds.Should().Equal(livret.Id);
    }

    [Fact]
    public async Task ComputeDashboardDataAsync_WhenNoSelectionSaved_ExcludesSavingsAccountsFromExpenses()
    {
        // Arrange
        var checking = AddAccount("Compte courant", AccountType.Checking);
        var pel = AddAccount("PEL", AccountType.Pel);
        AddTransaction(checking, new DateTime(2026, 10, 3, 0, 0, 0, DateTimeKind.Utc), 120m, TransactionType.Debit);
        AddTransaction(pel, new DateTime(2026, 10, 4, 0, 0, 0, DateTimeKind.Utc), 900m, TransactionType.Debit);
        AddWidget("KpiExpenses", "{\"Period\":\"current_month\"}");
        await _context.SaveChangesAsync();

        // Act
        var widgets = await _reportService.ComputeDashboardDataAsync(_dashboard.Id);

        // Assert
        widgets.Should().ContainSingle().Which.KpiValue.Should().Be(120m);
    }

    [Fact]
    public async Task ComputeDashboardDataAsync_WhenAccountsGiven_FiltersMonthlyBarChart()
    {
        // Arrange
        var checking = AddAccount("Compte courant", AccountType.Checking);
        var joint = AddAccount("Compte joint", AccountType.Checking);
        AddTransaction(checking, new DateTime(2026, 10, 3, 0, 0, 0, DateTimeKind.Utc), 120m, TransactionType.Debit);
        AddTransaction(joint, new DateTime(2026, 10, 4, 0, 0, 0, DateTimeKind.Utc), 80m, TransactionType.Debit);
        AddWidget("ChartBarMonthly", "{}");
        await _context.SaveChangesAsync();

        // Act
        var widgets = await _reportService.ComputeDashboardDataAsync(_dashboard.Id, [joint.Id]);

        // Assert
        var expenses = widgets.Should().ContainSingle().Which.Datasets.Single(d => string.Equals(d.Label, "Reports.Expenses", StringComparison.Ordinal));
        expenses.Data.Should().Equal(0m, 0m, 0m, 0m, 0m, 80m);
    }

    [Fact]
    public async Task ComputeDashboardDataAsync_WhenSelectionSaved_FiltersCumulativeLineChart()
    {
        // Arrange
        var checking = AddAccount("Compte courant", AccountType.Checking);
        var livret = AddAccount("Livret A", AccountType.LivretA);
        AddTransaction(checking, new DateTime(2026, 9, 3, 0, 0, 0, DateTimeKind.Utc), 1000m, TransactionType.Credit);
        AddTransaction(livret, new DateTime(2026, 9, 4, 0, 0, 0, DateTimeKind.Utc), 300m, TransactionType.Credit);
        AddWidget("ChartLineSavings", "{}");
        await _context.SaveChangesAsync();
        await _reportService.SaveDashboardAccountIdsAsync(_dashboard.Id, [livret.Id]);

        // Act
        var widgets = await _reportService.ComputeDashboardDataAsync(_dashboard.Id);

        // Assert
        widgets.Should().ContainSingle().Which.Datasets[0].Data.Should().Equal(0m, 0m, 0m, 0m, 300m, 300m);
    }

    [Fact]
    public async Task ComputeDashboardDataAsync_WhenWidgetHasOwnAccounts_WidgetSelectionTakesPriority()
    {
        // Arrange
        var checking = AddAccount("Compte courant", AccountType.Checking);
        var joint = AddAccount("Compte joint", AccountType.Checking);
        AddTransaction(checking, new DateTime(2026, 10, 3, 0, 0, 0, DateTimeKind.Utc), 120m, TransactionType.Debit);
        AddTransaction(joint, new DateTime(2026, 10, 4, 0, 0, 0, DateTimeKind.Utc), 80m, TransactionType.Debit);
        AddWidget("KpiExpenses", $"{{\"Period\":\"current_month\",\"AccountIds\":[\"{joint.Id}\"]}}");
        await _context.SaveChangesAsync();

        // Act
        var widgets = await _reportService.ComputeDashboardDataAsync(_dashboard.Id, [checking.Id]);

        // Assert
        widgets.Should().ContainSingle().Which.KpiValue.Should().Be(80m);
    }

    [Fact]
    public async Task ComputeDashboardDataAsync_WhenKpiSavingsAccountsWithoutOwnAccounts_IgnoresDashboardSelection()
    {
        // Arrange
        var checking = AddAccount("Compte courant", AccountType.Checking);
        var joint = AddAccount("Compte joint", AccountType.Checking);
        var savings = new Category { UserId = TestUserId, Name = "Virement livret", IsSavings = true };
        _context.Categories.Add(savings);
        AddTransaction(checking, new DateTime(2026, 10, 2, 0, 0, 0, DateTimeKind.Utc), 300m, TransactionType.Debit, savings.Id);
        AddTransaction(joint, new DateTime(2026, 10, 3, 0, 0, 0, DateTimeKind.Utc), 200m, TransactionType.Debit, savings.Id);
        AddWidget("KpiSavingsAccounts", "{\"Period\":\"current_month\"}");
        await _context.SaveChangesAsync();

        // Act
        var widgets = await _reportService.ComputeDashboardDataAsync(_dashboard.Id, [checking.Id]);

        // Assert
        widgets.Should().ContainSingle().Which.KpiValue.Should().Be(500m);
    }

    private BankAccount AddAccount(string name, AccountType type)
    {
        var account = new BankAccount { UserId = TestUserId, BankId = _bank.Id, Name = name, Type = type };
        _context.BankAccounts.Add(account);
        return account;
    }

    private void AddTransaction(BankAccount account, DateTime date, decimal amount, TransactionType type, Guid? categoryId = null)
    {
        _context.Transactions.Add(new Transaction
        {
            UserId = TestUserId,
            BankAccountId = account.Id,
            Date = date,
            Amount = amount,
            Type = type,
            Label = "Opération",
            CategoryId = categoryId
        });
    }

    private void AddWidget(string widgetType, string configJson)
    {
        _context.ReportWidgets.Add(new ReportWidget
        {
            DashboardId = _dashboard.Id,
            Title = widgetType,
            WidgetType = widgetType,
            ConfigJson = configJson
        });
    }
}
