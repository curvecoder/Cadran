using AwesomeAssertions;
using Ledger.Features.Recurring.Services;
using Ledger.Features.Reports.Entities;
using Ledger.Features.Reports.Services;
using Ledger.Infrastructure.Configuration;
using Ledger.Infrastructure.Data;
using Ledger.Tests.Fixtures;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;
using Moq;
using Xunit;

namespace Ledger.Tests.Reports;

public sealed class ReportServiceReorderWidgetsTests : IDisposable
{
    private const string TestUserId = "test-user-id";
    private readonly AppDbContext _context;
    private readonly SqliteConnection _connection;
    private readonly ReportService _reportService;
    private readonly ReportDashboard _dashboard;

    public ReportServiceReorderWidgetsTests()
    {
        (_context, _connection) = TestDbContextFactory.Create(TestUserId);

        var localizer = new Mock<IStringLocalizer>();
        localizer.Setup(l => l[It.IsAny<string>()]).Returns((string key) => new LocalizedString(key, key));

        _reportService = new ReportService(
            _context,
            Mock.Of<ILocalizedEntityService>(),
            Mock.Of<IRecurringExpenseService>(),
            localizer.Object,
            TimeProvider.System);

        _dashboard = new ReportDashboard { UserId = TestUserId, Name = "Tableau" };
        _context.ReportDashboards.Add(_dashboard);
    }

    public void Dispose()
    {
        _context.Dispose();
        _connection.Dispose();
    }

    [Fact]
    public async Task ReorderWidgetsAsync_WhenAllWidgetsAreGivenInNewOrder_AppliesOrderAndRenumbersFromOne()
    {
        // Arrange : des rangs en double ou avec des trous ne doivent pas survivre à la renumérotation.
        var a = AddWidget(_dashboard, "A", 2);
        var b = AddWidget(_dashboard, "B", 2);
        var c = AddWidget(_dashboard, "C", 5);
        await _context.SaveChangesAsync();

        // Act
        var reordered = await _reportService.ReorderWidgetsAsync(_dashboard.Id, [c.Id, a.Id, b.Id]);

        // Assert
        reordered.Should().BeTrue();
        (await TitlesInOrderAsync(_dashboard.Id)).Should().Equal("C", "A", "B");
        new[] { c.DisplayOrder, a.DisplayOrder, b.DisplayOrder }.Should().Equal(1, 2, 3);
    }

    [Fact]
    public async Task ReorderWidgetsAsync_WhenAnIdBelongsToAnotherDashboard_ReturnsFalseAndKeepsOrder()
    {
        // Arrange
        var other = new ReportDashboard { UserId = TestUserId, Name = "Autre" };
        _context.ReportDashboards.Add(other);
        var foreign = AddWidget(other, "X", 1);
        var a = AddWidget(_dashboard, "A", 1);
        var b = AddWidget(_dashboard, "B", 2);
        await _context.SaveChangesAsync();

        // Act
        var reordered = await _reportService.ReorderWidgetsAsync(_dashboard.Id, [b.Id, foreign.Id, a.Id]);

        // Assert
        reordered.Should().BeFalse();
        (await TitlesInOrderAsync(_dashboard.Id)).Should().Equal("A", "B");
        foreign.DisplayOrder.Should().Be(1);
    }

    [Fact]
    public async Task ReorderWidgetsAsync_WhenAnIdIsUnknown_ReturnsFalseAndKeepsOrder()
    {
        // Arrange
        var a = AddWidget(_dashboard, "A", 1);
        AddWidget(_dashboard, "B", 2);
        await _context.SaveChangesAsync();

        // Act
        var reordered = await _reportService.ReorderWidgetsAsync(_dashboard.Id, [Guid.NewGuid(), a.Id]);

        // Assert
        reordered.Should().BeFalse();
        (await TitlesInOrderAsync(_dashboard.Id)).Should().Equal("A", "B");
    }

    [Fact]
    public async Task ReorderWidgetsAsync_WhenAWidgetOfTheDashboardIsMissing_ReturnsFalseAndKeepsOrder()
    {
        // Arrange
        AddWidget(_dashboard, "A", 1);
        AddWidget(_dashboard, "B", 2);
        var c = AddWidget(_dashboard, "C", 3);
        await _context.SaveChangesAsync();

        // Act
        var reordered = await _reportService.ReorderWidgetsAsync(_dashboard.Id, [c.Id]);

        // Assert
        reordered.Should().BeFalse();
        (await TitlesInOrderAsync(_dashboard.Id)).Should().Equal("A", "B", "C");
    }

    [Fact]
    public async Task ReorderWidgetsAsync_WhenAnIdIsRepeated_ReturnsFalseAndKeepsOrder()
    {
        // Arrange
        var a = AddWidget(_dashboard, "A", 1);
        var b = AddWidget(_dashboard, "B", 2);
        await _context.SaveChangesAsync();

        // Act
        var reordered = await _reportService.ReorderWidgetsAsync(_dashboard.Id, [b.Id, b.Id, a.Id]);

        // Assert
        reordered.Should().BeFalse();
        (await TitlesInOrderAsync(_dashboard.Id)).Should().Equal("A", "B");
    }

    [Fact]
    public async Task ReorderWidgetsAsync_WhenDashboardBelongsToAnotherUser_ReturnsFalseAndKeepsOrder()
    {
        // Arrange
        var foreignDashboard = new ReportDashboard { UserId = "other-user-id", Name = "Étranger" };
        _context.ReportDashboards.Add(foreignDashboard);
        var x = AddWidget(foreignDashboard, "X", 1);
        var y = AddWidget(foreignDashboard, "Y", 2);
        await _context.SaveChangesAsync();

        // Act
        var reordered = await _reportService.ReorderWidgetsAsync(foreignDashboard.Id, [y.Id, x.Id]);

        // Assert
        reordered.Should().BeFalse();
        new[] { x.DisplayOrder, y.DisplayOrder }.Should().Equal(1, 2);
    }

    private ReportWidget AddWidget(ReportDashboard dashboard, string title, int displayOrder)
    {
        var widget = new ReportWidget
        {
            DashboardId = dashboard.Id,
            Title = title,
            WidgetType = "KpiExpenses",
            DisplayOrder = displayOrder,
            CreatedAtUtc = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddMinutes(displayOrder)
        };
        _context.ReportWidgets.Add(widget);
        return widget;
    }

    private Task<List<string>> TitlesInOrderAsync(Guid dashboardId)
    {
        return _context.ReportWidgets
            .Where(w => w.DashboardId == dashboardId)
            .OrderBy(w => w.DisplayOrder)
            .Select(w => w.Title)
            .ToListAsync();
    }
}
