using JobTracker.Domain.Entities;

namespace JobTracker.Application.Models;

public class ImportDuplicate
{
    public int Index { get; set; }
    public ImportedApplication Item { get; set; } = new();
    public JobApplication? Existing { get; set; }
    public List<ImportFieldDifference> Differences { get; set; } = new();
}
