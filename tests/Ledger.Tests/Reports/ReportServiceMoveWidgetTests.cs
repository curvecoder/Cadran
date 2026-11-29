using AwesomeAssertions;
using Ledger.Features.Recurring.Services;
using Ledger.Features.Reports.Entities;
using Ledger.Features.Reports.Models;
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

public sealed class ReportServiceMoveWidgetTests : IDisposable
{
    private const string TestUserId = "test-user-id";
    private readonly AppDbContext _context;
    private readonly SqliteConnection _connection;
    private readonly ReportService _reportService;
    private readonly ReportDashboard _dashboard;

    public ReportServiceMoveWidgetTests()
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
    public async Task MoveWidgetAsync_WhenMovingUp_SwapsWithPreviousWidget()
    {
        // Arrange
        var first = AddWidget(_dashboard, "A", 1);
        AddWidget(_dashboard, "B", 2);
        var third = AddWidget(_dashboard, "C", 3);
        await _context.SaveChangesAsync();

        // Act
        var moved = await _reportService.MoveWidgetAsync(third.Id, WidgetMoveDirection.Up);

        // Assert
        moved.Should().BeTrue();
        (await TitlesInOrderAsync(_dashboard.Id)).Should().Equal("A", "C", "B");
        first.DisplayOrder.Should().Be(1);
    }

    [Fact]
    public async Task MoveWidgetAsync_WhenMovingDown_SwapsWithNextWidget()
    {
        // Arrange
        var first = AddWidget(_dashboard, "A", 1);
        AddWidget(_dashboard, "B", 2);
        AddWidget(_dashboard, "C", 3);
        await _context.SaveChangesAsync();

        // Act
        var moved = await _reportService.MoveWidgetAsync(first.Id, WidgetMoveDirection.Down);

        // Assert
        moved.Should().BeTrue();
        (await TitlesInOrderAsync(_dashboard.Id)).Should().Equal("B", "A", "C");
    }

    [Fact]
    public async Task MoveWidgetAsync_WhenFirstWidgetMovesUp_ReturnsFalseAndKeepsOrder()
    {
        // Arrange
        var first = AddWidget(_dashboard, "A", 1);
        AddWidget(_dashboard, "B", 2);
        await _context.SaveChangesAsync();

        // Act
        var moved = await _reportService.MoveWidgetAsync(first.Id, WidgetMoveDirection.Up);

        // Assert
        moved.Should().BeFalse();
        (await TitlesInOrderAsync(_dashboard.Id)).Should().Equal("A", "B");
    }

    [Fact]
    public async Task MoveWidgetAsync_WhenLastWidgetMovesDown_ReturnsFalseAndKeepsOrder()
    {
        // Arrange
        AddWidget(_dashboard, "A", 1);
        var last = AddWidget(_dashboard, "B", 2);
        await _context.SaveChangesAsync();

        // Act
        var moved = await _reportService.MoveWidgetAsync(last.Id, WidgetMoveDirection.Down);

        // Assert
        moved.Should().BeFalse();
        (await TitlesInOrderAsync(_dashboard.Id)).Should().Equal("A", "B");
    }

    [Fact]
    public async Task MoveWidgetAsync_WhenWidgetDoesNotExist_ReturnsFalse()
    {
        // Act
        var moved = await _reportService.MoveWidgetAsync(Guid.NewGuid(), WidgetMoveDirection.Up);

        // Assert
        moved.Should().BeFalse();
    }

    [Fact]
    public async Task MoveWidgetAsync_WhenDisplayOrdersHaveGapsAndDuplicates_MovesAndRenumbersFromOne()
    {
        // Arrange : une suppression suivie d'un ajout (AddWidgetAsync numérote par comptage) laisse des doublons.
        var first = AddWidget(_dashboard, "A", 2, new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc));
        AddWidget(_dashboard, "B", 3, new DateTime(2026, 1, 2, 0, 0, 0, DateTimeKind.Utc));
        var third = AddWidget(_dashboard, "C", 3, new DateTime(2026, 1, 3, 0, 0, 0, DateTimeKind.Utc));
        await _context.SaveChangesAsync();

        // Act
        var moved = await _reportService.MoveWidgetAsync(third.Id, WidgetMoveDirection.Up);

        // Assert
        moved.Should().BeTrue();
        (await TitlesInOrderAsync(_dashboard.Id)).Should().Equal("A", "C", "B");
        (await _context.ReportWidgets.Where(w => w.DashboardId == _dashboard.Id).Select(w => w.DisplayOrder).OrderBy(o => o).ToListAsync())
            .Should().Equal(1, 2, 3);
        first.DisplayOrder.Should().Be(1);
    }

    [Fact]
    public async Task MoveWidgetAsync_WhenAnotherDashboardHasWidgets_LeavesThemUntouched()
    {
        // Arrange
        var other = new ReportDashboard { UserId = TestUserId, Name = "Autre" };
        _context.ReportDashboards.Add(other);
        var foreign = AddWidget(other, "X", 1);
        AddWidget(_dashboard, "A", 1);
        var second = AddWidget(_dashboard, "B", 2);
        await _context.SaveChangesAsync();

        // Act
        var moved = await _reportService.MoveWidgetAsync(second.Id, WidgetMoveDirection.Up);

        // Assert
        moved.Should().BeTrue();
        (await TitlesInOrderAsync(_dashboard.Id)).Should().Equal("B", "A");
        foreign.DisplayOrder.Should().Be(1);
    }

    private ReportWidget AddWidget(ReportDashboard dashboard, string title, int displayOrder, DateTime? createdAtUtc = null)
    {
        var widget = new ReportWidget
        {
            DashboardId = dashboard.Id,
            Title = title,
            WidgetType = "KpiExpenses",
            DisplayOrder = displayOrder,
            CreatedAtUtc = createdAtUtc ?? new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddMinutes(displayOrder)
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
