using JobTracker.Domain.Entities;

namespace JobTracker.UnitTests;

public class CompanyTests
{
    [Fact]
    public void Constructor_NormalizesName()
    {
        var company = new Company("  São   Paulo  ");

        Assert.Equal("São   Paulo", company.Name);
        Assert.Equal("sao paulo", company.NormalizedName);
    }

    [Fact]
    public void Constructor_EmptyName_Throws()
    {
        Assert.Throws<ArgumentException>(() => new Company("   "));
    }

    [Fact]
    public void Constructor_Website_StoresTrimmedValue()
    {
        var company = new Company("Acme", "  https://example.com  ");

        Assert.Equal("https://example.com", company.Website);
    }

    [Fact]
    public void AssignId_Once_SetsId()
    {
        var company = new Company("Acme");

        company.AssignId(7);

        Assert.Equal(7, company.Id);
    }

    [Fact]
    public void AssignId_Twice_Throws()
    {
        var company = new Company("Acme");
        company.AssignId(7);

        Assert.Throws<InvalidOperationException>(() => company.AssignId(8));
    }
}
