using JobTracker.Domain.Entities;
using JobTracker.Domain.Enums;

namespace JobTracker.Application.Services;

public static class SampleApplications
{
    public static List<JobApplication> Create(DateTimeOffset? now = null)
    {
        var today = new DateTimeOffset((now ?? DateTimeOffset.UtcNow).UtcDateTime.Date, TimeSpan.Zero);

        var interview = new JobApplication(
            "Acme",
            ".NET Developer",
            WorkModel.Remote,
            location: "Lisboa",
            source: "LinkedIn",
            techStack: ".NET, C#",
            salaryRange: "35k - 45k",
            askedSalaryRange: "40k",
            notes: "Sample application with a scheduled interview.",
            appliedAt: today.AddDays(-18),
            postLink: "https://example.com/acme-dotnet",
            companyWebsite: "https://example.com/acme",
            followUpAt: today.AddDays(-2));
        interview.AddInterview(1, today.AddDays(-6));
        interview.UpdateStatus(ApplicationStatus.Interview, "Sample interview", today.AddDays(-6));

        var applied = new JobApplication(
            "Globex",
            "Frontend Developer",
            WorkModel.Hybrid,
            location: "Porto",
            source: "Company website",
            techStack: "JavaScript, React",
            salaryRange: "30k - 38k",
            notes: "Sample application waiting for a response.",
            appliedAt: today.AddDays(-9),
            companyWebsite: "https://example.com/globex",
            followUpAt: today.AddDays(3));

        var ghosted = new JobApplication(
            "Initech",
            "Backend Engineer",
            WorkModel.Remote,
            location: "Remote",
            source: "Referral",
            techStack: "Java, Spring",
            notes: "Sample application with no response.",
            appliedAt: today.AddDays(-45),
            followUpAt: today.AddDays(-25));
        ghosted.UpdateStatus(ApplicationStatus.Ghosted, "Sample follow-up with no response", today.AddDays(-20));

        var rejected = new JobApplication(
            "Umbrella",
            "QA Analyst",
            WorkModel.OnSite,
            location: "Braga",
            source: "LinkedIn",
            techStack: "Testing, SQL",
            notes: "Sample application that was rejected.",
            appliedAt: today.AddDays(-30),
            followUpAt: today.AddDays(-12));
        rejected.UpdateStatus(ApplicationStatus.Rejected, "Sample rejection", today.AddDays(-10));

        var dueToday = new JobApplication(
            "Adatum",
            "Data Analyst",
            WorkModel.Hybrid,
            location: "Lisboa",
            source: "Indeed",
            techStack: "SQL, Power BI",
            notes: "Sample application with a follow-up due today.",
            appliedAt: today.AddDays(-5),
            companyWebsite: "https://example.com/adatum",
            followUpAt: today);

        return new List<JobApplication> { interview, applied, ghosted, rejected, dueToday };
    }
}
