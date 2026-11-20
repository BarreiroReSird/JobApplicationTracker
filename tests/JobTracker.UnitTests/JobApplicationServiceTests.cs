using JobTracker.Application.Interfaces;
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

        public Task SaveChangesAsync()
        {
            return Task.CompletedTask;
        }
    }
}
