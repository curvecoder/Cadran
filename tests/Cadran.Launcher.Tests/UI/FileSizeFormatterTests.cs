using System.Globalization;
using AwesomeAssertions;
using Cadran.Launcher.UI;
using LocaleForge.Localization;

namespace Cadran.Launcher.Tests.UI;

public sealed class FileSizeFormatterTests
{
    private static readonly string LocalesDirectory = Path.Combine(AppContext.BaseDirectory, "Resources", "Locales");

    [Theory]
    [InlineData("en", 1420000L, "1.35 MB")]
    [InlineData("en", 2048L, "2.0 KB")]
    [InlineData("en", 5L, "5 bytes")]
    [InlineData("fr", 1420000L, "1,35 Mo")]
    [InlineData("fr", 2048L, "2,0 Ko")]
    [InlineData("fr", 5L, "5 octets")]
    [InlineData("de", 1420000L, "1,35 MB")]
    [InlineData("es", 5L, "5 bytes")]
    public void Format_WhenCultureIsSet_ReturnsSizeWithThatLanguageUnit(string culture, long bytes, string expected)
    {
        var formatted = RunInCulture(culture, () => new FileSizeFormatter(new JsonStringLocalizer(LocalesDirectory)).Format(bytes));

        formatted.Should().Be(expected);
    }

    // La langue est fixée sur un thread dédié pour ne pas modifier la culture des autres tests exécutés en parallèle.
    private static string RunInCulture(string culture, Func<string> action)
    {
        var result = string.Empty;
        var thread = new Thread(() =>
        {
            CultureInfo.CurrentCulture = new CultureInfo(culture);
            CultureInfo.CurrentUICulture = new CultureInfo(culture);
            result = action();
        });
        thread.Start();
        thread.Join();
        return result;
    }
}
