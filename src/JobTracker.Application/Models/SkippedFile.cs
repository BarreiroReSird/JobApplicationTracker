namespace JobTracker.Application.Models;

public class SkippedFile
{
    public string FileName { get; set; } = string.Empty;
    public string Reason { get; set; } = string.Empty;
}
