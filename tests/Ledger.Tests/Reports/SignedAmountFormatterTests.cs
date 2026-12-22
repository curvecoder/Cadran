using System.Globalization;
using AwesomeAssertions;
using Ledger.Features.Reports.Services;

namespace Ledger.Tests.Reports;

public sealed class SignedAmountFormatterTests
{
    private static readonly CultureInfo French = CultureInfo.GetCultureInfo("fr-FR");

    [Theory]
    [InlineData(12.5, "+ 12,50")]
    [InlineData(-12.5, "- 12,50")]
    [InlineData(0, "0,00")]
    public void Format_WithSignedValue_UsesTheSignOfTheValueAndNoneForZero(double value, string expected)
    {
        // Arrange
        var amount = (decimal)value;

        // Act
        var text = SignedAmountFormatter.Format(amount, "N2", French);

        // Assert
        text.Should().Be(expected);
    }

    [Theory]
    [InlineData(true, 12.5, "+ 12,50")]
    [InlineData(false, 12.5, "- 12,50")]
    [InlineData(false, 0, "0,00")]
    [InlineData(true, 0, "0,00")]
    public void Format_WithFlowDirection_UsesTheDirectionSignAndNoneForZero(bool isCredit, double value, string expected)
    {
        // Arrange
        var amount = (decimal)value;

        // Act
        var text = SignedAmountFormatter.Format(isCredit, amount, "N2", French);

        // Assert
        text.Should().Be(expected);
    }
}
