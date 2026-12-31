using JobTracker.Domain.Enums;

namespace JobTracker.Application.Models;

public class DetailedStatistics
{
    public int TotalApplications { get; set; }
    public int RespondedCount { get; set; }
    public int InterviewReachedCount { get; set; }
    public int HiredCount { get; set; }
    public int GhostedCount { get; set; }
    public int ConsideringCount { get; set; }
    public int MatureApplicationCount { get; set; }
    public double ResponseRate { get; set; }
    public double InterviewRate { get; set; }
    public double HireRate { get; set; }
    public double GhostRate { get; set; }
    public double MatureResponseRate { get; set; }
    public double MatureInterviewRate { get; set; }
    public double MatureGhostRate { get; set; }
    public double MatureHireRate { get; set; }
    public List<FunnelStep> Funnel { get; set; } = new();
    public TimingStats ResponseTiming { get; set; } = new();
    public TimingStats InterviewTiming { get; set; } = new();
    public TimingStats RejectionTiming { get; set; } = new();
    public TimingStats HireTiming { get; set; } = new();
    public List<AgingBucket> PipelineAging { get; set; } = new();
    public List<RoundReachStat> InterviewRoundReach { get; set; } = new();
    public int InterviewedAppsWithRounds { get; set; }
    public int InterviewEvidenceCount { get; set; }
    public double AverageInterviewsPerAppWithRounds { get; set; }
    public TimingStats InterviewGapTiming { get; set; } = new();
    public List<TransitionStat> Transitions { get; set; } = new();
    public SalaryStatistics Salary { get; set; } = new();
    public List<OutcomeStat> WorkModelBreakdown { get; set; } = new();
    public List<OutcomeStat> CompanyBreakdown { get; set; } = new();
    public List<OutcomeStat> SourceBreakdown { get; set; } = new();
    public List<OutcomeStat> MonthlyBreakdown { get; set; } = new();
    public List<NameCount> TopTechTags { get; set; } = new();
}

public class FunnelStep
{
    public string Label { get; set; } = string.Empty;
    public int Count { get; set; }
    public double PercentOfTotal { get; set; }
}

public class TimingStats
{
    public int Count { get; set; }
    public double MeanDays { get; set; }
    public double MedianDays { get; set; }
    public double P25Days { get; set; }
    public double P75Days { get; set; }
}

public class AgingBucket
{
    public string Label { get; set; } = string.Empty;
    public int Count { get; set; }
}

public class OutcomeStat
{
    public string Label { get; set; } = string.Empty;
    public int Total { get; set; }
    public int Responded { get; set; }
    public int Interviewed { get; set; }
    public int Hired { get; set; }
    public int Ghosted { get; set; }
    public double ResponseRate { get; set; }
    public double InterviewRate { get; set; }
    public double HireRate { get; set; }
    public double MedianResponseDays { get; set; }
    public int MatureTotal { get; set; }
    public int MatureResponded { get; set; }
    public int MatureInterviewed { get; set; }
    public int MatureHired { get; set; }
    public double MatureResponseRate { get; set; }
    public double MatureInterviewRate { get; set; }
    public double MatureHireRate { get; set; }
}

public class RoundReachStat
{
    public int Round { get; set; }
    public int AppsReached { get; set; }
}

public class TransitionStat
{
    public ApplicationStatus FromStatus { get; set; }
    public ApplicationStatus ToStatus { get; set; }
    public int Count { get; set; }
}

public class SalaryStatistics
{
    public int OfferedCoveredCount { get; set; }
    public double OfferedCoverageRate { get; set; }
    public decimal? MinOffered { get; set; }
    public decimal? MaxOffered { get; set; }
    public decimal? MedianOffered { get; set; }
    public int AskedCoveredCount { get; set; }
    public int ComparedCount { get; set; }
    public decimal? MedianAskedMinusOffered { get; set; }
    public List<OutcomeStat> SalaryBandBreakdown { get; set; } = new();
}
