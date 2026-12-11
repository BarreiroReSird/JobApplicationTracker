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
            notes: "Candidatura de exemplo com entrevista marcada.",
            appliedAt: today.AddDays(-18),
            jobTitle: ".NET Developer",
            postLink: "https://example.com/acme-dotnet",
            companyWebsite: "https://example.com/acme",
            followUpAt: today.AddDays(-2));
        interview.AddInterview(1, today.AddDays(-6));
        interview.UpdateStatus(ApplicationStatus.Interview, "Exemplo de entrevista", today.AddDays(-6));

        var applied = new JobApplication(
            "Globex",
            "Frontend Developer",
            WorkModel.Hybrid,
            location: "Porto",
            source: "Site da empresa",
            techStack: "JavaScript, React",
            salaryRange: "30k - 38k",
            notes: "Candidatura de exemplo à espera de resposta.",
            appliedAt: today.AddDays(-9),
            jobTitle: "Frontend Developer",
            companyWebsite: "https://example.com/globex",
            followUpAt: today.AddDays(3));

        var ghosted = new JobApplication(
            "Initech",
            "Backend Engineer",
            WorkModel.Remote,
            location: "Remoto",
            source: "Referência",
            techStack: "Java, Spring",
            notes: "Candidatura de exemplo sem resposta.",
            appliedAt: today.AddDays(-45),
            jobTitle: "Backend Engineer",
            followUpAt: today.AddDays(-25));
        ghosted.UpdateStatus(ApplicationStatus.Ghosted, "Exemplo de follow-up sem resposta", today.AddDays(-20));

        var rejected = new JobApplication(
            "Umbrella",
            "QA Analyst",
            WorkModel.OnSite,
            location: "Braga",
            source: "LinkedIn",
            techStack: "Testing, SQL",
            notes: "Candidatura de exemplo rejeitada.",
            appliedAt: today.AddDays(-30),
            jobTitle: "QA Analyst",
            followUpAt: today.AddDays(-12));
        rejected.UpdateStatus(ApplicationStatus.Rejected, "Exemplo de rejeição", today.AddDays(-10));

        var dueToday = new JobApplication(
            "Adatum",
            "Data Analyst",
            WorkModel.Hybrid,
            location: "Lisboa",
            source: "Indeed",
            techStack: "SQL, Power BI",
            notes: "Candidatura de exemplo com follow-up para hoje.",
            appliedAt: today.AddDays(-5),
            jobTitle: "Data Analyst",
            companyWebsite: "https://example.com/adatum",
            followUpAt: today);

        return new List<JobApplication> { interview, applied, ghosted, rejected, dueToday };
    }
}
