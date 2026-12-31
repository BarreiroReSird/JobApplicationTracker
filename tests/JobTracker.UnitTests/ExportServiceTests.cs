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

        Assert.Equal("Company,Role,WorkModel,Location,Source,PostLink,CompanyWebsite,TechStack,SalaryRange,AskedSalaryRange,ContractMonths,Status,AppliedAt,RejectedAt,Interview1At,Interview2At,Interview3At,Interview4At,Interview5At,HiredAt,FollowUpAt,InterviewCount,LastUpdatedAt", lines[0].TrimEnd());
        Assert.Contains("\"Acme, Inc\"", lines[1]);
        Assert.Contains("Applied", lines[1]);
    }

    [Fact]
    public void ApplicationsToCsv_ConsideringApplication_WritesConsideringStatus()
    {
        var savedAt = new DateTimeOffset(2026, 11, 1, 0, 0, 0, TimeSpan.Zero);
        var app = new JobApplication("Acme", "Developer", WorkModel.Remote,
            savedAt: savedAt, status: ApplicationStatus.Considering);

        var csv = ExportService.ApplicationsToCsv(new[] { app });
        var row = csv.Split('\n', StringSplitOptions.RemoveEmptyEntries)[1];

        Assert.Contains("Considering", row);
        Assert.Contains("2026-11-01", row);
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

        Assert.Contains("| Company | Role |", md);
        Assert.Contains("A \\| B", md);
        Assert.Contains("| Applied |", md);
    }

    [Fact]
    public void ApplicationsToCsv_IncludesInterviewAndLinkFields()
    {
        var app = new JobApplication("Acme", "Backend Developer", WorkModel.Remote,
            postLink: "https://example.com/job", companyWebsite: "https://example.com",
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
        Assert.Equal("2", fields[21]);
    }

    [Fact]
    public void ApplicationsToExcelCsv_UsesSemicolonAndEscapesDelimiter()
    {
        var app = new JobApplication("Acme; Inc", "Developer", WorkModel.Remote, source: "LinkedIn");

        var csv = ExportService.ApplicationsToExcelCsv(new[] { app });
        var lines = csv.Split('\n', StringSplitOptions.RemoveEmptyEntries);

        Assert.StartsWith("Company;Role;WorkModel;", lines[0]);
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

    [Fact]
    public void DetailedStatisticsToMarkdown_ContainsNewSections()
    {
        var stats = new DetailedStatistics
        {
            TotalApplications = 4,
            ResponseRate = 75,
            InterviewRate = 50,
            HireRate = 25,
            MatureApplicationCount = 3,
            MatureResponseRate = 66.7,
            MatureInterviewRate = 33.3,
            Funnel =
            {
                new FunnelStep { Label = "Total", Count = 4, PercentOfTotal = 100 },
                new FunnelStep { Label = "Responded", Count = 3, PercentOfTotal = 75 }
            },
            ResponseTiming = new TimingStats { Count = 3, MeanDays = 5.5, MedianDays = 4, P25Days = 2, P75Days = 9 },
            PipelineAging =
            {
                new AgingBucket { Label = "0-7", Count = 1 },
                new AgingBucket { Label = "15-30", Count = 2 }
            },
            Transitions =
            {
                new TransitionStat { FromStatus = ApplicationStatus.Applied, ToStatus = ApplicationStatus.Interview, Count = 2 }
            }
        };
        stats.Salary.OfferedCoveredCount = 2;
        stats.Salary.OfferedCoverageRate = 50;
        stats.Salary.MinOffered = 2000m;
        stats.Salary.MaxOffered = 4000m;
        stats.Salary.MedianOffered = 3000m;
        stats.Salary.SalaryBandBreakdown.Add(new OutcomeStat { Label = "2000-2999", Total = 2, InterviewRate = 50, HireRate = 0 });

        var md = ExportService.DetailedStatisticsToMarkdown(stats);

        Assert.Contains("# JobTracker Detailed Report", md);
        Assert.Contains("## Conversion funnel", md);
        Assert.Contains("| Responded | 3 | 75% |", md);
        Assert.Contains("## Timing (days)", md);
        Assert.Contains("| Response | 3 | 5.5 | 4 | 2 | 9 |", md);
        Assert.Contains("## Pipeline aging", md);
        Assert.Contains("| 15-30 | 2 |", md);
        Assert.Contains("## Status transitions", md);
        Assert.Contains("| Applied | Interview | 2 |", md);
        Assert.Contains("## Salary", md);
        Assert.Contains("2000-2999", md);
        Assert.Contains("Mature applications", md);
    }

    [Fact]
    public void DetailedStatisticsToMarkdown_OmitsEmptySections()
    {
        var stats = new DetailedStatistics { TotalApplications = 1 };

        var md = ExportService.DetailedStatisticsToMarkdown(stats);

        Assert.DoesNotContain("## Conversion funnel", md);
        Assert.DoesNotContain("## Timing", md);
        Assert.DoesNotContain("## Salary", md);
        Assert.DoesNotContain("## Status transitions", md);
        Assert.DoesNotContain("## Work model breakdown", md);
        Assert.DoesNotContain("Mature applications", md);
    }
}
