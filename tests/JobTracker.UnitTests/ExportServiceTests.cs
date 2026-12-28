using JobTracker.Application.Models;
using JobTracker.Application.Services;
using JobTracker.Domain.Entities;
using JobTracker.Domain.Enums;

namespace JobTracker.UnitTests;

public class ExportServiceTests
{
    [Fact]
    public void ApplicationsToCsv_WritesHeaderAndRows()
    {
        var app = new JobApplication("Acme, Inc", "Developer", WorkModel.Remote, source: "LinkedIn");

        var csv = ExportService.ApplicationsToCsv(new[] { app });
        var lines = csv.Split('\n', StringSplitOptions.RemoveEmptyEntries);

        Assert.Equal("Company,JobTitle,Role,WorkModel,Location,Source,PostLink,CompanyWebsite,TechStack,SalaryRange,AskedSalaryRange,ContractMonths,Status,AppliedAt,RejectedAt,Interview1At,Interview2At,Interview3At,Interview4At,Interview5At,HiredAt,FollowUpAt,InterviewCount,LastUpdatedAt", lines[0].TrimEnd());
        Assert.Contains("\"Acme, Inc\"", lines[1]);
        Assert.Contains("Applied", lines[1]);
    }

    [Fact]
    public void ApplicationsToCsv_EscapesQuotes()
    {
        var app = new JobApplication("Say \"Hi\" Corp", "Dev", WorkModel.Hybrid);

        var csv = ExportService.ApplicationsToCsv(new[] { app });

        Assert.Contains("\"Say \"\"Hi\"\" Corp\"", csv);
    }

    [Fact]
    public void ApplicationsToCsv_PrefixesFormulaTriggers()
    {
        var apps = new[]
        {
            new JobApplication("=1+1", "Dev", WorkModel.Remote),
            new JobApplication("+cmd", "Dev", WorkModel.Remote),
            new JobApplication("@SUM(A1)", "Dev", WorkModel.Remote)
        };

        var csv = ExportService.ApplicationsToCsv(apps);

        Assert.Contains("'=1+1", csv);
        Assert.Contains("'+cmd", csv);
        Assert.Contains("'@SUM(A1)", csv);
    }

    [Fact]
    public void ApplicationsToMarkdown_WritesTableAndEscapesPipes()
    {
        var app = new JobApplication("A | B", "Dev", WorkModel.OnSite);

        var md = ExportService.ApplicationsToMarkdown(new[] { app });

        Assert.Contains("| Company | Job Title | Role |", md);
        Assert.Contains("A \\| B", md);
        Assert.Contains("| Applied |", md);
    }

    [Fact]
    public void ApplicationsToCsv_IncludesInterviewAndLinkFields()
    {
        var app = new JobApplication("Acme", "Dev", WorkModel.Remote,
            jobTitle: "Backend Developer", postLink: "https://example.com/job", companyWebsite: "https://example.com",
            appliedAt: new DateTimeOffset(2026, 11, 1, 0, 0, 0, TimeSpan.Zero));
        app.AddInterview(1, new DateTimeOffset(2026, 11, 10, 0, 0, 0, TimeSpan.Zero));
        app.AddInterview(2, new DateTimeOffset(2026, 11, 15, 0, 0, 0, TimeSpan.Zero));

        var csv = ExportService.ApplicationsToCsv(new[] { app });
        var row = csv.Split('\n', StringSplitOptions.RemoveEmptyEntries)[1];

        Assert.Contains("Backend Developer", row);
        Assert.Contains("https://example.com/job", row);
        Assert.Contains("2026-11-10", row);
        Assert.Contains("2026-11-15", row);

        var fields = row.TrimEnd().Split(',');
        Assert.Equal("2", fields[22]);
    }

    [Fact]
    public void ApplicationsToExcelCsv_UsesSemicolonAndEscapesDelimiter()
    {
        var app = new JobApplication("Acme; Inc", "Developer", WorkModel.Remote, source: "LinkedIn");

        var csv = ExportService.ApplicationsToExcelCsv(new[] { app });
        var lines = csv.Split('\n', StringSplitOptions.RemoveEmptyEntries);

        Assert.StartsWith("Company;JobTitle;Role;WorkModel;", lines[0]);
        Assert.Contains("\"Acme; Inc\"", lines[1]);
        Assert.DoesNotContain("Company,", lines[0]);
    }

    [Fact]
    public void ApplicationsToBackupCsv_IncludesNotesAndStatusHistory()
    {
        var app = new JobApplication("Acme", "Developer", WorkModel.Remote, notes: "Follow up next week",
            appliedAt: new DateTimeOffset(2026, 11, 1, 0, 0, 0, TimeSpan.Zero));
        app.UpdateStatus(
            ApplicationStatus.Interview,
            "Phone screen passed",
            new DateTimeOffset(2026, 12, 1, 10, 0, 0, TimeSpan.Zero));

        var csv = ExportService.ApplicationsToBackupCsv(new[] { app });
        var lines = csv.Split('\n', StringSplitOptions.RemoveEmptyEntries);

        Assert.EndsWith(",Notes,StatusHistory", lines[0].TrimEnd());
        Assert.Contains("Follow up next week", lines[1]);
        Assert.Contains("Phone screen passed", lines[1]);
        Assert.Contains("Applied", lines[1]);
        Assert.Contains("Interview", lines[1]);
    }

    [Fact]
    public void StatisticsToMarkdown_ContainsTotalsAndSections()
    {
        var stats = new ApplicationStatistics
        {
            TotalApplications = 3,
            ResponseRate = 66.7,
            InterviewRate = 33.3,
            AverageResponseDays = 4.5,
            StatusCounts = { new StatusCount { Status = ApplicationStatus.Applied, Count = 3 } },
            TopSources = { new NameCount { Name = "LinkedIn", Count = 2 } },
            TopTechTags = { new NameCount { Name = ".NET", Count = 2 } }
        };

        var md = ExportService.StatisticsToMarkdown(stats);

        Assert.Contains("# Job Application Statistics", md);
        Assert.Contains("Total applications: 3", md);
        Assert.Contains("Response rate: 66.7%", md);
        Assert.Contains("## Status counts", md);
        Assert.Contains("| LinkedIn | 2 |", md);
        Assert.Contains("| .NET | 2 |", md);
    }
}
