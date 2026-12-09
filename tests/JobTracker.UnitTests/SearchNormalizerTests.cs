using JobTracker.Application.Services;

namespace JobTracker.UnitTests;

public class SearchNormalizerTests
{
    [Fact]
    public void Normalize_RemovesAccentsCaseAndWhitespace()
    {
        Assert.Equal("saopaulo2026", SearchNormalizer.Normalize("São Paulo 2026"));
    }

    [Fact]
    public void Normalize_KeepsLettersAndDigits()
    {
        Assert.Equal("acme123", SearchNormalizer.Normalize(" ACME 123 "));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Normalize_EmptyInput_ReturnsEmpty(string? value)
    {
        Assert.Equal(string.Empty, SearchNormalizer.Normalize(value));
    }
}
