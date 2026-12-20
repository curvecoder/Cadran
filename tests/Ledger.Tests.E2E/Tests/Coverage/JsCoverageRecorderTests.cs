using System.Text.RegularExpressions;
using AwesomeAssertions;
using Cadran.Tests.Shared;
using Ledger.Tests.E2E.Infrastructure;
using Ledger.Tests.E2E.Infrastructure.Coverage;
using Ledger.Tests.E2E.Pages;
using Microsoft.Playwright;

namespace Ledger.Tests.E2E.Tests.Coverage;

/// <summary>
/// Mesure de la couverture des scripts de l'application dans un vrai navigateur, transmise à SonarQube par verify.ps1.
/// </summary>
[Collection(E2ETestCollection.Name)]
public sealed class JsCoverageRecorderTests(AppWebTestFixture webFixture, PlaywrightFixture playwrightFixture)
    : E2ETestBase(webFixture, playwrightFixture)
{
    private static readonly string ScriptsRoot = Path.Combine(RepositoryPaths.Project("Ledger"), "wwwroot");

    [Fact]
    public async Task CollectAsync_WhenPageRunsLayoutScripts_ReportsExecutedLinesOfApplicationScriptsOnly()
    {
        // Arrange
        var recorder = new JsCoverageRecorder(ScriptsRoot);
        var page = await CreateUnmeasuredPageAsync();
        try
        {
            await recorder.StartAsync(page);
            await new LoginPage(page).NavigateAsync(BaseUrl);

            // Act
            await recorder.CollectAsync(page);
        }
        finally
        {
            await page.Context.CloseAsync();
        }

        // Assert
        var lcov = recorder.ToLcov();
        lcov.Should().Contain($"SF:{Path.Combine(ScriptsRoot, "js", "operations-return.js")}\n");
        lcov.Should().NotContain(Path.Combine(ScriptsRoot, "lib"));
        lcov.Should().MatchRegex(@"\nLH:[1-9]");
    }

    [Fact]
    public async Task CollectAsync_WhenPageLoadsTwice_CountsTopLevelLineOfBothLoads()
    {
        // Arrange
        var recorder = new JsCoverageRecorder(ScriptsRoot);
        var page = await CreateUnmeasuredPageAsync();
        var loginPage = new LoginPage(page);
        try
        {
            await recorder.StartAsync(page);
            await loginPage.NavigateAsync(BaseUrl);
            await loginPage.NavigateAsync(BaseUrl);

            // Act
            await recorder.CollectAsync(page);
        }
        finally
        {
            await page.Context.CloseAsync();
        }

        // Assert : la ligne 7 de operations-return.js est une déclaration exécutée à chaque chargement du script.
        var record = recorder.ToLcov()
            .Split("end_of_record")
            .Single(entry => entry.Contains("operations-return.js", StringComparison.Ordinal));
        var hits = Regex.Match(record, @"DA:7,(?<hits>\d+)", RegexOptions.ExplicitCapture, TimeSpan.FromSeconds(1)).Groups["hits"].Value;
        int.Parse(hits, System.Globalization.CultureInfo.InvariantCulture).Should().Be(2);
    }

    // La page de E2ETestBase est déjà mesurée par la fixture quand verify.ps1 l'active : une seconde mesure sur la même
    // page remettrait ses compteurs à zéro. Ces tests mesurent donc une page à part, dans un contexte à part.
    private async Task<IPage> CreateUnmeasuredPageAsync()
    {
        var browser = Page.Context.Browser ?? throw new InvalidOperationException("Le contexte de la page de test n'a pas de navigateur.");
        var context = await browser.NewContextAsync(new BrowserNewContextOptions { ReducedMotion = ReducedMotion.Reduce });
        return await context.NewPageAsync();
    }
}
