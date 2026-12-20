using AwesomeAssertions;
using Ledger.Tests.E2E.Infrastructure.Coverage;

namespace Ledger.Tests.E2E.Tests.Coverage;

/// <summary>
/// Conversion de la couverture par blocs de V8 en couverture par ligne, transmise à SonarQube au format lcov.
/// </summary>
public sealed class ScriptLineCoverageCalculatorTests
{
    private const string Source =
        "function run(flag) {\r\n" +
        "    // commentaire\r\n" +
        "    if (flag) {\r\n" +
        "        go();\r\n" +
        "    }\r\n" +
        "\r\n" +
        "    done();\r\n" +
        "}\r\n";

    [Fact]
    public void Calculate_WhenNestedBlockWasNotExecuted_ReportsItsLinesAsUncovered()
    {
        // Arrange
        var blockStart = Source.IndexOf('{', Source.IndexOf("if (flag)", StringComparison.Ordinal));
        var blockEnd = Source.IndexOf('}', blockStart) + 1;
        var ranges = new[]
        {
            new CoverageRange(0, Source.Length, 1),
            new CoverageRange(blockStart, blockEnd, 0)
        };

        // Act
        var lines = ScriptLineCoverageCalculator.Calculate(Source, ranges);

        // Assert
        lines.Should().BeEquivalentTo(new Dictionary<int, int>
        {
            [1] = 1,
            [3] = 1,
            [4] = 0,
            [5] = 0,
            [7] = 1,
            [8] = 1
        });
    }

    [Fact]
    public void Calculate_WhenNoRangeCoversLine_ReportsItAsUncovered()
    {
        // Arrange
        const string source = "var a = 1;\nvar b = 2;\n";

        // Act
        var lines = ScriptLineCoverageCalculator.Calculate(source, [new CoverageRange(0, 11, 3)]);

        // Assert
        lines.Should().BeEquivalentTo(new Dictionary<int, int> { [1] = 3, [2] = 0 });
    }

    [Fact]
    public void Calculate_WhenOnlyElseBranchRan_ReportsElseLineAsCovered()
    {
        // Arrange
        const string source = "if (flag) {\n    a();\n} else {\n    b();\n}\n";
        var thenStart = source.IndexOf('{', StringComparison.Ordinal);
        var thenEnd = source.IndexOf('}', StringComparison.Ordinal) + 1;
        var elseStart = source.LastIndexOf('{');
        var elseEnd = source.LastIndexOf('}') + 1;
        var ranges = new[]
        {
            new CoverageRange(0, source.Length, 1),
            new CoverageRange(thenStart, thenEnd, 0),
            new CoverageRange(elseStart, elseEnd, 1)
        };

        // Act
        var lines = ScriptLineCoverageCalculator.Calculate(source, ranges);

        // Assert
        lines.Should().BeEquivalentTo(new Dictionary<int, int> { [1] = 1, [2] = 0, [3] = 1, [4] = 1, [5] = 1 });
    }

    [Fact]
    public void Calculate_WhenLinesAreBlockCommentsAndRangeExceedsSource_SkipsCommentsAndClampsRange()
    {
        // Arrange
        const string source = "/**\n * doc\n */\nrun();";

        // Act
        var lines = ScriptLineCoverageCalculator.Calculate(source, [new CoverageRange(-5, source.Length + 50, 2)]);

        // Assert
        lines.Should().BeEquivalentTo(new Dictionary<int, int> { [4] = 2 });
    }
}
