using Cadran.Tests.Shared;
using Ledger.Infrastructure.Configuration;
using Microsoft.Extensions.Localization;

namespace Ledger.Tests.Fixtures;

/// <summary>
/// Traducteur lisant les vrais fichiers de langue de l'application : les tests vérifient ainsi les textes affichés.
/// </summary>
internal static class AppLocales
{
    public static IStringLocalizer Localizer { get; } =
        new JsonStringLocalizer(Path.Combine(RepositoryPaths.Project("Ledger"), "Resources", "Locales"));
}
