namespace JobTracker.Application.Models;

public class ApplicationStatistics
{
    public int TotalApplications { get; set; }
    public int RejectedCount { get; set; }
    public int InterviewCount { get; set; }
    public int OfferCount { get; set; }
    public double AverageResponseDays { get; set; }
}
