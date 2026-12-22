namespace JobTracker.Application.Models;

public class ImportFieldDifference
{
    public string Field { get; set; } = string.Empty;
    public string CurrentValue { get; set; } = string.Empty;
    public string ImportedValue { get; set; } = string.Empty;
}
