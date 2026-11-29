using AwesomeAssertions;
using Ledger.Features.Reports.Entities;
using Ledger.Features.Reports.Models;
using Ledger.Features.Reports.Pages;
using Ledger.Features.Reports.Services;
using Ledger.Infrastructure.Configuration;
using Ledger.Infrastructure.Data;
using Ledger.Tests.Fixtures;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Routing;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Localization;
using Moq;
using Xunit;

namespace Ledger.Tests.Reports;

public sealed class ReportsIndexModelWidgetEditingTests : IDisposable
{
    private readonly AppDbContext _context;
    private readonly SqliteConnection _connection;
    private readonly Mock<IReportService> _reportService = new();
    private readonly Guid _dashboardId = Guid.NewGuid();

    public ReportsIndexModelWidgetEditingTests()
    {
        (_context, _connection) = TestDbContextFactory.Create();
    }

    public void Dispose()
    {
        _context.Dispose();
        _connection.Dispose();
    }

    [Fact]
    public async Task OnPostReorderWidgetsAsync_WhenServiceAcceptsOrder_ReturnsNoContent()
    {
        // Arrange
        var widgetIds = new List<Guid> { Guid.NewGuid(), Guid.NewGuid() };
        _reportService.Setup(r => r.ReorderWidgetsAsync(_dashboardId, widgetIds, It.IsAny<CancellationToken>())).ReturnsAsync(true);
        var model = CreateModel();

        // Act
        var result = await model.OnPostReorderWidgetsAsync(new WidgetOrderRequest(_dashboardId, widgetIds));

        // Assert
        result.Should().BeOfType<NoContentResult>();
        _reportService.Verify(r => r.ReorderWidgetsAsync(_dashboardId, widgetIds, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task OnPostReorderWidgetsAsync_WhenServiceRefusesOrder_ReturnsBadRequest()
    {
        // Arrange
        _reportService.Setup(r => r.ReorderWidgetsAsync(It.IsAny<Guid>(), It.IsAny<IReadOnlyList<Guid>>(), It.IsAny<CancellationToken>())).ReturnsAsync(false);
        var model = CreateModel();

        // Act
        var result = await model.OnPostReorderWidgetsAsync(new WidgetOrderRequest(_dashboardId, [Guid.NewGuid()]));

        // Assert
        result.Should().BeOfType<BadRequestResult>();
    }

    [Fact]
    public async Task OnPostReorderWidgetsAsync_WhenBodyIsMissing_ReturnsBadRequestWithoutCallingService()
    {
        // Arrange
        var model = CreateModel();

        // Act
        var result = await model.OnPostReorderWidgetsAsync(null);

        // Assert
        result.Should().BeOfType<BadRequestResult>();
        _reportService.Verify(r => r.ReorderWidgetsAsync(It.IsAny<Guid>(), It.IsAny<IReadOnlyList<Guid>>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task OnPostUpdateWidgetAsync_WhenInputIsValid_UpdatesWidgetAndRedirectsWithSuccess()
    {
        // Arrange
        var widgetId = Guid.NewGuid();
        var categoryId = Guid.NewGuid();
        _reportService
            .Setup(r => r.UpdateWidgetAsync(_dashboardId, widgetId, "Dépenses du mois dernier", "KpiExpenses", 4, It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ReportWidget { Title = "Dépenses du mois dernier", WidgetType = "KpiExpenses" });
        var model = CreateModel();
        model.WidgInput = ValidInput(widgetId) with { CategoryIds = [categoryId] };

        // Act
        var result = await model.OnPostUpdateWidgetAsync();

        // Assert
        var redirect = result.Should().BeOfType<RedirectToPageResult>().Subject;
        redirect.RouteValues.Should().Contain("dashboardId", _dashboardId);
        model.TempData["SuccessMessage"].Should().Be("Reports.WidgetUpdatedSuccess");
        _reportService.Verify(r => r.UpdateWidgetAsync(
            _dashboardId,
            widgetId,
            "Dépenses du mois dernier",
            "KpiExpenses",
            4,
            It.Is<string?>(json => json != null && json.Contains("last_month") && json.Contains(categoryId.ToString())),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Theory]
    [InlineData("", "KpiExpenses", 4, "last_month", 5, "Reports.WidgetTitleRequired")]
    [InlineData("Titre", "Inconnu", 4, "last_month", 5, "Reports.WidgetTypeInvalid")]
    [InlineData("Titre", "KpiExpenses", 5, "last_month", 5, "Reports.WidgetWidthInvalid")]
    [InlineData("Titre", "KpiExpenses", 4, "next_decade", 5, "Reports.WidgetPeriodInvalid")]
    [InlineData("Titre", "KpiExpenses", 4, "last_month", 0, "Reports.WidgetTopCountInvalid")]
    public async Task OnPostUpdateWidgetAsync_WhenInputIsRejected_ReturnsPageWithLocalizedErrorAndKeepsWidget(
        string title, string widgetType, int widthCols, string period, int topCount, string expectedError)
    {
        // Arrange
        var widgetId = Guid.NewGuid();
        SetupDashboardLoading();
        var model = CreateModel();
        model.WidgInput = ValidInput(widgetId) with { Title = title, WidgetType = widgetType, WidthCols = widthCols, Period = period, TopCount = topCount };

        // Act
        var result = await model.OnPostUpdateWidgetAsync();

        // Assert
        result.Should().BeOfType<PageResult>();
        model.WidgetValidationErrors.Should().Equal(expectedError);
        model.IsWidgetModalReopened.Should().BeTrue();
        _reportService.Verify(r => r.UpdateWidgetAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<int>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task OnPostUpdateWidgetAsync_WhenWidgetIsNotFound_RedirectsWithError()
    {
        // Arrange
        var model = CreateModel();
        model.WidgInput = ValidInput(Guid.NewGuid());

        // Act
        var result = await model.OnPostUpdateWidgetAsync();

        // Assert
        result.Should().BeOfType<RedirectToPageResult>();
        model.TempData["ErrorMessage"].Should().Be("Reports.WidgetNotFound");
    }

    [Fact]
    public async Task OnGetAsync_WhenDashboardHasWidget_ExposesItsStoredSettingsForTheEditModal()
    {
        // Arrange
        var accountId = Guid.NewGuid();
        var categoryId = Guid.NewGuid();
        var widget = new ReportWidget
        {
            Title = "Top 8",
            WidgetType = "TopExpensesList",
            WidthCols = 8,
            ConfigJson = $"{{\"Period\":\"last_3_months\",\"TopCount\":8,\"AccountIds\":[\"{accountId}\"],\"CategoryIds\":[\"{categoryId}\"]}}"
        };
        SetupDashboardLoading(widget);
        var model = CreateModel();

        // Act
        await model.OnGetAsync("dashboards", _dashboardId, null);

        // Assert
        var settings = model.WidgetEditors[widget.Id];
        settings.Should().BeEquivalentTo(new WidgetEditorValues(widget.Id, "Top 8", "TopExpensesList", 8, "last_3_months", 8, [accountId], [categoryId]));
    }

    private IndexModel.WidgetInput ValidInput(Guid widgetId) => new()
    {
        Id = widgetId,
        DashboardId = _dashboardId,
        Title = "Dépenses du mois dernier",
        WidgetType = "KpiExpenses",
        WidthCols = 4,
        Period = "last_month",
        TopCount = 5
    };

    private void SetupDashboardLoading(params ReportWidget[] widgets)
    {
        var dashboard = new ReportDashboard { Id = _dashboardId, UserId = "test-user-id", Name = "Tableau", Widgets = widgets.ToList() };
        _reportService.Setup(r => r.GetDashboardsAsync(It.IsAny<CancellationToken>())).ReturnsAsync([dashboard]);
        _reportService.Setup(r => r.GetDashboardAccountIdsAsync(_dashboardId, It.IsAny<CancellationToken>())).ReturnsAsync([]);
        _reportService.Setup(r => r.ComputeDashboardDataAsync(_dashboardId, It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>())).ReturnsAsync([]);
    }

    private IndexModel CreateModel()
    {
        var localizer = new Mock<IStringLocalizer>();
        localizer.Setup(l => l[It.IsAny<string>()]).Returns((string key) => new LocalizedString(key, key));
        var httpContext = new DefaultHttpContext();
        var actionContext = new ActionContext(httpContext, new RouteData(), new PageActionDescriptor(), new ModelStateDictionary());

        return new IndexModel(
            _reportService.Object,
            Mock.Of<IPivotReportService>(),
            _context,
            Mock.Of<ILocalizedEntityService>(),
            localizer.Object)
        {
            PageContext = new PageContext(actionContext),
            TempData = new TempDataDictionary(httpContext, Mock.Of<ITempDataProvider>())
        };
    }
}
