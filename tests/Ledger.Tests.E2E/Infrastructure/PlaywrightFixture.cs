using Cadran.Tests.Shared;
using Ledger.Tests.E2E.Infrastructure.Coverage;
using Microsoft.Playwright;

namespace Ledger.Tests.E2E.Infrastructure;

/// <summary>
/// Fixture partagée gérant le cycle de vie de l'instance Playwright et du navigateur Chromium.
/// </summary>
public sealed class PlaywrightFixture : IAsyncLifetime
{
    private IPlaywright? _playwright;
    private IBrowser? _browser;

    // La mesure ralentit les scripts : seul verify.ps1 l'active, en donnant le chemin du rapport à écrire.
    private readonly string? _coverageOutputPath = Environment.GetEnvironmentVariable(JsCoverageRecorder.OutputPathVariable);
    private readonly JsCoverageRecorder _coverage = new(Path.Combine(RepositoryPaths.Project("Ledger"), "wwwroot"));

    /// <summary>
    /// Initialise le moteur Playwright et démarre le navigateur Chromium en mode headless.
    /// </summary>
    public async Task InitializeAsync()
    {
        PlaywrightBrowserInstaller.EnsureChromiumInstalled();

        _playwright = await Playwright.CreateAsync().ConfigureAwait(false);
        _browser = await _playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions
        {
            Headless = true
        }).ConfigureAwait(false);
    }

    /// <summary>
    /// Crée une nouvelle page dans un contexte de navigation isolé avec des dimensions standardisées.
    /// </summary>
    public async Task<IPage> CreatePageAsync()
    {
        if (_browser is null)
        {
            throw new InvalidOperationException("Le navigateur Playwright n'est pas initialisé.");
        }

        var context = await _browser.NewContextAsync(new BrowserNewContextOptions
        {
            ViewportSize = new ViewportSize { Width = 1280, Height = 720 },
            IgnoreHTTPSErrors = true,
            // Bootstrap active scroll-behavior: smooth sauf si l'utilisateur réduit les animations. Avec le défilement fluide,
            // Playwright clique pendant que la page défile encore vers un élément hors écran : le clic tombe sur un bloc
            // voisin et chaque nouvel essai relance un défilement, jusqu'au délai de 30 s.
            ReducedMotion = ReducedMotion.Reduce
        }).ConfigureAwait(false);

        var page = await context.NewPageAsync().ConfigureAwait(false);
        if (_coverageOutputPath is not null)
        {
            await _coverage.StartAsync(page).ConfigureAwait(false);
        }

        return page;
    }

    /// <summary>
    /// Ferme une page créée par <see cref="CreatePageAsync"/> et son contexte, après avoir relevé sa couverture.
    /// </summary>
    /// <param name="page">Page à fermer.</param>
    public async Task ClosePageAsync(IPage page)
    {
        ArgumentNullException.ThrowIfNull(page);

        var context = page.Context;
        try
        {
            await _coverage.CollectAsync(page).ConfigureAwait(false);
        }
        finally
        {
            await page.CloseAsync().ConfigureAwait(false);
            await context.CloseAsync().ConfigureAwait(false);
        }
    }

    /// <summary>
    /// Libère les ressources du navigateur et du pilote Playwright.
    /// </summary>
    public async Task DisposeAsync()
    {
        if (_browser is not null)
        {
            await _browser.DisposeAsync().ConfigureAwait(false);
            _browser = null;
        }

        _playwright?.Dispose();
        _playwright = null;

        // Le rapport est déjà en mémoire : l'écrire après la libération du navigateur évite qu'une erreur d'écriture
        // laisse des processus Chromium orphelins. L'erreur, elle, fait échouer la suite : un rapport perdu doit se voir.
        if (_coverageOutputPath is not null)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(_coverageOutputPath)) ?? ".");
            await File.WriteAllTextAsync(_coverageOutputPath, _coverage.ToLcov()).ConfigureAwait(false);
        }
    }
}
