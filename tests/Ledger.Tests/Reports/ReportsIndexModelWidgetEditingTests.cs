using AwesomeAssertions;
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
