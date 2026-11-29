using AwesomeAssertions;
using Ledger.Features.Recurring.Services;
using Ledger.Features.Reports.Entities;
using Ledger.Features.Reports.Services;
using Ledger.Infrastructure.Configuration;
using Ledger.Infrastructure.Data;
using Ledger.Tests.Fixtures;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Localization;
using Moq;
using Xunit;

namespace Ledger.Tests.Reports;

public sealed class ReportServiceUpdateWidgetTests : IDisposable
{
    private const string TestUserId = "test-user-id";
    private const string OriginalConfig = "{\"Period\":\"current_month\"}";
    private readonly AppDbContext _context;
    private readonly SqliteConnection _connection;
    private readonly ReportService _reportService;
    private readonly ReportDashboard _dashboard;

    public ReportServiceUpdateWidgetTests()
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
    public async Task UpdateWidgetAsync_WhenWidgetBelongsToDashboard_UpdatesTitleTypeWidthAndConfig()
    {
        // Arrange
        var widget = AddWidget(_dashboard);
        await _context.SaveChangesAsync();
        const string newConfig = "{\"Period\":\"last_month\",\"TopCount\":8}";

        // Act
        var updated = await _reportService.UpdateWidgetAsync(_dashboard.Id, widget.Id, "  Top du mois dernier  ", "TopExpensesList", 12, newConfig);

        // Assert
        updated.Should().NotBeNull();
        widget.Title.Should().Be("Top du mois dernier");
        widget.WidgetType.Should().Be("TopExpensesList");
        widget.WidthCols.Should().Be(12);
        widget.ConfigJson.Should().Be(newConfig);
    }

    [Fact]
    public async Task UpdateWidgetAsync_WhenWidgetBelongsToAnotherDashboard_ReturnsNullAndKeepsWidget()
    {
        // Arrange
        var other = new ReportDashboard { UserId = TestUserId, Name = "Autre" };
        _context.ReportDashboards.Add(other);
        var foreign = AddWidget(other);
        await _context.SaveChangesAsync();

        // Act
        var updated = await _reportService.UpdateWidgetAsync(_dashboard.Id, foreign.Id, "Piraté", "TopExpensesList", 12, "{}");

        // Assert
        updated.Should().BeNull();
        AssertUnchanged(foreign);
    }

    [Fact]
    public async Task UpdateWidgetAsync_WhenDashboardBelongsToAnotherUser_ReturnsNullAndKeepsWidget()
    {
        // Arrange
        var foreignDashboard = new ReportDashboard { UserId = "other-user-id", Name = "Étranger" };
        _context.ReportDashboards.Add(foreignDashboard);
        var foreign = AddWidget(foreignDashboard);
        await _context.SaveChangesAsync();

        // Act
        var updated = await _reportService.UpdateWidgetAsync(foreignDashboard.Id, foreign.Id, "Piraté", "TopExpensesList", 12, "{}");

        // Assert
        updated.Should().BeNull();
        AssertUnchanged(foreign);
    }

    private static void AssertUnchanged(ReportWidget widget)
    {
        widget.Title.Should().Be("Dépenses");
        widget.WidgetType.Should().Be("KpiExpenses");
        widget.WidthCols.Should().Be(3);
        widget.ConfigJson.Should().Be(OriginalConfig);
    }

    private ReportWidget AddWidget(ReportDashboard dashboard)
    {
        var widget = new ReportWidget
        {
            DashboardId = dashboard.Id,
            Title = "Dépenses",
            WidgetType = "KpiExpenses",
            WidthCols = 3,
            ConfigJson = OriginalConfig
        };
        _context.ReportWidgets.Add(widget);
        return widget;
    }
}
