using System.Globalization;

namespace PayLedger.Web.Formatting;

/// <summary>
/// The ONE place that turns cents into "R 1 234.56" and user input back into cents.
/// Every page uses this, so a format change happens here only.
/// </summary>
public static class Money
{
    private static readonly NumberFormatInfo RandFormat = new()
    {
        NumberGroupSeparator = " ",   // South African style: R 12 000.00
        NumberDecimalSeparator = ".",
        NumberGroupSizes = [3]
    };

    /// <summary>15000 -> "R 150.00"</summary>
    public static string Format(long cents)
    {
        var text = "R " + (Math.Abs(cents) / 100m).ToString("N2", RandFormat);
        return cents < 0 ? "− " + text : text;
    }

    /// <summary>15000 -> "+ R 150.00", -15000 -> "− R 150.00"</summary>
    public static string FormatSigned(long cents) =>
        cents switch
        {
            > 0 => "+ " + Format(cents),
            < 0 => "− " + Format(-cents),
            _   => Format(0)            // zero has no sign: "R 0.00"
        };

    /// <summary>"150", "150.5", "1 000,25" -> cents. False if it isn't a valid rand amount.</summary>
    public static bool TryParse(string? input, out long cents)
    {
        cents = 0;
        if (string.IsNullOrWhiteSpace(input)) return false;

        var cleaned = input.Replace("R", "", StringComparison.OrdinalIgnoreCase)
                           .Replace(" ", "")
                           .Replace(",", ".")
                           .Trim();

        if (!decimal.TryParse(cleaned, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var rands))
            return false;

        if (decimal.Round(rands, 2) != rands) return false;   // no fractions of a cent

        cents = (long)(rands * 100);
        return cents > 0;
    }
}
