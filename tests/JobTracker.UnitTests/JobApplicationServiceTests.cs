using JobTracker.Application.Interfaces;
using JobTracker.Application.Models;
using JobTracker.Application.Services;
using JobTracker.Domain.Entities;
using JobTracker.Domain.Enums;

namespace JobTracker.UnitTests;

public class JobApplicationServiceTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 20, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task GetPossibleGhostsAsync_InactiveActiveApplication_ReturnsIt()
    {
        var oldApp = new JobApplication("Company", "Developer", WorkModel.Remote, appliedAt: Now.AddDays(-70));
        var service = CreateService(oldApp);

        var ghosts = await service.GetPossibleGhostsAsync(now: Now);

        Assert.Single(ghosts);
        Assert.Same(oldApp, ghosts[0]);
    }

    [Fact]
    public async Task GetPossibleGhostsAsync_RecentlyUpdatedApplication_DoesNotReturnIt()
    {
        var app = new JobApplication("Company", "Developer", WorkModel.Remote, appliedAt: Now.AddDays(-30));
        app.UpdateStatus(ApplicationStatus.Interview, changedAt: Now.AddDays(-5));
        var service = CreateService(app);

        var ghosts = await service.GetPossibleGhostsAsync(now: Now);

        Assert.Empty(ghosts);
    }

    [Fact]
    public async Task GetPossibleGhostsAsync_TerminalStatusApplication_DoesNotReturnIt()
    {
        var rejected = new JobApplication("Company A", "Developer", WorkModel.Remote, appliedAt: Now.AddDays(-30));
        rejected.UpdateStatus(ApplicationStatus.Rejected, changedAt: Now.AddDays(-25));
        var other = new JobApplication("Company B", "Developer", WorkModel.Remote, appliedAt: Now.AddDays(-30));
        other.UpdateStatus(ApplicationStatus.Rejected, changedAt: Now.AddDays(-25));
        var service = CreateService(rejected, other);

        var ghosts = await service.GetPossibleGhostsAsync(now: Now);

        Assert.Empty(ghosts);
    }

    [Fact]
    public async Task GetPossibleGhostsAsync_CustomInactiveDays_RespectsThreshold()
    {
        var app = new JobApplication("Company", "Developer", WorkModel.Remote, appliedAt: Now.AddDays(-10));
        var service = CreateService(app);

        Assert.Empty(await service.GetPossibleGhostsAsync(inactiveDays: 21, now: Now));
        Assert.Single(await service.GetPossibleGhostsAsync(inactiveDays: 7, now: Now));
    }

    [Fact]
    public async Task GetPossibleGhostsAsync_InvalidInactiveDays_ThrowsArgumentOutOfRangeException()
    {
        var service = CreateService();

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
            () => service.GetPossibleGhostsAsync(inactiveDays: 0));
    }

    [Fact]
    public async Task MarkAsGhostedAsync_ExistingApplication_SetsGhostedStatus()
    {
        var app = new JobApplication("Company", "Developer", WorkModel.Remote, appliedAt: Now.AddDays(-30));
        var service = CreateService(app);

        await service.MarkAsGhostedAsync(0, "No response", Now);

        Assert.Equal(ApplicationStatus.Ghosted, app.CurrentStatus);
        var history = Assert.Single(app.StatusHistory);
        Assert.Equal(ApplicationStatus.Applied, history.FromStatus);
        Assert.Equal(ApplicationStatus.Ghosted, history.ToStatus);
    }

    [Fact]
    public async Task MarkAsGhostedAsync_MissingApplication_DoesNothing()
    {
        var service = CreateService();

        await service.MarkAsGhostedAsync(999);
    }

    [Fact]
    public async Task GetStatisticsAsync_EmptyRepository_ReturnsZeros()
    {
        var service = CreateService();

        var stats = await service.GetStatisticsAsync();

        Assert.Equal(0, stats.TotalApplications);
        Assert.Equal(0, stats.ResponseRate);
        Assert.Equal(0, stats.InterviewRate);
        Assert.Empty(stats.StatusCounts);
        Assert.Empty(stats.TopSources);
        Assert.Empty(stats.TopTechTags);
    }

    [Fact]
    public async Task GetStatisticsAsync_CalculatesRatesAndStatusCounts()
    {
        var silent = new JobApplication("Company A", "Dev", WorkModel.Remote);
        var responded = new JobApplication("Company B", "Dev", WorkModel.Remote);
        responded.UpdateStatus(ApplicationStatus.Rejected, changedAt: Now.AddDays(-10));
        var interviewed = new JobApplication("Company C", "Dev", WorkModel.Remote);
        interviewed.UpdateStatus(ApplicationStatus.Interview, changedAt: Now.AddDays(-3));
        var service = CreateService(silent, responded, interviewed);

        var stats = await service.GetStatisticsAsync();

        Assert.Equal(3, stats.TotalApplications);
        Assert.Equal(66.7, stats.ResponseRate);
        Assert.Equal(33.3, stats.InterviewRate);
        Assert.Equal(1, stats.InterviewCount);
        Assert.Contains(stats.StatusCounts, s => s.Status == ApplicationStatus.Applied && s.Count == 1);
        Assert.Contains(stats.StatusCounts, s => s.Status == ApplicationStatus.Rejected && s.Count == 1);
        Assert.Contains(stats.StatusCounts, s => s.Status == ApplicationStatus.Interview && s.Count == 1);
    }

    [Fact]
    public async Task GetStatisticsAsync_RejectedAfterInterview_StillCountsAsInterviewRate()
    {
        var app = new JobApplication("Company", "Dev", WorkModel.Remote);
        app.UpdateStatus(ApplicationStatus.Interview, changedAt: Now.AddDays(-8));
        app.UpdateStatus(ApplicationStatus.Rejected, changedAt: Now.AddDays(-2));
        var service = CreateService(app);

        var stats = await service.GetStatisticsAsync();

        Assert.Equal(100, stats.InterviewRate);
        Assert.Equal(1, stats.RejectedCount);
    }

    [Fact]
    public async Task GetStatisticsAsync_GroupsTopSourcesCaseInsensitive()
    {
        var app1 = new JobApplication("A", "Dev", WorkModel.Remote, source: "LinkedIn");
        var app2 = new JobApplication("B", "Dev", WorkModel.Remote, source: " linkedin ");
        var app3 = new JobApplication("C", "Dev", WorkModel.Remote, source: "Indeed");
        var app4 = new JobApplication("D", "Dev", WorkModel.Remote);
        var service = CreateService(app1, app2, app3, app4);

        var stats = await service.GetStatisticsAsync();

        Assert.Equal(2, stats.TopSources.Count);
        Assert.Equal("LinkedIn", stats.TopSources[0].Name);
        Assert.Equal(2, stats.TopSources[0].Count);
        Assert.Equal("Indeed", stats.TopSources[1].Name);
    }

    [Fact]
    public async Task GetStatisticsAsync_GroupsTopTechTags()
    {
        var app1 = new JobApplication("A", "Dev", WorkModel.Remote, techStack: "C#, .NET");
        var app2 = new JobApplication("B", "Dev", WorkModel.Remote, techStack: ".NET; SQL");
        var service = CreateService(app1, app2);

        var stats = await service.GetStatisticsAsync();

        Assert.Equal(".NET", stats.TopTechTags[0].Name);
        Assert.Equal(2, stats.TopTechTags[0].Count);
        Assert.Equal(3, stats.TopTechTags.Count);
    }

    [Fact]
    public async Task GetStatisticsAsync_GroupsMonthlyAndWorkModelCounts()
    {
        var app1 = new JobApplication("A", "Dev", WorkModel.Remote,
            appliedAt: new DateTimeOffset(2026, 10, 5, 0, 0, 0, TimeSpan.Zero));
        var app2 = new JobApplication("B", "Dev", WorkModel.Remote,
            appliedAt: new DateTimeOffset(2026, 11, 3, 0, 0, 0, TimeSpan.Zero));
        var app3 = new JobApplication("C", "Dev", WorkModel.Hybrid,
            appliedAt: new DateTimeOffset(2026, 11, 9, 0, 0, 0, TimeSpan.Zero));
        var service = CreateService(app1, app2, app3);

        var stats = await service.GetStatisticsAsync();

        Assert.Equal(2, stats.MonthlyCounts.Count);
        Assert.Equal("2026-10", stats.MonthlyCounts[0].Name);
        Assert.Equal(1, stats.MonthlyCounts[0].Count);
        Assert.Equal("2026-11", stats.MonthlyCounts[1].Name);
        Assert.Equal(2, stats.MonthlyCounts[1].Count);

        Assert.Equal(2, stats.WorkModelCounts.Count);
        Assert.Equal("Remote", stats.WorkModelCounts[0].Name);
        Assert.Equal(2, stats.WorkModelCounts[0].Count);
        Assert.Equal("Hybrid", stats.WorkModelCounts[1].Name);
        Assert.Equal(1, stats.WorkModelCounts[1].Count);
    }

    [Fact]
    public async Task GetStatisticsAsync_CalculatesFunnelCountsAndAverages()
    {
        var app = new JobApplication("Company", "Dev", WorkModel.Remote,
            appliedAt: new DateTimeOffset(2026, 11, 1, 0, 0, 0, TimeSpan.Zero));
        app.UpdateStatus(ApplicationStatus.Interview, changedAt: new DateTimeOffset(2026, 11, 6, 0, 0, 0, TimeSpan.Zero));
        app.UpdateStatus(ApplicationStatus.Rejected, changedAt: new DateTimeOffset(2026, 11, 16, 0, 0, 0, TimeSpan.Zero));
        var ghost = new JobApplication("Other", "Dev", WorkModel.Remote);
        ghost.UpdateStatus(ApplicationStatus.Ghosted, changedAt: Now.AddDays(-2));
        var service = CreateService(app, ghost);

        var stats = await service.GetStatisticsAsync();

        Assert.Equal(2, stats.TotalApplications);
        Assert.Equal(1, stats.RespondedCount);
        Assert.Equal(1, stats.InterviewReachedCount);
        Assert.Equal(1, stats.GhostedCount);
        Assert.Equal(50, stats.GhostRate);
        Assert.Equal(5, stats.AverageInterviewDays);
        Assert.Equal(15, stats.AverageRejectionDays);
    }

    [Fact]
    public async Task GetStatisticsAsync_GhostOnlyTransition_DoesNotCountAsResponse()
    {
        var ghost = new JobApplication("Ghost Co", "Dev", WorkModel.Remote);
        ghost.UpdateStatus(ApplicationStatus.Ghosted, changedAt: Now.AddDays(-2));
        var responded = new JobApplication("Real Co", "Dev", WorkModel.Remote);
        responded.UpdateStatus(ApplicationStatus.Rejected, changedAt: Now.AddDays(-5));
        var service = CreateService(ghost, responded);

        var stats = await service.GetStatisticsAsync();

        Assert.Equal(1, stats.RespondedCount);
        Assert.Equal(50, stats.ResponseRate);
    }

    [Fact]
    public async Task GetStatisticsAsync_GroupsTopCompanies()
    {
        var app1 = new JobApplication("Acme", "Dev", WorkModel.Remote);
        var app2 = new JobApplication("acme ", "QA", WorkModel.Remote);
        var app3 = new JobApplication("Beta", "Dev", WorkModel.Remote);
        var service = CreateService(app1, app2, app3);

        var stats = await service.GetStatisticsAsync();

        Assert.Equal("Acme", stats.TopCompanies[0].Name);
        Assert.Equal(2, stats.TopCompanies[0].Count);
        Assert.Equal(2, stats.TopCompanies.Count);
    }

    [Fact]
    public async Task ImportApplicationsAsync_SkipsDuplicates_AndAppliesStatus()
    {
        var existing = new JobApplication("Acme", "Front-end Developer", WorkModel.Remote,
            appliedAt: new DateTimeOffset(2026, 11, 17, 0, 0, 0, TimeSpan.Zero));
        var items = new List<ImportedApplication>
        {
            new()
            {
                CompanyName = "acme",
                RoleTitle = "front-end developer",
                WorkModel = WorkModel.OnSite,
                AppliedAt = new DateTimeOffset(2026, 11, 17, 0, 0, 0, TimeSpan.Zero),
                Status = ApplicationStatus.Applied
            },
            new()
            {
                CompanyName = "Fabrikam",
                RoleTitle = "Junior Full Stack Developer",
                WorkModel = WorkModel.Remote,
                AppliedAt = new DateTimeOffset(2026, 11, 12, 0, 0, 0, TimeSpan.Zero),
                Status = ApplicationStatus.Rejected,
                StatusChangedAt = new DateTimeOffset(2026, 11, 17, 0, 0, 0, TimeSpan.Zero)
            }
        };
        var repository = new FakeJobApplicationRepository();
        repository.Seed(new[] { existing });
        var service = new JobApplicationService(repository);

        var result = await service.ImportApplicationsAsync(items);

        Assert.Equal(1, result.Imported);
        Assert.Equal(1, result.Duplicates);
        Assert.Equal(0, result.Invalid);
        var apps = await repository.GetAllAsync();
        Assert.Equal(2, apps.Count);
        var fabrikam = apps.First(a => a.CompanyName == "Fabrikam");
        Assert.Equal(ApplicationStatus.Rejected, fabrikam.CurrentStatus);
        Assert.Single(fabrikam.StatusHistory);
    }

    [Fact]
    public async Task ImportApplicationsAsync_InvalidRow_CountsInvalidAndContinues()
    {
        var items = new List<ImportedApplication>
        {
            new()
            {
                CompanyName = "   ",
                RoleTitle = "Developer",
                WorkModel = WorkModel.Remote,
                AppliedAt = new DateTimeOffset(2026, 11, 17, 0, 0, 0, TimeSpan.Zero)
            },
            new()
            {
                CompanyName = "Acme",
                RoleTitle = "Developer",
                WorkModel = WorkModel.Remote,
                AppliedAt = new DateTimeOffset(2026, 11, 18, 0, 0, 0, TimeSpan.Zero)
            }
        };
        var repository = new FakeJobApplicationRepository();
        var service = new JobApplicationService(repository);

        var result = await service.ImportApplicationsAsync(items);

        Assert.Equal(1, result.Imported);
        Assert.Equal(0, result.Duplicates);
        Assert.Equal(1, result.Invalid);
        Assert.Single(await repository.GetAllAsync());
    }

    [Fact]
    public async Task ImportApplicationsAsync_InvalidRow_AddsIssueWithRowNumberAndReason()
    {
        var items = new List<ImportedApplication>
        {
            new()
            {
                RowNumber = 7,
                CompanyName = "   ",
                RoleTitle = "Developer",
                WorkModel = WorkModel.Remote,
                AppliedAt = new DateTimeOffset(2026, 11, 17, 0, 0, 0, TimeSpan.Zero)
            }
        };
        var repository = new FakeJobApplicationRepository();
        var service = new JobApplicationService(repository);

        var result = await service.ImportApplicationsAsync(items);

        Assert.Equal(1, result.Invalid);
        var issue = Assert.Single(result.Issues);
        Assert.Equal(7, issue.RowNumber);
        Assert.Contains("Company name", issue.Reason);
    }

    [Fact]
    public async Task ImportApplicationsAsync_SameNormalizedPostLink_CountsAsDuplicate()
    {
        var existing = new JobApplication("Acme", "Dev", WorkModel.Remote,
            postLink: "https://example.com/jobs/1",
            appliedAt: new DateTimeOffset(2026, 11, 1, 0, 0, 0, TimeSpan.Zero));
        var items = new List<ImportedApplication>
        {
            new()
            {
                CompanyName = "Other",
                RoleTitle = "QA",
                WorkModel = WorkModel.Hybrid,
                PostLink = " https://EXAMPLE.com/jobs/1/ ",
                AppliedAt = new DateTimeOffset(2026, 11, 20, 0, 0, 0, TimeSpan.Zero)
            }
        };
        var repository = new FakeJobApplicationRepository();
        repository.Seed(new[] { existing });
        var service = new JobApplicationService(repository);

        var result = await service.ImportApplicationsAsync(items);

        Assert.Equal(0, result.Imported);
        Assert.Equal(1, result.Duplicates);
        Assert.Single(await repository.GetAllAsync());
    }

    [Fact]
    public async Task ImportApplicationsAsync_SamePostLinkInsideBatch_CountsSecondAsDuplicate()
    {
        var items = new List<ImportedApplication>
        {
            new()
            {
                CompanyName = "Acme",
                RoleTitle = "Dev",
                WorkModel = WorkModel.Remote,
                PostLink = "https://example.com/jobs/2",
                AppliedAt = new DateTimeOffset(2026, 11, 20, 0, 0, 0, TimeSpan.Zero)
            },
            new()
            {
                CompanyName = "Acme",
                RoleTitle = "Dev",
                WorkModel = WorkModel.Remote,
                PostLink = "https://example.com/jobs/2",
                AppliedAt = new DateTimeOffset(2026, 11, 21, 0, 0, 0, TimeSpan.Zero)
            }
        };
        var repository = new FakeJobApplicationRepository();
        var service = new JobApplicationService(repository);

        var result = await service.ImportApplicationsAsync(items);

        Assert.Equal(1, result.Imported);
        Assert.Equal(1, result.Duplicates);
        Assert.Single(await repository.GetAllAsync());
    }

    [Fact]
    public async Task ImportApplicationsAsync_EmptyPostLink_DoesNotAffectDedupKey()
    {
        var existing = new JobApplication("Acme", "Dev", WorkModel.Remote,
            appliedAt: new DateTimeOffset(2026, 11, 17, 0, 0, 0, TimeSpan.Zero));
        var items = new List<ImportedApplication>
        {
            new()
            {
                CompanyName = "Beta",
                RoleTitle = "QA",
                WorkModel = WorkModel.Remote,
                PostLink = string.Empty,
                AppliedAt = new DateTimeOffset(2026, 11, 18, 0, 0, 0, TimeSpan.Zero)
            }
        };
        var repository = new FakeJobApplicationRepository();
        repository.Seed(new[] { existing });
        var service = new JobApplicationService(repository);

        var result = await service.ImportApplicationsAsync(items);

        Assert.Equal(1, result.Imported);
        Assert.Equal(0, result.Duplicates);
    }

    [Fact]
    public async Task ImportApplicationsAsync_UpdateDuplicates_OverwritesExisting()
    {
        var appliedAt = new DateTimeOffset(2026, 11, 17, 0, 0, 0, TimeSpan.Zero);
        var existing = new JobApplication("Acme", "Dev", WorkModel.Remote,
            location: "Lisboa", source: "Net", appliedAt: appliedAt);
        var items = new List<ImportedApplication>
        {
            new()
            {
                CompanyName = "ACME",
                RoleTitle = "dev",
                WorkModel = WorkModel.Hybrid,
                Location = "Porto",
                Source = "LinkedIn",
                SalaryRange = "3000-4000",
                AppliedAt = appliedAt,
                Status = ApplicationStatus.Applied
            }
        };
        var repository = new FakeJobApplicationRepository();
        repository.Seed(new[] { existing });
        var service = new JobApplicationService(repository);

        var result = await service.ImportApplicationsAsync(items, new[] { items[0] });

        Assert.Equal(0, result.Imported);
        Assert.Equal(1, result.Updated);
        Assert.Equal(0, result.Duplicates);
        var app = Assert.Single(await repository.GetAllAsync());
        Assert.Same(existing, app);
        Assert.Equal("dev", app.RoleTitle);
        Assert.Equal("Porto", app.Location);
        Assert.Equal("LinkedIn", app.Source);
        Assert.Equal("3000-4000", app.SalaryRange);
        Assert.Equal(WorkModel.Hybrid, app.WorkModel);
    }

    [Fact]
    public async Task ImportApplicationsAsync_UpdateDuplicates_KeepsStatusWhenTransitionNotAllowed()
    {
        var appliedAt = new DateTimeOffset(2026, 11, 17, 0, 0, 0, TimeSpan.Zero);
        var rejectedAt = new DateTimeOffset(2026, 11, 20, 0, 0, 0, TimeSpan.Zero);
        var existing = new JobApplication("Acme", "Dev", WorkModel.Remote, appliedAt: appliedAt);
        existing.UpdateStatus(ApplicationStatus.Rejected, changedAt: rejectedAt);
        var items = new List<ImportedApplication>
        {
            new()
            {
                CompanyName = "Acme",
                RoleTitle = "Dev",
                WorkModel = WorkModel.Remote,
                AppliedAt = appliedAt,
                Status = ApplicationStatus.Ghosted,
                StatusChangedAt = new DateTimeOffset(2026, 11, 22, 0, 0, 0, TimeSpan.Zero)
            }
        };
        var repository = new FakeJobApplicationRepository();
        repository.Seed(new[] { existing });
        var service = new JobApplicationService(repository);

        var result = await service.ImportApplicationsAsync(items, new[] { items[0] });

        Assert.Equal(1, result.Updated);
        Assert.Equal(ApplicationStatus.Rejected, existing.CurrentStatus);
        Assert.Equal(rejectedAt, existing.RejectedAt);
    }

    [Fact]
    public async Task ImportApplicationsAsync_UpdateDuplicates_UpdatesStatusWhenAllowed()
    {
        var appliedAt = new DateTimeOffset(2026, 11, 17, 0, 0, 0, TimeSpan.Zero);
        var existing = new JobApplication("Acme", "Dev", WorkModel.Remote, appliedAt: appliedAt);
        var rejectedAt = new DateTimeOffset(2026, 11, 20, 0, 0, 0, TimeSpan.Zero);
        var items = new List<ImportedApplication>
        {
            new()
            {
                CompanyName = "Acme",
                RoleTitle = "Dev",
                WorkModel = WorkModel.Remote,
                AppliedAt = appliedAt,
                Status = ApplicationStatus.Rejected,
                StatusChangedAt = rejectedAt
            }
        };
        var repository = new FakeJobApplicationRepository();
        repository.Seed(new[] { existing });
        var service = new JobApplicationService(repository);

        var result = await service.ImportApplicationsAsync(items, new[] { items[0] });

        Assert.Equal(1, result.Updated);
        Assert.Equal(ApplicationStatus.Rejected, existing.CurrentStatus);
        Assert.Equal(rejectedAt, existing.RejectedAt);
        Assert.Single(existing.StatusHistory);
    }

    [Fact]
    public async Task FindDuplicateImportsAsync_ReturnsOnlyDifferingDuplicates()
    {
        var appliedAt = new DateTimeOffset(2026, 11, 17, 0, 0, 0, TimeSpan.Zero);
        var existing = new JobApplication("Acme", "Dev", WorkModel.Remote,
            location: "Lisboa", appliedAt: appliedAt);
        var items = new List<ImportedApplication>
        {
            new()
            {
                CompanyName = "Acme",
                RoleTitle = "Dev",
                WorkModel = WorkModel.Remote,
                Location = "Porto",
                AppliedAt = appliedAt
            },
            new()
            {
                CompanyName = "Beta",
                RoleTitle = "QA",
                WorkModel = WorkModel.Remote,
                AppliedAt = appliedAt
            },
            new()
            {
                CompanyName = "Beta",
                RoleTitle = "QA",
                WorkModel = WorkModel.Remote,
                Location = " different ",
                AppliedAt = appliedAt
            },
            new()
            {
                CompanyName = "Gamma",
                RoleTitle = "Dev",
                WorkModel = WorkModel.Remote,
                AppliedAt = appliedAt
            }
        };
        var service = CreateService(existing);

        var duplicates = await service.FindDuplicateImportsAsync(items);

        Assert.Equal(2, duplicates.Count);

        var acme = duplicates.Single(d => d.Item.CompanyName == "Acme");
        Assert.Same(existing, acme.Existing);
        var locationDiff = Assert.Single(acme.Differences);
        Assert.Equal("Location", locationDiff.Field);
        Assert.Equal("Lisboa", locationDiff.CurrentValue);
        Assert.Equal("Porto", locationDiff.ImportedValue);

        var beta = duplicates.Single(d => d.Item.CompanyName == "Beta");
        Assert.Null(beta.Existing);
        Assert.Single(beta.Differences);
    }

    [Fact]
    public async Task FindDuplicateAsync_SameCompanyRoleAndDate_ReturnsApplication()
    {
        var appliedAt = new DateTimeOffset(2026, 11, 17, 0, 0, 0, TimeSpan.Zero);
        var app = new JobApplication("Acme", "Dev", WorkModel.Remote, appliedAt: appliedAt);
        var service = CreateService(app);

        var duplicate = await service.FindDuplicateAsync(" acme ", "DEV", appliedAt);

        Assert.Same(app, duplicate);
    }

    [Fact]
    public async Task FindDuplicateAsync_DifferentDateOrExcludedId_ReturnsNull()
    {
        var appliedAt = new DateTimeOffset(2026, 11, 17, 0, 0, 0, TimeSpan.Zero);
        var app = new JobApplication("Acme", "Dev", WorkModel.Remote, appliedAt: appliedAt);
        var service = CreateService(app);

        Assert.Null(await service.FindDuplicateAsync("Acme", "Dev", appliedAt.AddDays(1)));
        Assert.Null(await service.FindDuplicateAsync("Acme", "Dev", appliedAt, excludeId: app.Id));
    }

    [Fact]
    public async Task ImportApplicationsAsync_KeepsTechStackContractMonthsAndNotes()
    {
        var items = new List<ImportedApplication>
        {
            new()
            {
                CompanyName = "Acme",
                RoleTitle = "Dev",
                WorkModel = WorkModel.Remote,
                TechStack = "C#, .NET",
                ContractMonths = 12,
                Notes = "Referrer: Ana",
                AppliedAt = new DateTimeOffset(2026, 11, 18, 0, 0, 0, TimeSpan.Zero)
            }
        };
        var repository = new FakeJobApplicationRepository();
        var service = new JobApplicationService(repository);

        var result = await service.ImportApplicationsAsync(items);

        Assert.Equal(1, result.Imported);
        var app = Assert.Single(await repository.GetAllAsync());
        Assert.Equal("C#, .NET", app.TechStack);
        Assert.Equal(12, app.ContractMonths.GetValueOrDefault());
        Assert.Equal("Referrer: Ana", app.Notes);
    }

    [Fact]
    public async Task GetDueFollowUpsAsync_ReturnsOnlyActiveAppsDueNow()
    {
        var due = new JobApplication("A", "Dev", WorkModel.Remote, followUpAt: Now.AddDays(-1));
        var dueToday = new JobApplication("B", "Dev", WorkModel.Remote, followUpAt: Now);
        var future = new JobApplication("C", "Dev", WorkModel.Remote, followUpAt: Now.AddDays(2));
        var noDate = new JobApplication("D", "Dev", WorkModel.Remote);
        var rejected = new JobApplication("E", "Dev", WorkModel.Remote, followUpAt: Now.AddDays(-3));
        rejected.UpdateStatus(ApplicationStatus.Rejected, changedAt: Now.AddDays(-2));
        var service = CreateService(due, dueToday, future, noDate, rejected);

        var followUps = await service.GetDueFollowUpsAsync(now: Now);

        Assert.Equal(2, followUps.Count);
        Assert.Contains(due, followUps);
        Assert.Contains(dueToday, followUps);
    }

    [Fact]
    public async Task AddApplicationAsync_WithFollowUpAt_StoresDate()
    {
        var repository = new FakeJobApplicationRepository();
        var service = new JobApplicationService(repository);
        var followUpAt = Now.AddDays(4);

        await service.AddApplicationAsync(
            "Company", "Developer", WorkModel.Remote, "Lisboa", "LinkedIn", followUpAt: followUpAt);

        var app = Assert.Single(await repository.GetAllAsync());
        Assert.Equal(followUpAt, app.FollowUpAt);
    }

    [Fact]
    public async Task SeedExampleApplicationsAsync_EmptyRepository_AddsSamples()
    {
        var repository = new FakeJobApplicationRepository();
        var service = new JobApplicationService(repository);

        var count = await service.SeedExampleApplicationsAsync();

        var apps = await repository.GetAllAsync();
        Assert.True(count >= 20);
        Assert.Equal(count, apps.Count);
        Assert.Contains(apps, a => a.CurrentStatus == ApplicationStatus.Interview);
        Assert.Contains(apps, a => a.CurrentStatus == ApplicationStatus.Ghosted);
        Assert.Contains(apps, a => a.CurrentStatus == ApplicationStatus.Rejected);
        Assert.Contains(apps, a => a.HiredAt.HasValue);
    }

    [Fact]
    public async Task SeedExampleApplicationsAsync_ExistingData_AddsNothing()
    {
        var existing = new JobApplication("Company", "Developer", WorkModel.Remote);
        var service = CreateService(existing);

        var count = await service.SeedExampleApplicationsAsync();

        Assert.Equal(0, count);
    }

    [Fact]
    public async Task DeleteApplicationAsync_ExistingApplication_RemovesIt()
    {
        var app = new JobApplication("Company", "Dev", WorkModel.Remote);
        var repository = new FakeJobApplicationRepository();
        repository.Seed(new[] { app });
        var service = new JobApplicationService(repository);

        await service.DeleteApplicationAsync(0);

        Assert.Empty(await repository.GetAllAsync());
    }

    [Fact]
    public async Task DeleteAllApplicationsAsync_RemovesEverything()
    {
        var repository = new FakeJobApplicationRepository();
        repository.Seed(new[]
        {
            new JobApplication("A", "Dev", WorkModel.Remote),
            new JobApplication("B", "Dev", WorkModel.Hybrid)
        });
        var service = new JobApplicationService(repository);

        await service.DeleteAllApplicationsAsync();

        Assert.Empty(await repository.GetAllAsync());
    }

    [Fact]
    public async Task AddApplicationAsync_ExistingCompanyNormalized_ReusesCompany()
    {
        var company = new Company("ACME   Corp");
        var repository = new FakeJobApplicationRepository();
        repository.SeedCompanies(new[] { company });
        var service = new JobApplicationService(repository);

        await service.AddApplicationAsync("  acme corp ", "Dev", WorkModel.Remote, "Lisboa", "Net");

        var app = Assert.Single(await repository.GetAllAsync());
        Assert.Equal(company.Id, app.CompanyId);
        Assert.Single(await repository.GetCompaniesAsync());
    }

    [Fact]
    public async Task AddApplicationAsync_NewCompanyNormalized_CreatesAndLinksCompany()
    {
        var repository = new FakeJobApplicationRepository();
        var service = new JobApplicationService(repository);

        await service.AddApplicationAsync("São  Paulo", "Dev", WorkModel.Remote, "Lisboa", "Net");

        var app = Assert.Single(await repository.GetAllAsync());
        var company = Assert.Single(await repository.GetCompaniesAsync());
        Assert.Equal("São  Paulo".Trim(), company.Name);
        Assert.Equal("sao paulo", company.NormalizedName);
        Assert.Equal(company.Id, app.CompanyId);
    }

    [Fact]
    public async Task UpdateApplicationAsync_RenamedCompany_ReLinksToMatchingCompany()
    {
        var company = new Company("Globex");
        var repository = new FakeJobApplicationRepository();
        repository.SeedCompanies(new[] { company });
        var app = new JobApplication("Initech", "Dev", WorkModel.Remote);
        repository.Seed(new[] { app });
        var service = new JobApplicationService(repository);
        await service.UpdateApplicationAsync(app);
        var originalCompanyId = app.CompanyId;

        app.Update(
            "  GLOBEX ", app.RoleTitle, app.WorkModel, app.Location, app.Source,
            app.PostLink, app.CompanyWebsite, app.TechStack, app.SalaryRange, app.AskedSalaryRange,
            app.Notes, app.AppliedAt,
            new List<DateTimeOffset?> { app.InterviewDate1, app.InterviewDate2, app.InterviewDate3, app.InterviewDate4, app.InterviewDate5 },
            app.ContractMonths, app.RejectedAt, app.HiredAt, app.FollowUpAt);
        await service.UpdateApplicationAsync(app);

        Assert.Equal(company.Id, app.CompanyId);
        Assert.NotEqual(originalCompanyId, app.CompanyId);
        Assert.Equal(2, (await repository.GetCompaniesAsync()).Count);
    }

    [Fact]
    public async Task ImportApplicationsAsync_SameNormalizedCompany_CreatesSingleCompany()
    {
        var items = new List<ImportedApplication>
        {
            new()
            {
                CompanyName = "Ação",
                RoleTitle = "Dev",
                WorkModel = WorkModel.Remote,
                AppliedAt = new DateTimeOffset(2026, 11, 10, 0, 0, 0, TimeSpan.Zero)
            },
            new()
            {
                CompanyName = "ACAO",
                RoleTitle = "QA",
                WorkModel = WorkModel.Remote,
                AppliedAt = new DateTimeOffset(2026, 11, 12, 0, 0, 0, TimeSpan.Zero)
            }
        };
        var repository = new FakeJobApplicationRepository();
        var service = new JobApplicationService(repository);

        var result = await service.ImportApplicationsAsync(items);

        Assert.Equal(2, result.Imported);
        var company = Assert.Single(await repository.GetCompaniesAsync());
        var apps = await repository.GetAllAsync();
        Assert.All(apps, a => Assert.Equal(company.Id, a.CompanyId));
    }

    [Fact]
    public async Task FindDuplicateAsync_AccentAndCaseVariants_ReturnsApplication()
    {
        var appliedAt = new DateTimeOffset(2026, 11, 17, 0, 0, 0, TimeSpan.Zero);
        var app = new JobApplication("São Paulo", "Dev", WorkModel.Remote, appliedAt: appliedAt);
        var service = CreateService(app);

        var duplicate = await service.FindDuplicateAsync("SAO  paulo", "dev", appliedAt);

        Assert.Same(app, duplicate);
    }

    [Fact]
    public async Task GetStatisticsAsync_GroupsTopCompaniesByNormalizedName()
    {
        var app1 = new JobApplication("Ação", "Dev", WorkModel.Remote);
        var app2 = new JobApplication("ACAO", "QA", WorkModel.Remote);
        var app3 = new JobApplication("Beta", "Dev", WorkModel.Remote);
        var service = CreateService(app1, app2, app3);

        var stats = await service.GetStatisticsAsync();

        Assert.Equal(2, stats.TopCompanies.Count);
        Assert.Equal(2, stats.TopCompanies[0].Count);
        Assert.Equal("Ação", stats.TopCompanies[0].Name);
    }

    [Fact]
    public async Task FindDuplicateImportsAsync_MatchesByPostLinkOnly()
    {
        var appliedAt = new DateTimeOffset(2026, 11, 17, 0, 0, 0, TimeSpan.Zero);
        var existing = new JobApplication("Acme", "Dev", WorkModel.Remote,
            postLink: "https://example.com/jobs/9", appliedAt: appliedAt);
        var items = new List<ImportedApplication>
        {
            new()
            {
                CompanyName = "Other",
                RoleTitle = "QA",
                WorkModel = WorkModel.Hybrid,
                PostLink = "https://example.com/jobs/9",
                AppliedAt = new DateTimeOffset(2026, 11, 18, 0, 0, 0, TimeSpan.Zero),
                Location = "Porto"
            }
        };
        var repository = new FakeJobApplicationRepository();
        repository.Seed(new[] { existing });
        var service = new JobApplicationService(repository);

        var duplicates = await service.FindDuplicateImportsAsync(items);

        var duplicate = Assert.Single(duplicates);
        Assert.Same(existing, duplicate.Existing);
        Assert.Contains(duplicate.Differences, d => d.Field == "Location");
    }

    [Fact]
    public async Task ImportApplicationsAsync_UpdateDuplicates_MatchesByPostLinkOnly()
    {
        var appliedAt = new DateTimeOffset(2026, 11, 17, 0, 0, 0, TimeSpan.Zero);
        var existing = new JobApplication("Acme", "Dev", WorkModel.Remote,
            postLink: "https://example.com/jobs/9", appliedAt: appliedAt);
        var items = new List<ImportedApplication>
        {
            new()
            {
                CompanyName = "Acme",
                RoleTitle = "Dev",
                WorkModel = WorkModel.Remote,
                PostLink = "https://example.com/jobs/9",
                Location = "Porto",
                AppliedAt = appliedAt,
                Status = ApplicationStatus.Applied
            }
        };
        var repository = new FakeJobApplicationRepository();
        repository.Seed(new[] { existing });
        var service = new JobApplicationService(repository);

        var result = await service.ImportApplicationsAsync(items, new[] { items[0] });

        Assert.Equal(1, result.Updated);
        Assert.Equal(0, result.Duplicates);
        Assert.Equal("Porto", existing.Location);
    }

    [Fact]
    public async Task DeleteAllApplicationsAsync_RemovesUnusedCompanies()
    {
        var usedCompany = new Company("Acme");
        usedCompany.AssignId(1);
        var unusedCompany = new Company("Beta");
        unusedCompany.AssignId(2);
        var app = new JobApplication("Acme", "Dev", WorkModel.Remote);
        app.AssignCompany(usedCompany.Id);
        var repository = new FakeJobApplicationRepository();
        repository.Seed(new[] { app });
        repository.SeedCompanies(new[] { usedCompany, unusedCompany });
        var service = new JobApplicationService(repository);

        await service.DeleteAllApplicationsAsync();

        Assert.Empty(await repository.GetAllAsync());
        Assert.Empty(await repository.GetCompaniesAsync());
    }

    [Fact]
    public async Task SeedExampleApplicationsAsync_LinksCompanies()
    {
        var repository = new FakeJobApplicationRepository();
        var service = new JobApplicationService(repository);

        var count = await service.SeedExampleApplicationsAsync();

        Assert.True(count > 0);
        var apps = await repository.GetAllAsync();
        var companies = await repository.GetCompaniesAsync();
        Assert.All(apps, a => Assert.NotNull(a.CompanyId));
        Assert.All(apps, a => Assert.Contains(companies, c => c.Id == a.CompanyId));
    }

    [Fact]
    public async Task AddApplicationAsync_WithConsideringStatus_StoresSavedDate()
    {
        var repository = new FakeJobApplicationRepository();
        var service = new JobApplicationService(repository);
        var savedAt = Now.AddDays(-5);

        await service.AddApplicationAsync(
            "Company", "Developer", WorkModel.Remote, "Lisboa", "LinkedIn",
            savedAt: savedAt, status: ApplicationStatus.Considering);

        var app = Assert.Single(await repository.GetAllAsync());
        Assert.Equal(ApplicationStatus.Considering, app.CurrentStatus);
        Assert.Equal(savedAt, app.SavedAt);
        Assert.Equal(savedAt, app.AppliedAt);
    }

    [Fact]
    public async Task GetPossibleGhostsAsync_ConsideringApplication_DoesNotReturnIt()
    {
        var considering = new JobApplication("Company", "Developer", WorkModel.Remote,
            savedAt: Now.AddDays(-90), status: ApplicationStatus.Considering);
        var service = CreateService(considering);

        var ghosts = await service.GetPossibleGhostsAsync(now: Now);

        Assert.Empty(ghosts);
    }

    [Fact]
    public async Task GetDueFollowUpsAsync_ConsideringApplication_ReturnsItWhenDue()
    {
        var considering = new JobApplication("Company", "Developer", WorkModel.Remote,
            followUpAt: Now.AddDays(-1), savedAt: Now.AddDays(-10),
            status: ApplicationStatus.Considering);
        var service = CreateService(considering);

        var followUps = await service.GetDueFollowUpsAsync(now: Now);

        Assert.Single(followUps);
        Assert.Same(considering, followUps[0]);
    }

    [Fact]
    public async Task GetStatisticsAsync_ConsideringApplication_CountsSeparately()
    {
        var applied = new JobApplication("Company A", "Dev", WorkModel.Remote);
        var considering = new JobApplication("Company B", "Dev", WorkModel.Remote,
            status: ApplicationStatus.Considering);
        var service = CreateService(applied, considering);

        var stats = await service.GetStatisticsAsync();

        Assert.Equal(1, stats.TotalApplications);
        Assert.Equal(1, stats.ConsideringCount);
        Assert.Contains(stats.StatusCounts, s => s.Status == ApplicationStatus.Considering && s.Count == 1);
    }

    [Fact]
    public async Task ImportApplicationsAsync_ConsideringStatus_UsesSavedDate()
    {
        var savedAt = new DateTimeOffset(2026, 11, 15, 0, 0, 0, TimeSpan.Zero);
        var items = new List<ImportedApplication>
        {
            new()
            {
                CompanyName = "Acme",
                RoleTitle = "Dev",
                WorkModel = WorkModel.Remote,
                AppliedAt = savedAt,
                Status = ApplicationStatus.Considering
            }
        };
        var repository = new FakeJobApplicationRepository();
        var service = new JobApplicationService(repository);

        var result = await service.ImportApplicationsAsync(items);

        Assert.Equal(1, result.Imported);
        var app = Assert.Single(await repository.GetAllAsync());
        Assert.Equal(ApplicationStatus.Considering, app.CurrentStatus);
        Assert.Equal(savedAt, app.SavedAt);
        Assert.Equal(savedAt, app.AppliedAt);
        Assert.Empty(app.StatusHistory);
    }

    [Fact]
    public async Task ImportApplicationsAsync_ConsideringStatus_IgnoresInterviewDates()
    {
        var savedAt = new DateTimeOffset(2026, 11, 15, 0, 0, 0, TimeSpan.Zero);
        var items = new List<ImportedApplication>
        {
            new()
            {
                CompanyName = "Acme",
                RoleTitle = "Dev",
                WorkModel = WorkModel.Remote,
                AppliedAt = savedAt,
                Status = ApplicationStatus.Considering,
                InterviewDates = new Dictionary<int, DateTimeOffset> { [1] = savedAt.AddDays(5) }
            }
        };
        var repository = new FakeJobApplicationRepository();
        var service = new JobApplicationService(repository);

        var result = await service.ImportApplicationsAsync(items);

        Assert.Equal(1, result.Imported);
        var app = Assert.Single(await repository.GetAllAsync());
        Assert.Equal(ApplicationStatus.Considering, app.CurrentStatus);
        Assert.Empty(app.Interviews);
    }

    [Fact]
    public async Task ImportApplicationsAsync_UpdateConsideringToApplied_KeepsInterviewDates()
    {
        var appliedAt = new DateTimeOffset(2026, 11, 15, 0, 0, 0, TimeSpan.Zero);
        var existing = new JobApplication("Acme", "Dev", WorkModel.Remote,
            savedAt: appliedAt, status: ApplicationStatus.Considering);
        var items = new List<ImportedApplication>
        {
            new()
            {
                CompanyName = "Acme",
                RoleTitle = "Dev",
                WorkModel = WorkModel.Remote,
                AppliedAt = appliedAt,
                Status = ApplicationStatus.Applied,
                InterviewDates = new Dictionary<int, DateTimeOffset> { [1] = appliedAt.AddDays(3) }
            }
        };
        var repository = new FakeJobApplicationRepository();
        repository.Seed(new[] { existing });
        var service = new JobApplicationService(repository);

        var result = await service.ImportApplicationsAsync(items, new[] { items[0] });

        Assert.Equal(1, result.Updated);
        Assert.Equal(ApplicationStatus.Applied, existing.CurrentStatus);
        Assert.Equal(appliedAt, existing.AppliedAt);
        Assert.Single(existing.Interviews);
    }

    [Fact]
    public async Task ImportApplicationsAsync_UpdateConsideringStaysConsidering_DropsInterviewDates()
    {
        var savedAt = new DateTimeOffset(2026, 11, 15, 0, 0, 0, TimeSpan.Zero);
        var existing = new JobApplication("Acme", "Dev", WorkModel.Remote,
            savedAt: savedAt, status: ApplicationStatus.Considering);
        var items = new List<ImportedApplication>
        {
            new()
            {
                CompanyName = "Acme",
                RoleTitle = "Dev",
                WorkModel = WorkModel.Remote,
                AppliedAt = savedAt,
                Status = ApplicationStatus.Considering,
                InterviewDates = new Dictionary<int, DateTimeOffset> { [1] = savedAt.AddDays(5) }
            }
        };
        var repository = new FakeJobApplicationRepository();
        repository.Seed(new[] { existing });
        var service = new JobApplicationService(repository);

        var result = await service.ImportApplicationsAsync(items, new[] { items[0] });

        Assert.Equal(1, result.Updated);
        Assert.Equal(ApplicationStatus.Considering, existing.CurrentStatus);
        Assert.Empty(existing.Interviews);
    }

    private static JobApplicationService CreateService(params JobApplication[] apps)
    {
        var repository = new FakeJobApplicationRepository();
        repository.Seed(apps);
        return new JobApplicationService(repository);
    }

    private class FakeJobApplicationRepository : IJobApplicationRepository
    {
        private readonly List<JobApplication> _apps = new();
        private readonly List<Company> _companies = new();
        private int _nextCompanyId = 1;

        public void Seed(IEnumerable<JobApplication> apps)
        {
            _apps.AddRange(apps);
        }

        public void SeedCompanies(IEnumerable<Company> companies)
        {
            foreach (var company in companies)
            {
                if (company.Id == 0)
                {
                    company.AssignId(_nextCompanyId++);
                }

                _companies.Add(company);
            }
        }

        public Task<List<JobApplication>> GetAllAsync()
        {
            return Task.FromResult(_apps.ToList());
        }

        public Task<JobApplication?> GetByIdAsync(int id)
        {
            return Task.FromResult(_apps.FirstOrDefault(a => a.Id == id));
        }

        public Task<List<Company>> GetCompaniesAsync()
        {
            return Task.FromResult(_companies.ToList());
        }

        public Task AddCompanyAsync(Company company)
        {
            _companies.Add(company);
            return Task.CompletedTask;
        }

        public Task AddAsync(JobApplication application)
        {
            _apps.Add(application);
            return Task.CompletedTask;
        }

        public Task UpdateAsync(JobApplication application)
        {
            return Task.CompletedTask;
        }

        public Task DeleteAsync(JobApplication application)
        {
            _apps.Remove(application);
            return Task.CompletedTask;
        }

        public Task DeleteCompaniesWithoutApplicationsAsync()
        {
            var usedCompanyIds = _apps
                .Where(a => a.CompanyId.HasValue)
                .Select(a => a.CompanyId!.Value)
                .ToHashSet();
            _companies.RemoveAll(c => !usedCompanyIds.Contains(c.Id));
            return Task.CompletedTask;
        }

        public Task SaveChangesAsync()
        {
            foreach (var company in _companies.Where(c => c.Id == 0))
            {
                company.AssignId(_nextCompanyId++);
            }

            return Task.CompletedTask;
        }
    }
}
