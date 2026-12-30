using System.Globalization;
using JobTracker.Application.Services;

namespace JobTracker.UnitTests;

public class SalaryRangeParserTests
{
    [Theory]
    [InlineData("2000-3000€", 2000, 3000)]
    [InlineData("2.500 €", 2500, 2500)]
    [InlineData("€ 1.800 - 2.400", 1800, 2400)]
    [InlineData("2000 a 3000 €", 2000, 3000)]
    [InlineData("2,5k", 2500, 2500)]
    [InlineData("9k - 10k", 9000, 10000)]
    public void Parse_CommonFormats_ReturnsMinMaxAndMidpoint(string text, decimal min, decimal max)
    {
        var result = SalaryRangeParser.Parse(text);

        Assert.NotNull(result);
        Assert.Equal(min, result!.Value.Min);
        Assert.Equal(max, result.Value.Max);
        Assert.Equal((min + max) / 2m, result.Value.Midpoint);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("a combinar")]
    [InlineData("€")]
    [InlineData("sob consulta")]
    public void Parse_InvalidOrEmptyText_ReturnsNull(string? text)
    {
        Assert.Null(SalaryRangeParser.Parse(text));
    }

    [Fact]
    public void Parse_NoNumbers_ReturnsNull()
    {
        Assert.Null(SalaryRangeParser.Parse("Negotiable"));
    }

    [Theory]
    [InlineData("12000-14000", "12000", "14000")]
    [InlineData("40000", "40000", "40000")]
    [InlineData("35k - 45k", "35000", "45000")]
    [InlineData("45 K", "45000", "45000")]
    public void Parse_Above10k_DividesWholeRangeBy14(string text, string minRaw, string maxRaw)
    {
        var result = SalaryRangeParser.Parse(text);

        Assert.NotNull(result);
        Assert.Equal(decimal.Parse(minRaw, CultureInfo.InvariantCulture) / 14m, result!.Value.Min);
        Assert.Equal(decimal.Parse(maxRaw, CultureInfo.InvariantCulture) / 14m, result.Value.Max);
    }

    [Fact]
    public void Parse_InvertedRange_UsesMinAndMaxRegardlessOfOrder()
    {
        var result = SalaryRangeParser.Parse("3000-2000");

        Assert.NotNull(result);
        Assert.Equal(2000, result!.Value.Min);
        Assert.Equal(3000, result.Value.Max);
    }
}
