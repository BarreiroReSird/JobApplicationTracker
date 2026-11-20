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

        Assert.Equal("Company,Role,WorkModel,Location,Source,TechStack,SalaryRange,Status,AppliedAt,LastUpdatedAt", lines[0].TrimEnd());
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
    public void ApplicationsToMarkdown_WritesTableAndEscapesPipes()
    {
        var app = new JobApplication("A | B", "Dev", WorkModel.OnSite);

        var md = ExportService.ApplicationsToMarkdown(new[] { app });

        Assert.Contains("| Company | Role |", md);
        Assert.Contains("A \\| B", md);
        Assert.Contains("| Applied |", md);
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
