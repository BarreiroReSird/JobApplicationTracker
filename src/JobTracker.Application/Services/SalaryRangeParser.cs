using System.Globalization;
using System.Text.RegularExpressions;

namespace JobTracker.Application.Services;

public readonly record struct ParsedSalary(decimal Min, decimal Max)
{
    public decimal Midpoint => (Min + Max) / 2m;
}

public static class SalaryRangeParser
{
    private static readonly Regex NumberRegex =
        new(@"\d+(?:[.,]\d+)*\s?[kK]?", RegexOptions.Compiled);

    private static readonly Regex ThousandsCommaRegex = new(@",\d{3}$", RegexOptions.Compiled);
    private static readonly Regex ThousandsDotRegex = new(@"(\.\d{3})+$", RegexOptions.Compiled);

    public static ParsedSalary? Parse(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        var values = new List<decimal>();
        foreach (Match match in NumberRegex.Matches(text))
        {
            if (TryParseNumber(match.Value, out var value) && value >= 100)
            {
                values.Add(value);
            }
        }

        if (values.Count == 0)
        {
            return null;
        }

        var min = values.Min();
        var max = values.Max();

        // Ranges above 10k are treated as annual figures and normalized by 14.
        if (max > 10000m)
        {
            min /= 14m;
            max /= 14m;
        }

        return new ParsedSalary(min, max);
    }

    private static bool TryParseNumber(string raw, out decimal value)
    {
        value = 0;
        var s = raw.Trim();
        var multiplier = 1m;
        if (s.EndsWith('k') || s.EndsWith('K'))
        {
            multiplier = 1000m;
            s = s[..^1].TrimEnd();
        }

        if (s.Length == 0)
        {
            return false;
        }

        var normalized = NormalizeSeparators(s);
        if (normalized == null)
        {
            return false;
        }

        if (!decimal.TryParse(normalized, NumberStyles.Number, CultureInfo.InvariantCulture, out value))
        {
            return false;
        }

        value *= multiplier;
        return true;
    }

    private static string? NormalizeSeparators(string s)
    {
        var lastDot = s.LastIndexOf('.');
        var lastComma = s.LastIndexOf(',');

        if (lastDot >= 0 && lastComma >= 0)
        {
            // Both separators: the rightmost one is the decimal separator.
            return lastComma > lastDot
                ? s.Replace(".", string.Empty).Replace(',', '.')
                : s.Replace(",", string.Empty);
        }

        if (lastComma >= 0)
        {
            // A single trailing ",500"-style group is a thousands separator; otherwise decimal comma.
            return s.Count(c => c == ',') == 1 && ThousandsCommaRegex.IsMatch(s)
                ? s.Replace(",", string.Empty)
                : s.Replace(',', '.');
        }

        if (lastDot >= 0)
        {
            // Dots in groups of three are thousands separators; otherwise decimal point.
            return ThousandsDotRegex.IsMatch(s) ? s.Replace(".", string.Empty) : s;
        }

        return s;
    }
}
