using AwesomeAssertions;
using Ledger.Tests.E2E.Infrastructure.Coverage;

namespace Ledger.Tests.E2E.Tests.Coverage;

/// <summary>
/// Cumul de la couverture par ligne des scripts et écriture du rapport lcov lu par SonarQube.
/// </summary>
public sealed class LineCoverageReportTests
{
    [Fact]
    public void ToLcov_WhenSameFileIsAddedTwice_SumsHitsPerLine()
    {
        // Arrange
        var report = new LineCoverageReport();
        report.Add("D:/repo/b.js", new Dictionary<int, int> { [1] = 1, [2] = 0 });
        report.Add("D:/repo/b.js", new Dictionary<int, int> { [2] = 2, [3] = 0 });
        report.Add("D:/repo/a.js", new Dictionary<int, int> { [1] = 0 });

        // Act
        var lcov = report.ToLcov();

        // Assert
        lcov.Should().Be(
            "TN:\nSF:D:/repo/a.js\nDA:1,0\nLF:1\nLH:0\nend_of_record\n" +
            "TN:\nSF:D:/repo/b.js\nDA:1,1\nDA:2,2\nDA:3,0\nLF:3\nLH:2\nend_of_record\n");
    }

    [Fact]
    public void ToLcov_WhenNothingWasAdded_ReturnsEmptyText()
    {
        // Arrange
        var report = new LineCoverageReport();

        // Act
        var lcov = report.ToLcov();

        // Assert
        lcov.Should().BeEmpty();
    }
}
