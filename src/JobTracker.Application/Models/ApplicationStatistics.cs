using JobTracker.Domain.Enums;

namespace JobTracker.Application.Models;

public class ApplicationStatistics
{
    public int TotalApplications { get; set; }
    public int RejectedCount { get; set; }
    public int InterviewCount { get; set; }
    public int RespondedCount { get; set; }
    public int InterviewReachedCount { get; set; }
    public int GhostedCount { get; set; }
    public int HiredCount { get; set; }
    public double AverageResponseDays { get; set; }
    public double AverageInterviewDays { get; set; }
    public double AverageRejectionDays { get; set; }
    public double ResponseRate { get; set; }
    public double InterviewRate { get; set; }
    public double GhostRate { get; set; }
    public List<StatusCount> StatusCounts { get; set; } = new();
    public List<NameCount> TopSources { get; set; } = new();
    public List<NameCount> TopTechTags { get; set; } = new();
    public List<NameCount> TopCompanies { get; set; } = new();
    public List<NameCount> MonthlyCounts { get; set; } = new();
    public List<NameCount> WorkModelCounts { get; set; } = new();
    public List<SourceStat> SourceStats { get; set; } = new();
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

public class SourceStat
{
    public string Name { get; set; } = string.Empty;
    public int Total { get; set; }
    public double ResponseRate { get; set; }
    public double InterviewRate { get; set; }
}
