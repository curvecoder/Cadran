using System.Globalization;

namespace Ledger.Tests.Fixtures;

/// <summary>
/// Passe l'interface dans une langue le temps d'un test, puis rétablit la précédente.
/// La culture suit le contexte asynchrone du test : elle ne déborde pas sur les tests exécutés en parallèle.
/// </summary>
internal sealed class UiCultureScope : IDisposable
{
    private readonly CultureInfo _previousCulture = CultureInfo.CurrentUICulture;

    public UiCultureScope(string culture) => CultureInfo.CurrentUICulture = new CultureInfo(culture);

    public void Dispose() => CultureInfo.CurrentUICulture = _previousCulture;
}
