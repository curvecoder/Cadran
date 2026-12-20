using System.Reflection;
using System.Text.Json;
using System.Text.RegularExpressions;
using AwesomeAssertions;
using Cadran.Tests.Shared;
using Ledger.Features.Categories.Services;
using Xunit;

namespace Ledger.Tests.Localization;

public partial class LocalizationParityAndIntegrityTests
{
    private readonly string _projectDir;

    public LocalizationParityAndIntegrityTests()
    {
        _projectDir = FindProjectDir();
    }

    private static string FindProjectDir()
    => RepositoryPaths.Project("Ledger");

    private static Dictionary<string, string> LoadFlattenedLocale(string filePath)
    {
        var json = File.ReadAllText(filePath);
        using var doc = JsonDocument.Parse(json);
        var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        FlattenElement(doc.RootElement, string.Empty, result);
        return result;
    }

    private static void FlattenElement(JsonElement element, string prefix, Dictionary<string, string> target)
    {
        if (element.ValueKind != JsonValueKind.Object)
        {
            return;
        }

        foreach (var prop in element.EnumerateObject())
        {
            var key = string.IsNullOrEmpty(prefix) ? prop.Name : $"{prefix}.{prop.Name}";
            if (prop.Value.ValueKind == JsonValueKind.Object)
            {
                FlattenElement(prop.Value, key, target);
            }
            else if (prop.Value.ValueKind == JsonValueKind.String)
            {
                target[key] = prop.Value.GetString() ?? string.Empty;
            }
        }
    }

    private static readonly string[] RequiredLanguages = ["fr", "en", "es", "de"];

    [Fact]
    public void CategoryIconCatalog_WhenComparedToLocales_EveryIconHasKeywordsAndGroupInAllSupportedLanguages()
    {
        // Arrange
        var localesDir = Path.Combine(_projectDir, "Resources", "Locales");
        var locales = RequiredLanguages.ToDictionary(lang => lang, lang => LoadFlattenedLocale(Path.Combine(localesDir, $"{lang}.json")), StringComparer.Ordinal);

        // Act
        var missing = (
            from icon in CategoryIconCatalog.All
            from key in new[] { icon.KeywordsKey, icon.GroupLabelKey }
            from lang in RequiredLanguages
            where !locales[lang].TryGetValue(key, out var value) || string.IsNullOrWhiteSpace(value)
            select $"{lang}:{key}").ToList();

        // Assert
        missing.Should().BeEmpty("chaque icône du sélecteur doit être cherchable dans chaque langue");
    }

    [Fact]
    public void SupportedLocaleFiles_WhenCompared_ShouldHaveExactKeyParityAndNonEmptyValues()
    {
        var localesDir = Path.Combine(_projectDir, "Resources", "Locales");
        Directory.Exists(localesDir).Should().BeTrue("le répertoire Resources/Locales doit exister");

        var localeDicts = new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);

        foreach (var lang in RequiredLanguages)
        {
            var filePath = Path.Combine(localesDir, $"{lang}.json");
            File.Exists(filePath).Should().BeTrue($"{lang}.json doit exister dans Resources/Locales");
            localeDicts[lang] = LoadFlattenedLocale(filePath);
        }

        var frDict = localeDicts["fr"];

        foreach (var lang in RequiredLanguages)
        {
            var dict = localeDicts[lang];

            var missingKeys = frDict.Keys.Except(dict.Keys, StringComparer.OrdinalIgnoreCase).ToList();
            missingKeys.Should().BeEmpty($"toute clé présente dans fr.json doit également être traduite dans {lang}.json");

            var extraKeys = dict.Keys.Except(frDict.Keys, StringComparer.OrdinalIgnoreCase).ToList();
            extraKeys.Should().BeEmpty($"aucune clé superflue ne doit exister dans {lang}.json");

            var emptyValues = dict.Where(kv => string.IsNullOrWhiteSpace(kv.Value)).Select(kv => kv.Key).ToList();
            emptyValues.Should().BeEmpty($"aucune traduction dans {lang}.json ne doit être vide");
        }
    }

    [Fact]
    public void ScanLocalizerKeys_WhenComparedToLocales_KeysExistInAllSupportedLanguages()
    {
        var localesDir = Path.Combine(_projectDir, "Resources", "Locales");
        var localeDicts = RequiredLanguages.ToDictionary(
            lang => lang,
            lang => LoadFlattenedLocale(Path.Combine(localesDir, $"{lang}.json")),
            StringComparer.OrdinalIgnoreCase);

        var missingUsages = new List<string>();

        var files = Directory.EnumerateFiles(_projectDir, "*.*", SearchOption.AllDirectories)
            .Where(f => (f.EndsWith(".cs", StringComparison.OrdinalIgnoreCase) ||
                         f.EndsWith(".cshtml", StringComparison.OrdinalIgnoreCase)) &&
                        !f.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase) &&
                        !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase) &&
                        !f.Contains($"{Path.DirectorySeparatorChar}Migrations{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase));

        foreach (var file in files)
        {
            var content = File.ReadAllText(file);
            var matches = LocalizerKeyUsageRegex().Matches(content);
            var relativeFile = Path.GetRelativePath(_projectDir, file);

            foreach (Match match in matches)
            {
                var key = match.Groups["key"].Value;
                foreach (var lang in RequiredLanguages)
                {
                    if (!localeDicts[lang].ContainsKey(key))
                    {
                        missingUsages.Add($"{relativeFile}: '{key}' absent de {lang}.json");
                    }
                }
            }
        }

        missingUsages.Should().BeEmpty("chaque clé Localizer[\"...*\"] utilisée dans le code ou les vues doit exister dans toutes les langues");
    }

    [Fact]
    public void DisplayAttributes_WhenScanned_UseKeysPresentInAllSupportedLanguages()
    {
        // Arrange
        var localesDir = Path.Combine(_projectDir, "Resources", "Locales");
        var localeDicts = RequiredLanguages.ToDictionary(
            lang => lang,
            lang => LoadFlattenedLocale(Path.Combine(localesDir, $"{lang}.json")),
            StringComparer.OrdinalIgnoreCase);
        var members = typeof(Program).Assembly.GetTypes()
            .SelectMany(type => type.GetMembers(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly))
            .Where(member => member is PropertyInfo or FieldInfo);

        // Act
        var unknownNames = members
            .Select(member => (Member: $"{member.DeclaringType?.Name}.{member.Name}", Name: member.GetCustomAttribute<System.ComponentModel.DataAnnotations.DisplayAttribute>()?.Name))
            .Where(item => item.Name is not null && RequiredLanguages.Any(lang => !localeDicts[lang].ContainsKey(item.Name)))
            .Select(item => $"{item.Member} : « {item.Name} »")
            .ToList();

        // Assert
        unknownNames.Should().BeEmpty("le Name d'un attribut Display est une clé traduite par AddDataAnnotationsLocalization et repris dans les messages de validation et les badges ; un texte en dur s'afficherait tel quel dans toutes les langues");
    }

    [Fact]
    public void ValidationAttributes_WhenScanned_UseKeysPresentInAllSupportedLanguages()
    {
        // Arrange
        var localesDir = Path.Combine(_projectDir, "Resources", "Locales");
        var localeDicts = RequiredLanguages.ToDictionary(
            lang => lang,
            lang => LoadFlattenedLocale(Path.Combine(localesDir, $"{lang}.json")),
            StringComparer.OrdinalIgnoreCase);
        var properties = typeof(Program).Assembly.GetTypes()
            .SelectMany(type => type.GetProperties(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.DeclaredOnly));

        // Act
        var unknownMessages = properties
            .SelectMany(property => property.GetCustomAttributes(typeof(System.ComponentModel.DataAnnotations.ValidationAttribute), inherit: true)
                .Cast<System.ComponentModel.DataAnnotations.ValidationAttribute>()
                .Where(attribute => attribute.ErrorMessage is not null)
                .Select(attribute => (Property: $"{property.DeclaringType?.Name}.{property.Name}", Message: attribute.ErrorMessage ?? string.Empty)))
            .Where(item => RequiredLanguages.Any(lang => !localeDicts[lang].ContainsKey(item.Message)))
            .Select(item => $"{item.Property} : « {item.Message} »")
            .ToList();

        // Assert
        unknownMessages.Should().BeEmpty("les ErrorMessage des attributs de validation sont des clés traduites par AddDataAnnotationsLocalization ; un texte en dur s'afficherait tel quel dans toutes les langues");
    }

    [GeneratedRegex(@"(?:_localizer|Localizer|\blocalizer)\[""(?<key>[^""{}$]+)""\s*[\],]", RegexOptions.ExplicitCapture, matchTimeoutMilliseconds: 2000)]
    private static partial Regex LocalizerKeyUsageRegex();
}
