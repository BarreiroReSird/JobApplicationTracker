using JobTracker.Domain.Enums;

namespace JobTracker.Domain.Entities;

public class StatusHistory
{
    public int Id { get; private set; }

    public int JobApplicationId { get; private set; }

    public ApplicationStatus FromStatus { get; private set; }

    public ApplicationStatus ToStatus { get; private set; }

    public DateTimeOffset ChangedAt { get; private set; }

    public string Notes { get; private set; } = string.Empty;

    private StatusHistory()
    {
    }

    public StatusHistory(
        int jobApplicationId,
        ApplicationStatus fromStatus,
        ApplicationStatus toStatus,
        string? notes = null,
        DateTimeOffset? changedAt = null)
    {
        if (jobApplicationId <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(jobApplicationId), "Job application id must be greater than zero.");
        }

        if (!Enum.IsDefined(typeof(ApplicationStatus), fromStatus))
        {
            throw new ArgumentException("From status must be a valid application status.", nameof(fromStatus));
        }

        if (!Enum.IsDefined(typeof(ApplicationStatus), toStatus))
        {
            throw new ArgumentException("To status must be a valid application status.", nameof(toStatus));
        }

        if (fromStatus == toStatus)
        {
            throw new ArgumentException("From status and to status must be different.", nameof(toStatus));
        }

        var changedAtValue = changedAt ?? DateTimeOffset.UtcNow;
        if (changedAtValue == default)
        {
            throw new ArgumentException("Changed at must be a valid timestamp.", nameof(changedAt));
        }

        JobApplicationId = jobApplicationId;
        FromStatus = fromStatus;
        ToStatus = toStatus;
        ChangedAt = changedAtValue.ToUniversalTime();
        Notes = string.IsNullOrWhiteSpace(notes) ? string.Empty : notes.Trim();
    }
}
