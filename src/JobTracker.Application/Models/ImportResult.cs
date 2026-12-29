namespace JobTracker.Application.Models;

public class ImportResult
{
    public int Imported { get; set; }
    public int Updated { get; set; }
    public int Duplicates { get; set; }
    public int Invalid { get; set; }
    public List<ImportIssue> Issues { get; } = new();
}
