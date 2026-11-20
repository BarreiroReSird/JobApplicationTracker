using JobTracker.Domain.Enums;

namespace JobTracker.Application.Models;

public class ApplicationStatistics
{
    public int TotalApplications { get; set; }
    public int RejectedCount { get; set; }
    public int InterviewCount { get; set; }
    public int OfferCount { get; set; }
    public double AverageResponseDays { get; set; }
    public double ResponseRate { get; set; }
    public double InterviewRate { get; set; }
    public List<StatusCount> StatusCounts { get; set; } = new();
    public List<NameCount> TopSources { get; set; } = new();
    public List<NameCount> TopTechTags { get; set; } = new();
}

public class StatusCount
{
    public ApplicationStatus Status { get; set; }
    public int Count { get; set; }
}

public class NameCount
{
    public string Name { get; set; } = string.Empty;
    public int Count { get; set; }
}
