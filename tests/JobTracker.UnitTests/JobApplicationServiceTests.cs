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
        var oldApp = new JobApplication("Company", "Developer", WorkModel.Remote, appliedAt: Now.AddDays(-30));
        var service = CreateService(oldApp);

        var ghosts = await service.GetPossibleGhostsAsync(now: Now);

        Assert.Single(ghosts);
        Assert.Same(oldApp, ghosts[0]);
    }

    [Fact]
    public async Task GetPossibleGhostsAsync_RecentlyUpdatedApplication_DoesNotReturnIt()
    {
        var app = new JobApplication("Company", "Developer", WorkModel.Remote, appliedAt: Now.AddDays(-30));
        app.UpdateStatus(ApplicationStatus.Screening, changedAt: Now.AddDays(-5));
        var service = CreateService(app);

        var ghosts = await service.GetPossibleGhostsAsync(now: Now);

        Assert.Empty(ghosts);
    }

    [Fact]
    public async Task GetPossibleGhostsAsync_TerminalStatusApplication_DoesNotReturnIt()
    {
        var rejected = new JobApplication("Company A", "Developer", WorkModel.Remote, appliedAt: Now.AddDays(-30));
        rejected.UpdateStatus(ApplicationStatus.Rejected, changedAt: Now.AddDays(-25));
        var withdrawn = new JobApplication("Company B", "Developer", WorkModel.Remote, appliedAt: Now.AddDays(-30));
        withdrawn.UpdateStatus(ApplicationStatus.Withdrawn, changedAt: Now.AddDays(-25));
        var service = CreateService(rejected, withdrawn);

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
        responded.UpdateStatus(ApplicationStatus.Screening, changedAt: Now.AddDays(-10));
        var interviewed = new JobApplication("Company C", "Dev", WorkModel.Remote);
        interviewed.UpdateStatus(ApplicationStatus.Screening, changedAt: Now.AddDays(-9));
        interviewed.UpdateStatus(ApplicationStatus.Interview, changedAt: Now.AddDays(-3));
        var service = CreateService(silent, responded, interviewed);

        var stats = await service.GetStatisticsAsync();

        Assert.Equal(3, stats.TotalApplications);
        Assert.Equal(66.7, stats.ResponseRate);
        Assert.Equal(33.3, stats.InterviewRate);
        Assert.Equal(1, stats.InterviewCount);
        Assert.Contains(stats.StatusCounts, s => s.Status == ApplicationStatus.Applied && s.Count == 1);
        Assert.Contains(stats.StatusCounts, s => s.Status == ApplicationStatus.Screening && s.Count == 1);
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
    public async Task ImportApplicationsAsync_SkipsDuplicates_AndAppliesStatus()
    {
        var existing = new JobApplication("FC Porto", "Front-end Developer", WorkModel.Remote,
            appliedAt: new DateTimeOffset(2026, 11, 17, 0, 0, 0, TimeSpan.Zero));
        var items = new List<ImportedApplication>
        {
            new()
            {
                CompanyName = "fc porto",
                RoleTitle = "front-end developer",
                WorkModel = WorkModel.OnSite,
                AppliedAt = new DateTimeOffset(2026, 11, 17, 0, 0, 0, TimeSpan.Zero),
                Status = ApplicationStatus.Applied
            },
            new()
            {
                CompanyName = "Emergn",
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

        var imported = await service.ImportApplicationsAsync(items);

        Assert.Equal(1, imported);
        var apps = await repository.GetAllAsync();
        Assert.Equal(2, apps.Count);
        var emergn = apps.First(a => a.CompanyName == "Emergn");
        Assert.Equal(ApplicationStatus.Rejected, emergn.CurrentStatus);
        Assert.Single(emergn.StatusHistory);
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

    private static JobApplicationService CreateService(params JobApplication[] apps)
    {
        var repository = new FakeJobApplicationRepository();
        repository.Seed(apps);
        return new JobApplicationService(repository);
    }

    private class FakeJobApplicationRepository : IJobApplicationRepository
    {
        private readonly List<JobApplication> _apps = new();

        public void Seed(IEnumerable<JobApplication> apps)
        {
            _apps.AddRange(apps);
        }

        public Task<List<JobApplication>> GetAllAsync()
        {
            return Task.FromResult(_apps.ToList());
        }

        public Task<JobApplication?> GetByIdAsync(int id)
        {
            return Task.FromResult(_apps.FirstOrDefault(a => a.Id == id));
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

        public Task SaveChangesAsync()
        {
            return Task.CompletedTask;
        }
    }
}
