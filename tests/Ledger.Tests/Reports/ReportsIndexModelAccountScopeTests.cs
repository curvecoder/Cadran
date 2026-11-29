using System.Text.Json;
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

public sealed class ReportsIndexModelAccountScopeTests : IDisposable
{
    private readonly AppDbContext _context;
    private readonly SqliteConnection _connection;
    private readonly Mock<IReportService> _reportService = new();
    private readonly Mock<IPivotReportService> _pivotService = new();
    private readonly Mock<ILocalizedEntityService> _localizedEntityService = new();
    private readonly Mock<IStringLocalizer> _localizer = new();
    private readonly ReportDashboard _defaultDashboard = new() { Id = Guid.NewGuid(), UserId = "test-user-id", Name = "Budget", IsDefault = true };
    private readonly Guid _checkingId = Guid.NewGuid();
    private readonly Guid _jointId = Guid.NewGuid();

    public ReportsIndexModelAccountScopeTests()
    {
        (_context, _connection) = TestDbContextFactory.Create();

        _reportService.Setup(r => r.GetDashboardsAsync(It.IsAny<CancellationToken>())).ReturnsAsync([_defaultDashboard]);
        _reportService.Setup(r => r.GetDashboardAccountIdsAsync(_defaultDashboard.Id, It.IsAny<CancellationToken>())).ReturnsAsync([_checkingId]);
        _reportService
            .Setup(r => r.ComputeDashboardDataAsync(_defaultDashboard.Id, It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);
        _pivotService.Setup(p => p.GetSavedPivotReportsAsync(It.IsAny<CancellationToken>())).ReturnsAsync([]);
        _pivotService.Setup(p => p.ComputePivotAsync(It.IsAny<PivotQueryDto>(), It.IsAny<CancellationToken>())).ReturnsAsync(new PivotResultDto());
        _localizedEntityService
            .Setup(l => l.GetTranslationsAsync(It.IsAny<string>(), It.IsAny<IEnumerable<Guid>>(), It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, string>());
        _localizer.Setup(l => l[It.IsAny<string>()]).Returns((string key) => new LocalizedString(key, key));
    }

    public void Dispose()
    {
        _context.Dispose();
        _connection.Dispose();
    }

    [Fact]
    public async Task OnGetAsync_WhenNoAccountsInQuery_ComputesDashboardOnSavedDefault()
    {
        // Arrange
        var model = CreateModel();

        // Act
        await model.OnGetAsync(tab: "dashboards", dashboardId: _defaultDashboard.Id, savedViewId: null);

        // Assert
        model.DashboardAccountIds.Should().Equal(_checkingId);
        model.IsDashboardAccountSelectionSaved.Should().BeTrue();
        _reportService.Verify(r => r.ComputeDashboardDataAsync(
            _defaultDashboard.Id,
            It.Is<IReadOnlyCollection<Guid>>(ids => ids.SequenceEqual(new[] { _checkingId })),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task OnGetAsync_WhenAccountsInQuery_ComputesDashboardOnThoseAccountsWithoutSaving()
    {
        // Arrange
        var model = CreateModel();
        model.AccountIds = [_jointId];

        // Act
        await model.OnGetAsync(tab: "dashboards", dashboardId: _defaultDashboard.Id, savedViewId: null);

        // Assert
        model.DashboardAccountIds.Should().Equal(_jointId);
        model.IsDashboardAccountSelectionSaved.Should().BeFalse();
        _reportService.Verify(r => r.ComputeDashboardDataAsync(
            _defaultDashboard.Id,
            It.Is<IReadOnlyCollection<Guid>>(ids => ids.SequenceEqual(new[] { _jointId })),
            It.IsAny<CancellationToken>()), Times.Once);
        _reportService.Verify(r => r.SaveDashboardAccountIdsAsync(It.IsAny<Guid>(), It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task OnPostSaveDashboardAccountsAsync_WhenCalled_SavesSelectionAndRedirectsToDashboard()
    {
        // Arrange
        _reportService.Setup(r => r.SaveDashboardAccountIdsAsync(_defaultDashboard.Id, It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>())).ReturnsAsync(true);
        var model = CreateModel();
        model.AccountIds = [_jointId];

        // Act
        var result = await model.OnPostSaveDashboardAccountsAsync(_defaultDashboard.Id);

        // Assert
        var redirect = result.Should().BeOfType<RedirectToPageResult>().Subject;
        redirect.RouteValues.Should().Contain("dashboardId", _defaultDashboard.Id);
        _reportService.Verify(r => r.SaveDashboardAccountIdsAsync(
            _defaultDashboard.Id,
            It.Is<IReadOnlyCollection<Guid>>(ids => ids.SequenceEqual(new[] { _jointId })),
            It.IsAny<CancellationToken>()), Times.Once);
        model.TempData["SuccessMessage"].Should().Be("Reports.AccountsSavedSuccess");
    }

    [Fact]
    public async Task OnPostApplyDashboardAccountsAsync_WhenAccountsTicked_RedirectsWithThemInQuery()
    {
        // Arrange
        var model = CreateModel();
        model.AccountIds = [_jointId];

        // Act
        var result = await model.OnPostApplyDashboardAccountsAsync(_defaultDashboard.Id);

        // Assert
        var redirect = result.Should().BeOfType<RedirectToPageResult>().Subject;
        redirect.RouteValues.Should().Contain("dashboardId", _defaultDashboard.Id);
        redirect.RouteValues.Should().ContainKey("accountIds").WhoseValue.Should().BeEquivalentTo(new[] { _jointId });
        _reportService.Verify(r => r.SaveDashboardAccountIdsAsync(It.IsAny<Guid>(), It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task OnPostApplyDashboardAccountsAsync_WhenNoAccountTicked_RedirectsWithAllActiveAccounts()
    {
        // Arrange
        var bank = new Ledger.Features.Accounts.Entities.Bank { UserId = "test-user-id", Name = "Banque" };
        var active = new Ledger.Features.Accounts.Entities.BankAccount { UserId = "test-user-id", BankId = bank.Id, Name = "Actif" };
        var archived = new Ledger.Features.Accounts.Entities.BankAccount { UserId = "test-user-id", BankId = bank.Id, Name = "Archivé", IsArchived = true };
        _context.Banks.Add(bank);
        _context.BankAccounts.AddRange(active, archived);
        await _context.SaveChangesAsync();
        var model = CreateModel();

        // Act
        var result = await model.OnPostApplyDashboardAccountsAsync(_defaultDashboard.Id);

        // Assert
        var redirect = result.Should().BeOfType<RedirectToPageResult>().Subject;
        redirect.RouteValues.Should().ContainKey("accountIds").WhoseValue.Should().BeEquivalentTo(new[] { active.Id });
    }

    [Fact]
    public async Task OnGetAsync_WhenPivotTabWithoutFiltersOrDefaultView_PreselectsDefaultDashboardAccounts()
    {
        // Arrange
        var model = CreateModel();

        // Act
        await model.OnGetAsync(tab: "pivot", dashboardId: null, savedViewId: null);

        // Assert
        model.PivotQuery.SelectedAccountIds.Should().Equal(_checkingId);
        _pivotService.Verify(p => p.ComputePivotAsync(
            It.Is<PivotQueryDto>(q => q.SelectedAccountIds != null && q.SelectedAccountIds.SequenceEqual(new[] { _checkingId })),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task OnPostSaveWidgetAsync_WhenAccountsChosen_StoresThemInWidgetConfig()
    {
        // Arrange
        var model = CreateModel();
        model.WidgInput = new IndexModel.WidgetInput
        {
            DashboardId = _defaultDashboard.Id,
            Title = "Dépenses du joint",
            WidgetType = "KpiExpenses",
            AccountIds = [_jointId]
        };

        // Act
        await model.OnPostSaveWidgetAsync();

        // Assert
        _reportService.Verify(r => r.AddWidgetAsync(
            _defaultDashboard.Id,
            "Dépenses du joint",
            "KpiExpenses",
            6,
            It.Is<string>(json => HasAccounts(json, _jointId)),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    private static bool HasAccounts(string json, Guid accountId)
    {
        var config = JsonSerializer.Deserialize<WidgetConfigDto>(json);
        return config?.AccountIds is { } ids && ids.SequenceEqual(new[] { accountId });
    }

    private IndexModel CreateModel()
    {
        var httpContext = new DefaultHttpContext();
        var actionContext = new ActionContext(httpContext, new RouteData(), new PageActionDescriptor(), new ModelStateDictionary());
        return new IndexModel(_reportService.Object, _pivotService.Object, _context, _localizedEntityService.Object, _localizer.Object)
        {
            PageContext = new PageContext(actionContext),
            TempData = new TempDataDictionary(httpContext, Mock.Of<ITempDataProvider>())
        };
    }
}
