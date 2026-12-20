using System.Collections.Concurrent;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Playwright;

namespace Ledger.Tests.E2E.Infrastructure.Coverage;

/// <summary>
/// Mesure, par le profileur de Chromium, quelles lignes des scripts de l'application les tests E2E exécutent.
/// </summary>
/// <param name="scriptsRoot">Dossier <c>wwwroot</c> de l'application, d'où les adresses des scripts sont résolues.</param>
public sealed partial class JsCoverageRecorder(string scriptsRoot)
{
    /// <summary>
    /// Variable d'environnement qui active la mesure et donne le chemin du rapport lcov à écrire.
    /// </summary>
    public const string OutputPathVariable = "CADRAN_E2E_JS_COVERAGE";

    // Seuls les scripts propres à l'application sont mesurés : les bibliothèques de wwwroot/lib ne sont pas notre code.
    private const string ApplicationScriptsPath = "/js/";

    private readonly LineCoverageReport _report = new();
    private readonly ConcurrentDictionary<IPage, ICDPSession> _sessions = new();
    private readonly ConcurrentDictionary<string, string> _sources = new(StringComparer.Ordinal);

    /// <summary>
    /// Démarre la mesure sur une page encore vierge, avant que ses scripts ne soient chargés.
    /// </summary>
    /// <param name="page">Page à mesurer.</param>
    public async Task StartAsync(IPage page)
    {
        ArgumentNullException.ThrowIfNull(page);

        var session = await page.Context.NewCDPSessionAsync(page).ConfigureAwait(false);
        await session.SendAsync("Profiler.enable").ConfigureAwait(false);
        await session.SendAsync("Profiler.startPreciseCoverage", new Dictionary<string, object>(StringComparer.Ordinal)
        {
            ["callCount"] = true,
            ["detailed"] = true
        }).ConfigureAwait(false);
        _sessions[page] = session;
    }

    /// <summary>
    /// Relève la couverture accumulée par la page depuis <see cref="StartAsync"/> et l'ajoute au rapport.
    /// </summary>
    /// <param name="page">Page dont la mesure a été démarrée, encore ouverte.</param>
    public async Task CollectAsync(IPage page)
    {
        ArgumentNullException.ThrowIfNull(page);

        if (!_sessions.TryRemove(page, out var session) || page.IsClosed)
        {
            return;
        }

        try
        {
            var coverage = await session.SendAsync("Profiler.takePreciseCoverage").ConfigureAwait(false);
            if (coverage is { } result && result.TryGetProperty("result", out var scripts))
            {
                AddScripts(scripts);
            }
        }
        finally
        {
            await session.DetachAsync().ConfigureAwait(false);
        }
    }

    /// <summary>
    /// Rapport lcov de toutes les pages relevées.
    /// </summary>
    /// <returns>Le texte lcov, vide si aucun script de l'application n'a été mesuré.</returns>
    public string ToLcov() => _report.ToLcov();

    private void AddScripts(JsonElement scripts)
    {
        foreach (var script in scripts.EnumerateArray())
        {
            var filePath = ResolveScriptFile(script.GetProperty("url").GetString());
            if (filePath is null)
            {
                continue;
            }

            var source = _sources.GetOrAdd(filePath, File.ReadAllText);
            _report.Add(filePath, ScriptLineCoverageCalculator.Calculate(source, ReadRanges(script)));
        }
    }

    private string? ResolveScriptFile(string? url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri)
            || !uri.AbsolutePath.StartsWith(ApplicationScriptsPath, StringComparison.Ordinal))
        {
            return null;
        }

        var relativePath = Uri.UnescapeDataString(uri.AbsolutePath.TrimStart('/')).Replace('/', Path.DirectorySeparatorChar);
        var filePath = Path.GetFullPath(Path.Combine(scriptsRoot, relativePath));
        if (File.Exists(filePath))
        {
            return filePath;
        }

        var unfingerprintedPath = FingerprintPattern().Replace(filePath, "${name}${extension}");
        return File.Exists(unfingerprintedPath) ? unfingerprintedPath : null;
    }

    // MapStaticAssets sert les scripts sous un nom à empreinte (site.xtxxf3hu2r.js) : le fichier source est site.js.
    [GeneratedRegex(@"^(?<name>.*)\.[a-z0-9]{6,}(?<extension>\.js)$", RegexOptions.CultureInvariant | RegexOptions.ExplicitCapture, matchTimeoutMilliseconds: 1000)]
    private static partial Regex FingerprintPattern();

    private static List<CoverageRange> ReadRanges(JsonElement script) =>
    [
        .. script.GetProperty("functions").EnumerateArray()
            .SelectMany(function => function.GetProperty("ranges").EnumerateArray())
            .Select(range => new CoverageRange(
                range.GetProperty("startOffset").GetInt32(),
                range.GetProperty("endOffset").GetInt32(),
                range.GetProperty("count").GetInt32()))
    ];
}
