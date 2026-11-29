using AwesomeAssertions;
using Ledger.Features.Accounts.Entities;
using Ledger.Features.Categories.Entities;
using Ledger.Features.Reports.Models;
using Ledger.Features.Reports.Services;
using Microsoft.Extensions.Localization;
using Moq;
using Xunit;

namespace Ledger.Tests.Reports;

public class PivotAggregationCalculatorTests
{
    private readonly PivotAggregationCalculator _calculator;

    public PivotAggregationCalculatorTests()
    {
        var mockLocalizer = new Mock<IStringLocalizer>();
        mockLocalizer.Setup(l => l[It.IsAny<string>()])
            .Returns((string key) => new LocalizedString(key, key));

        _calculator = new PivotAggregationCalculator(mockLocalizer.Object);
    }

    [Fact]
    public void BuildColumnHeaders_WhenMonthDimension_ReturnsOrderedMonthlyHeaders()
    {
        // Arrange
        var start = new DateTime(2026, 1, 15, 0, 0, 0, DateTimeKind.Utc);
        var end = new DateTime(2026, 3, 10, 0, 0, 0, DateTimeKind.Utc);

        // Act
        var columns = _calculator.BuildColumnHeaders(start, end, PivotColumnDimension.Month);

        // Assert
        columns.Should().HaveCount(3);
        columns[0].Key.Should().Be("2026-01");
        columns[1].Key.Should().Be("2026-02");
        columns[2].Key.Should().Be("2026-03");
    }

    [Fact]
    public void BuildColumnHeaders_WhenQuarterDimension_ReturnsQuarterlyHeaders()
    {
        // Arrange
        var start = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var end = new DateTime(2026, 6, 30, 0, 0, 0, DateTimeKind.Utc);

        // Act
        var columns = _calculator.BuildColumnHeaders(start, end, PivotColumnDimension.Quarter);

        // Assert
        columns.Should().HaveCount(2);
        columns[0].Key.Should().Be("2026-Q1");
        columns[1].Key.Should().Be("2026-Q2");
    }

    [Fact]
    public void BuildColumnHeaders_WhenYearDimension_ReturnsYearlyHeaders()
    {
        // Arrange
        var start = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var end = new DateTime(2026, 12, 31, 0, 0, 0, DateTimeKind.Utc);

        // Act
        var columns = _calculator.BuildColumnHeaders(start, end, PivotColumnDimension.Year);

        // Assert
        columns.Should().HaveCount(3);
        columns[0].Key.Should().Be("2024");
        columns[1].Key.Should().Be("2025");
        columns[2].Key.Should().Be("2026");
    }

    [Fact]
    public void GetColumnKeyForDate_WhenGivenDate_ReturnsFormattedKeyForDimension()
    {
        // Arrange
        var date = new DateTime(2026, 4, 15, 0, 0, 0, DateTimeKind.Utc);

        // Act & Assert
        _calculator.GetColumnKeyForDate(date, PivotColumnDimension.Month).Should().Be("2026-04");
        _calculator.GetColumnKeyForDate(date, PivotColumnDimension.Quarter).Should().Be("2026-Q2");
        _calculator.GetColumnKeyForDate(date, PivotColumnDimension.Year).Should().Be("2026");
    }

    [Fact]
    public void CalculateTotalsAndPercentages_WhenOnlyExpenseRows_ReturnsNegativeBalanceAndPercentOfExpenses()
    {
        // Arrange
        var row1 = CategoryRow("row-1", isIncome: false, 60m, 40m);
        var row2 = CategoryRow("row-2", isIncome: false, 140m, 160m);
        var result = CategoryResult(row1, row2);

        // Act
        _calculator.CalculateTotalsAndPercentages(result);

        // Assert
        result.IncomeTotal.Should().Be(0m);
        result.ExpenseTotal.Should().Be(400m);
        result.GrandTotal.Should().Be(-400m);
        result.ColumnTotals["2026-01"].Should().Be(-200m);
        result.ColumnTotals["2026-02"].Should().Be(-200m);
        row1.PercentOfGrandTotal.Should().Be(25.0m);
        row2.PercentOfGrandTotal.Should().Be(75.0m);
    }

    [Fact]
    public void CalculateTotalsAndPercentages_WhenCategoryRowsMixIncomeAndExpenses_ReturnsSignedBalanceAndPercentPerDirection()
    {
        // Arrange
        var salary = CategoryRow("salary", isIncome: true, 2000m, 2000m);
        var rent = CategoryRow("rent", isIncome: false, 800m, 800m);
        var groceries = CategoryRow("groceries", isIncome: false, 150m, 250m);
        var supermarket = CategoryRow("supermarket", isIncome: false, 100m, 200m);
        groceries.SubRows.Add(supermarket);
        var result = CategoryResult(salary, rent, groceries);

        // Act
        _calculator.CalculateTotalsAndPercentages(result);

        // Assert
        result.IncomeTotal.Should().Be(4000m);
        result.ExpenseTotal.Should().Be(2000m);
        result.GrandTotal.Should().Be(2000m);
        result.IncomeColumnTotals["2026-01"].Should().Be(2000m);
        result.ExpenseColumnTotals["2026-01"].Should().Be(950m);
        result.ExpenseColumnTotals["2026-02"].Should().Be(1050m);
        result.ColumnTotals["2026-01"].Should().Be(1050m);
        result.ColumnTotals["2026-02"].Should().Be(950m);
        salary.PercentOfGrandTotal.Should().Be(100.0m);
        rent.PercentOfGrandTotal.Should().Be(80.0m);
        groceries.PercentOfGrandTotal.Should().Be(20.0m);
        supermarket.PercentOfGrandTotal.Should().Be(15.0m);
    }

    [Fact]
    public void CalculateTotalsAndPercentages_WhenAccountRowsCarryGrossFlows_SplitsCreditsAndDebits()
    {
        // Arrange
        var current = FlatRow("current", credits: (2000m, 1000m), debits: (1500m, 1000m));
        var savings = FlatRow("savings", credits: (1500m, 0m), debits: (0m, 0m));
        var card = FlatRow("card", credits: (0m, 0m), debits: (100m, 100m));
        var result = new PivotResultDto
        {
            Query = new PivotQueryDto { RowDimension = PivotRowDimension.Account, FlowFilter = PivotFlowFilter.All, MetricType = PivotMetricType.Sum },
            Columns = [January2026, February2026],
            Rows = [current, savings, card]
        };

        // Act
        _calculator.CalculateTotalsAndPercentages(result);

        // Assert
        result.IncomeTotal.Should().Be(4500m);
        result.ExpenseTotal.Should().Be(2700m);
        result.GrandTotal.Should().Be(1800m);
        result.IncomeColumnTotals["2026-01"].Should().Be(3500m);
        result.ExpenseColumnTotals["2026-01"].Should().Be(1600m);
        result.ColumnTotals["2026-01"].Should().Be(1900m);
        result.ColumnTotals["2026-02"].Should().Be(-100m);
        current.PercentOfGrandTotal.Should().Be(25.0m);
        savings.PercentOfGrandTotal.Should().Be(75.0m);
        card.PercentOfGrandTotal.Should().Be(100.0m);
    }

    [Fact]
    public void CalculateTotalsAndPercentages_WhenMetricIsCount_SumsCountsWithoutSplittingDirections()
    {
        // Arrange
        var salary = CategoryRow("salary", isIncome: true, 1m, 1m);
        var rent = CategoryRow("rent", isIncome: false, 1m, 1m);
        var result = CategoryResult(salary, rent);
        result.Query.MetricType = PivotMetricType.Count;

        // Act
        _calculator.CalculateTotalsAndPercentages(result);

        // Assert
        result.GrandTotal.Should().Be(4m);
        result.ColumnTotals["2026-01"].Should().Be(2m);
        result.IncomeTotal.Should().Be(0m);
        result.ExpenseTotal.Should().Be(0m);
        salary.PercentOfGrandTotal.Should().Be(100.0m);
        rent.PercentOfGrandTotal.Should().Be(100.0m);
    }

    [Fact]
    public void AggregateRows_WhenAccountDimension_TracksGrossCreditsAndDebitsPerColumn()
    {
        // Arrange
        var account = new BankAccount { UserId = "u", Name = "Courant" };
        var columns = _calculator.BuildColumnHeaders(January, new DateTime(2026, 2, 1, 0, 0, 0, DateTimeKind.Utc), PivotColumnDimension.Month);
        var query = new PivotQueryDto { RowDimension = PivotRowDimension.Account, FlowFilter = PivotFlowFilter.All, MetricType = PivotMetricType.Sum };
        var transactions = new[]
        {
            AccountTx(account.Id, 2000m, TransactionType.Credit),
            AccountTx(account.Id, 800m, TransactionType.Debit),
            AccountTx(account.Id, 50m, TransactionType.Debit)
        };

        // Act
        var rows = _calculator.AggregateRows(transactions, columns, [], [account], new Dictionary<Guid, string>(), query);

        // Assert
        var row = rows.Should().ContainSingle().Subject;
        row.RowTotal.Should().Be(1150m);
        row.CellFlows["2026-01"].IncomeAmount.Should().Be(2000m);
        row.CellFlows["2026-01"].ExpenseAmount.Should().Be(850m);
        row.CellFlows["2026-01"].ExpenseCount.Should().Be(2);
        row.CellFlows["2026-02"].IncomeAmount.Should().Be(0m);
    }

    [Fact]
    public void AggregateRows_WhenSubcategoryIsMarkedSavings_TracksDepositsMinusWithdrawalsAsSavings()
    {
        // Arrange
        var account = new BankAccount { UserId = "u", Name = "Courant" };
        var movements = new Category { UserId = "u", Name = "Mouvements" };
        var livret = new Category { UserId = "u", Name = "Virement livret", ParentCategoryId = movements.Id, IsSavings = true };
        var rent = new Category { UserId = "u", Name = "Loyer" };
        var transactions = new[]
        {
            AccountTx(account.Id, 500m, TransactionType.Debit, livret),
            AccountTx(account.Id, 100m, TransactionType.Credit, livret),
            AccountTx(account.Id, 800m, TransactionType.Debit, rent)
        };

        // Act
        var rows = AggregateCategories(transactions, [movements, livret, rent]);

        // Assert
        var movementsFlows = rows.Single(r => string.Equals(r.Label, "Mouvements", StringComparison.Ordinal)).CellFlows["2026-01"];
        movementsFlows.SavingsAmount.Should().Be(400m);
        movementsFlows.SavingsCount.Should().Be(2);
        movementsFlows.ExpenseAmount.Should().Be(0m);
        rows.Single(r => string.Equals(r.Label, "Loyer", StringComparison.Ordinal)).CellFlows["2026-01"].ExpenseAmount.Should().Be(800m);
    }

    [Fact]
    public void AggregateRows_WhenAccountTransactionIsMarkedSavings_KeepsItOutOfIncomeAndExpenses()
    {
        // Arrange
        var account = new BankAccount { UserId = "u", Name = "Courant" };
        var livret = new Category { UserId = "u", Name = "Virement livret", IsSavings = true };
        var columns = _calculator.BuildColumnHeaders(January, new DateTime(2026, 2, 1, 0, 0, 0, DateTimeKind.Utc), PivotColumnDimension.Month);
        var query = new PivotQueryDto { RowDimension = PivotRowDimension.Account, FlowFilter = PivotFlowFilter.All, MetricType = PivotMetricType.Sum };
        var transactions = new[]
        {
            AccountTx(account.Id, 2000m, TransactionType.Credit),
            AccountTx(account.Id, 500m, TransactionType.Debit, livret)
        };

        // Act
        var rows = _calculator.AggregateRows(transactions, columns, [livret], [account], new Dictionary<Guid, string>(), query);

        // Assert
        var flows = rows.Should().ContainSingle().Subject.CellFlows["2026-01"];
        flows.IncomeAmount.Should().Be(2000m);
        flows.ExpenseAmount.Should().Be(0m);
        flows.SavingsAmount.Should().Be(500m);
    }

    [Fact]
    public void CalculateTotalsAndPercentages_WhenSavingsFlowsPresent_ReturnsSavingsLineAndBalanceNetOfSavings()
    {
        // Arrange
        var salary = CategoryRow("salary", isIncome: true, 2000m, 0m);
        var rent = CategoryRow("rent", isIncome: false, 800m, 0m);
        var movements = CategoryRow("movements", isIncome: false, 500m, 0m);
        movements.CellFlows["2026-01"] = new PivotCellFlows { SavingsAmount = 500m, SavingsCount = 1 };
        var result = CategoryResult(salary, rent, movements);

        // Act
        _calculator.CalculateTotalsAndPercentages(result);

        // Assert
        result.IncomeTotal.Should().Be(2000m);
        result.ExpenseTotal.Should().Be(800m);
        result.SavingsTotal.Should().Be(500m);
        result.SavingsColumnTotals["2026-01"].Should().Be(500m);
        result.GrandTotal.Should().Be(700m);
        result.ColumnTotals["2026-01"].Should().Be(700m);
    }

    [Fact]
    public void CalculateTotalsAndPercentages_WhenMetricIsAverage_ReturnsAverageAmountPerDirection()
    {
        // Arrange
        var salary = CategoryRow("salary", isIncome: true, 2000m, 2200m);
        var rent = CategoryRow("rent", isIncome: false, 800m, 0m);
        var groceries = CategoryRow("groceries", isIncome: false, 400m, 0m);
        groceries.CellFlows["2026-01"] = new PivotCellFlows { ExpenseAmount = 400m, ExpenseCount = 2 };
        var result = CategoryResult(salary, rent, groceries);
        result.Query.MetricType = PivotMetricType.Average;

        // Act
        _calculator.CalculateTotalsAndPercentages(result);

        // Assert
        result.IncomeColumnTotals["2026-01"].Should().Be(2000m);
        result.ExpenseColumnTotals["2026-01"].Should().Be(400m);
        result.ExpenseColumnTotals["2026-02"].Should().Be(0m);
        result.IncomeTotal.Should().Be(2100m);
        result.ExpenseTotal.Should().Be(400m);
        result.SavingsTotal.Should().Be(0m);
    }

    private static readonly PivotColumnHeaderDto January2026 = new() { Key = "2026-01", Label = "Jan 2026", SortOrder = 1 };
    private static readonly PivotColumnHeaderDto February2026 = new() { Key = "2026-02", Label = "Fév 2026", SortOrder = 2 };

    private static PivotRowDto CategoryRow(string key, bool isIncome, decimal january, decimal february) => new()
    {
        RowKey = key,
        Label = key,
        IsIncome = isIncome,
        RowTotal = january + february,
        CellValues = new Dictionary<string, decimal>(StringComparer.Ordinal) { { "2026-01", january }, { "2026-02", february } },
        CellFlows = new Dictionary<string, PivotCellFlows>(StringComparer.Ordinal)
        {
            { "2026-01", DirectionFlows(isIncome, january) },
            { "2026-02", DirectionFlows(isIncome, february) }
        }
    };

    private static PivotCellFlows DirectionFlows(bool isIncome, decimal amount)
    {
        var count = amount == 0 ? 0 : 1;
        return isIncome
            ? new PivotCellFlows { IncomeAmount = amount, IncomeCount = count }
            : new PivotCellFlows { ExpenseAmount = amount, ExpenseCount = count };
    }

    private static PivotResultDto CategoryResult(params PivotRowDto[] rows) => new()
    {
        Query = new PivotQueryDto { RowDimension = PivotRowDimension.Category, FlowFilter = PivotFlowFilter.All, MetricType = PivotMetricType.Sum },
        Columns = [January2026, February2026],
        Rows = [.. rows]
    };

    private static PivotRowDto FlatRow(string key, (decimal January, decimal February) credits, (decimal January, decimal February) debits) => new()
    {
        RowKey = key,
        Label = key,
        RowTotal = credits.January + credits.February - debits.January - debits.February,
        CellValues = new Dictionary<string, decimal>(StringComparer.Ordinal)
        {
            { "2026-01", credits.January - debits.January },
            { "2026-02", credits.February - debits.February }
        },
        CellFlows = new Dictionary<string, PivotCellFlows>(StringComparer.Ordinal)
        {
            { "2026-01", new PivotCellFlows { IncomeAmount = credits.January, ExpenseAmount = debits.January } },
            { "2026-02", new PivotCellFlows { IncomeAmount = credits.February, ExpenseAmount = debits.February } }
        }
    };

    private static PivotTransactionItem AccountTx(Guid accountId, decimal amount, TransactionType type, Category? category = null) => new()
    {
        Id = Guid.NewGuid(),
        Date = January,
        Amount = amount,
        Type = type,
        BankAccountId = accountId,
        CategoryId = category?.Id,
        Category = category,
        Label = "Opération"
    };

    private static readonly DateTime January = new(2026, 1, 15, 0, 0, 0, DateTimeKind.Utc);

    private static PivotTransactionItem Tx(Guid? categoryId, decimal amount, TransactionType type, string label, DateTime? date = null) =>
        new()
        {
            Id = Guid.NewGuid(),
            Date = date ?? January,
            Amount = amount,
            Type = type,
            CategoryId = categoryId,
            Label = label
        };

    private List<PivotRowDto> AggregateCategories(
        IReadOnlyList<PivotTransactionItem> transactions,
        IReadOnlyList<Category> categories,
        PivotMetricType metric = PivotMetricType.Sum)
    {
        var columns = _calculator.BuildColumnHeaders(January, new DateTime(2026, 2, 1, 0, 0, 0, DateTimeKind.Utc), PivotColumnDimension.Month);
        var query = new PivotQueryDto { RowDimension = PivotRowDimension.Category, MetricType = metric };
        return _calculator.AggregateRows(transactions, columns, categories, [], new Dictionary<Guid, string>(), query);
    }

    [Fact]
    public void AggregateRows_WhenSubCategoryTransactions_BuildsCategoryMerchantHierarchy()
    {
        // Arrange
        var parent = new Category { UserId = "u", Name = "Maison", IconName = "bi-house", ColorHex = "#111111" };
        var child = new Category { UserId = "u", Name = "Loyer", ParentCategoryId = parent.Id, IconName = "bi-key", ColorHex = "#222222" };
        var transactions = new[]
        {
            Tx(child.Id, 100m, TransactionType.Debit, "AGENCE"),
            Tx(child.Id, 30m, TransactionType.Debit, "AGENCE"),
            Tx(child.Id, 20m, TransactionType.Credit, "AGENCE")
        };

        // Act
        var rows = AggregateCategories(transactions, [parent, child]);

        // Assert
        var top = rows.Should().ContainSingle().Subject;
        top.Label.Should().Be("Maison");
        top.RowTotal.Should().Be(110m);
        top.CellValues["2026-01"].Should().Be(110m);
        top.CellCounts["2026-01"].Should().Be(3);
        top.CellHasAnomalies["2026-01"].Should().BeTrue();
        top.CellHasAnomalies["2026-02"].Should().BeFalse();
        top.CellIsCredit["2026-01"].Should().BeFalse();
        top.MonthlyAverage.Should().Be(55m);
        var sub = top.SubRows.Should().ContainSingle().Subject;
        sub.Label.Should().Be("Loyer");
        sub.IsSubRow.Should().BeTrue();
        sub.ParentRowKey.Should().Be(parent.Id.ToString());
        sub.IconName.Should().Be("bi-key");
        sub.RowTotal.Should().Be(110m);
        var merchant = sub.SubRows.Should().ContainSingle().Subject;
        merchant.IconName.Should().Be("bi-shop");
        merchant.ColorHex.Should().Be("#222222");
        merchant.ParentRowKey.Should().Be(child.Id.ToString());
        merchant.RowTotal.Should().Be(110m);
    }

    [Fact]
    public void AggregateRows_WhenTransactionHasNoCategory_GroupsUnderUncategorizedRow()
    {
        // Arrange
        var transactions = new[] { Tx(null, 40m, TransactionType.Debit, "BOULANGERIE") };

        // Act
        var rows = AggregateCategories(transactions, []);

        // Assert
        var row = rows.Should().ContainSingle().Subject;
        row.RowKey.Should().Be("uncategorized");
        row.Label.Should().Be("Common.Uncategorized");
        row.RowTotal.Should().Be(40m);
        var merchant = row.SubRows.Should().ContainSingle().Subject;
        merchant.ParentRowKey.Should().Be("uncategorized");
        merchant.ColorHex.Should().Be("#94a3b8");
    }

    [Fact]
    public void AggregateRows_WhenTransactionOnParentWithChildren_UsesDirectGeneralSubRow()
    {
        // Arrange
        var parent = new Category { UserId = "u", Name = "Loisirs", IsIncome = false };
        var child = new Category { UserId = "u", Name = "Cinéma", ParentCategoryId = parent.Id };
        var transactions = new[] { Tx(parent.Id, 15m, TransactionType.Debit, "CINEMA") };

        // Act
        var rows = AggregateCategories(transactions, [parent, child]);

        // Assert
        var sub = rows.Should().ContainSingle().Subject.SubRows.Should().ContainSingle().Subject;
        sub.RowKey.Should().Be($"{parent.Id}__direct");
        sub.Label.Should().Be("Loisirs (Common.General)");
        sub.SubRows.Should().ContainSingle();
    }

    [Fact]
    public void AggregateRows_WhenTransactionOnLeafTopCategory_AttachesMerchantDirectlyToParent()
    {
        // Arrange
        var salary = new Category { UserId = "u", Name = "Salaire", IsIncome = true, ColorHex = "#333333" };
        var transactions = new[] { Tx(salary.Id, 2000m, TransactionType.Credit, "EMPLOYEUR") };

        // Act
        var rows = AggregateCategories(transactions, [salary]);

        // Assert
        var top = rows.Should().ContainSingle().Subject;
        top.IsIncome.Should().BeTrue();
        top.CellIsCredit["2026-01"].Should().BeTrue();
        top.CellHasAnomalies["2026-01"].Should().BeFalse();
        var merchant = top.SubRows.Should().ContainSingle().Subject;
        merchant.ParentRowKey.Should().Be(salary.Id.ToString());
        merchant.ColorHex.Should().Be("#333333");
        merchant.IsIncome.Should().BeTrue();
    }

    [Fact]
    public void AggregateRows_WhenTransactionOutsideColumns_IgnoresIt()
    {
        // Arrange
        var food = new Category { UserId = "u", Name = "Courses" };
        var transactions = new[]
        {
            Tx(food.Id, 10m, TransactionType.Debit, "MARCHE"),
            Tx(food.Id, 99m, TransactionType.Debit, "MARCHE", new DateTime(2026, 6, 1, 0, 0, 0, DateTimeKind.Utc))
        };

        // Act
        var rows = AggregateCategories(transactions, [food]);

        // Assert
        rows.Should().ContainSingle().Subject.RowTotal.Should().Be(10m);
    }

    [Fact]
    public void AggregateRows_WhenMetricIsCountAndRowsAreSorted_ReturnsCountsOrderedByTotalDescending()
    {
        // Arrange
        var small = new Category { UserId = "u", Name = "A" };
        var big = new Category { UserId = "u", Name = "B" };
        var transactions = new[]
        {
            Tx(small.Id, 500m, TransactionType.Debit, "X"),
            Tx(big.Id, 1m, TransactionType.Debit, "Y"),
            Tx(big.Id, 1m, TransactionType.Debit, "Y")
        };

        // Act
        var rows = AggregateCategories(transactions, [small, big], PivotMetricType.Count);

        // Assert
        rows.Select(r => r.Label).Should().Equal("B", "A");
        rows[0].RowTotal.Should().Be(2m);
        rows[0].CellValues["2026-01"].Should().Be(2m);
        rows[0].MonthlyAverage.Should().Be(1m);
    }
}
