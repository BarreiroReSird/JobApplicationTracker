using JobTracker.Application.Interfaces;
using JobTracker.Application.Models;
using JobTracker.Domain.Entities;
using JobTracker.Domain.Enums;

namespace JobTracker.Application.Services;

public class JobApplicationService
{
    private readonly IJobApplicationRepository _repository;

    public JobApplicationService(IJobApplicationRepository repository)
    {
        _repository = repository;
    }

    public async Task<List<JobApplication>> GetApplicationsAsync()
    {
        return await _repository.GetAllAsync();
    }

    public async Task AddApplicationAsync(string company, string role, WorkModel workModel, string location, string source)
    {
        var app = new JobApplication(company, role, workModel, location, source);
        await _repository.AddAsync(app);
        await _repository.SaveChangesAsync();
    }

    public async Task UpdateStatusAsync(int id, ApplicationStatus newStatus, string notes)
    {
        var app = await _repository.GetByIdAsync(id);
        if (app == null) return;

        app.UpdateStatus(newStatus, notes);
        await _repository.UpdateAsync(app);
        await _repository.SaveChangesAsync();
    }

    public async Task<List<JobApplication>> GetPossibleGhostsAsync(int inactiveDays = 21, DateTimeOffset? now = null)
    {
        if (inactiveDays <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(inactiveDays), "Inactive days must be greater than zero.");
        }

        var nowValue = now ?? DateTimeOffset.UtcNow;
        var cutoff = nowValue - TimeSpan.FromDays(inactiveDays);
        var apps = await _repository.GetAllAsync();

        return apps
            .Where(a => IsActiveStatus(a.CurrentStatus) && a.LastUpdatedAt < cutoff)
            .ToList();
    }

    public async Task MarkAsGhostedAsync(int id, string? notes = null, DateTimeOffset? changedAt = null)
    {
        var app = await _repository.GetByIdAsync(id);
        if (app == null) return;

        app.UpdateStatus(ApplicationStatus.Ghosted, notes, changedAt);
        await _repository.UpdateAsync(app);
        await _repository.SaveChangesAsync();
    }

    private static bool IsActiveStatus(ApplicationStatus status)
    {
        return status is ApplicationStatus.Applied
            or ApplicationStatus.Screening
            or ApplicationStatus.TechnicalTest
            or ApplicationStatus.Interview;
    }

    public async Task<ApplicationStatistics> GetStatisticsAsync()
    {
        var apps = await _repository.GetAllAsync();
        var stats = new ApplicationStatistics();
        
        stats.TotalApplications = apps.Count;
        stats.RejectedCount = apps.Count(a => a.CurrentStatus == ApplicationStatus.Rejected);
        stats.InterviewCount = apps.Count(a => a.CurrentStatus == ApplicationStatus.Interview);
        stats.OfferCount = apps.Count(a => a.CurrentStatus == ApplicationStatus.Offer);

        // Calculate average response time (from Applied to first status change)
        var respondedApps = apps.Where(a => a.StatusHistory.Any()).ToList();
        if (respondedApps.Any())
        {
            double totalDays = 0;
            foreach (var app in respondedApps)
            {
                var firstChange = app.StatusHistory.OrderBy(h => h.ChangedAt).First();
                var days = (firstChange.ChangedAt - app.AppliedAt).TotalDays;
                totalDays += days;
            }
            stats.AverageResponseDays = Math.Round(totalDays / respondedApps.Count, 1);
        }

        return stats;
    }
}
