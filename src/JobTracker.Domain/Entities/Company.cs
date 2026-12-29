namespace JobTracker.Domain.Entities;

public class Company
{
    public int Id { get; private set; }

    public string Name { get; private set; } = string.Empty;

    public string NormalizedName { get; private set; } = string.Empty;

    public string? Website { get; private set; }

    private Company()
    {
    }

    public Company(string name, string? website = null)
    {
        var normalizedName = TextNormalizer.Normalize(name);
        if (normalizedName.Length == 0)
        {
            throw new ArgumentException("Company name is required.", nameof(name));
        }

        Name = name.Trim();
        NormalizedName = normalizedName;
        Website = string.IsNullOrWhiteSpace(website) ? null : website.Trim();
    }

    // Used by repositories and test fakes to apply the store-generated id.
    public void AssignId(int id)
    {
        if (id <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(id), "Company id must be positive.");
        }

        if (Id != 0)
        {
            throw new InvalidOperationException("Company id is already assigned.");
        }

        Id = id;
    }
}
