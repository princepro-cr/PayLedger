using PayLedger.Web.Formatting;
using Shouldly;

namespace PayLedger.Web.Tests.Formatting;

// Money.cs is the ONE place that turns cents into text and text into cents.
// If these pass, every amount on every screen is shown and read correctly.
public class MoneyTests
{
    [Theory]
    [InlineData(0, "R 0.00")]
    [InlineData(5, "R 0.05")]
    [InlineData(15_000, "R 150.00")]
    [InlineData(345_000, "R 3 450.00")]        // space as thousands separator
    [InlineData(5_000_000, "R 50 000.00")]
    [InlineData(-32_020, "− R 320.20")]
    public void Format_shows_rands_with_two_decimals(long cents, string expected) =>
        Money.Format(cents).ShouldBe(expected);

    [Theory]
    [InlineData(15_000, "+ R 150.00")]
    [InlineData(-15_000, "− R 150.00")]
    [InlineData(0, "R 0.00")]                  // zero gets no sign
    public void FormatSigned_adds_plus_or_minus(long cents, string expected) =>
        Money.FormatSigned(cents).ShouldBe(expected);

    [Theory]
    [InlineData("150", 15_000)]
    [InlineData("150.5", 15_050)]
    [InlineData("150,50", 15_050)]             // comma works as a decimal point
    [InlineData("R 1 000", 100_000)]           // "R" and spaces are ignored
    [InlineData("0.01", 1)]
    public void TryParse_reads_valid_amounts_as_cents(string input, long expectedCents)
    {
        Money.TryParse(input, out var cents).ShouldBeTrue();
        cents.ShouldBe(expectedCents);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("abc")]
    [InlineData("0")]
    [InlineData("-5")]
    [InlineData("1.005")]                      // fractions of a cent are not allowed
    public void TryParse_rejects_invalid_amounts(string? input) =>
        Money.TryParse(input, out _).ShouldBeFalse();
}
