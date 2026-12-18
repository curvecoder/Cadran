using AwesomeAssertions;
using Ledger.Features.RulesEngine.Services;

namespace Ledger.Tests.RulesEngine;

public sealed class QuickRulePatternParserTests
{
    [Theory]
    [InlineData("(?i)CARREFOUR", QuickRuleMatchType.Contains, "CARREFOUR")]
    [InlineData("(?i)^SNCF", QuickRuleMatchType.StartsWith, "SNCF")]
    [InlineData("(?i)AMAZON$", QuickRuleMatchType.EndsWith, "AMAZON")]
    [InlineData("(?i)^NETFLIX$", QuickRuleMatchType.Exact, "NETFLIX")]
    [InlineData("(?i)CARTE .*AUCHAN", QuickRuleMatchType.Contains, "CARTE *AUCHAN")]
    [InlineData("(?i)A.B", QuickRuleMatchType.Contains, "A?B")]
    [InlineData(@"(?i)PRLV\.SEPA \(EDF\)", QuickRuleMatchType.Contains, "PRLV.SEPA (EDF)")]
    [InlineData("BOULANGERIE", QuickRuleMatchType.Contains, "BOULANGERIE")]
    public void Parse_WhenPatternWasBuiltFromKeyword_ReturnsKeywordAndMatchType(string pattern, QuickRuleMatchType expectedType, string expectedKeyword)
    {
        var result = QuickRulePatternParser.Parse(pattern);

        result.MatchType.Should().Be(expectedType);
        result.Keyword.Should().Be(expectedKeyword);
    }

    [Theory]
    [InlineData("^(EDF|ENGIE)")]
    [InlineData("AUCHAN*")]
    [InlineData(@"(?i)CB\d+")]
    [InlineData(@"(?i)PROMO\*")]
    [InlineData("(?i)REMISE 10%")]
    [InlineData("(?i)")]
    public void Parse_WhenPatternCannotBeExpressedAsKeyword_ReturnsRawRegex(string pattern)
    {
        var result = QuickRulePatternParser.Parse(pattern);

        result.MatchType.Should().Be(QuickRuleMatchType.Regex);
        result.Keyword.Should().Be(pattern);
    }
}
