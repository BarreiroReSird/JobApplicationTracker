using JobTracker.Domain.Enums;

namespace JobTracker.Domain.Entities;

public class JobApplication
{
    private readonly List<StatusHistory> _statusHistory = new();
    private readonly List<Interview> _interviews = new();

    public int Id { get; private set; }

    public string CompanyName { get; private set; } = string.Empty;

    public string JobTitle { get; private set; } = string.Empty;

    public string RoleTitle { get; private set; } = string.Empty;

    public WorkModel WorkModel { get; private set; }

    public string Location { get; private set; } = string.Empty;

    public string Source { get; private set; } = string.Empty;

    public string PostLink { get; private set; } = string.Empty;

    public string CompanyWebsite { get; private set; } = string.Empty;

    public string TechStack { get; private set; } = string.Empty;

    public string SalaryRange { get; private set; } = string.Empty;

    public string AskedSalaryRange { get; private set; } = string.Empty;

    public ApplicationStatus CurrentStatus { get; private set; }

    public DateTimeOffset AppliedAt { get; private set; }

    public DateTimeOffset? RejectedAt { get; private set; }

    public DateTimeOffset? HiredAt { get; private set; }

    public DateTimeOffset LastUpdatedAt { get; private set; }

    public string Notes { get; private set; } = string.Empty;

    public IReadOnlyCollection<StatusHistory> StatusHistory => _statusHistory.AsReadOnly();

    public IReadOnlyCollection<Interview> Interviews => _interviews.AsReadOnly();

    public int InterviewCount => _interviews.Count;

    public int MonthsSinceApplied =>
        Math.Max(0, (int)((DateTimeOffset.UtcNow - AppliedAt).TotalDays / 30));

    public DateTimeOffset? InterviewDate1 => GetInterviewDate(1);

    public DateTimeOffset? InterviewDate2 => GetInterviewDate(2);

    public DateTimeOffset? InterviewDate3 => GetInterviewDate(3);

    public DateTimeOffset? InterviewDate4 => GetInterviewDate(4);

    public DateTimeOffset? InterviewDate5 => GetInterviewDate(5);

    private JobApplication()
    {
    }

    public JobApplication(
        string companyName,
        string roleTitle,
        WorkModel workModel,
        string? location = null,
        string? source = null,
        string? techStack = null,
        string? salaryRange = null,
        string? askedSalaryRange = null,
        string? notes = null,
        DateTimeOffset? appliedAt = null,
        string? jobTitle = null,
        string? postLink = null,
        string? companyWebsite = null)
    {
        var normalizedCompanyName = NormalizeText(companyName);
        if (string.IsNullOrEmpty(normalizedCompanyName))
        {
            throw new ArgumentException("Company name is required.", nameof(companyName));
        }

        var normalizedRoleTitle = NormalizeText(roleTitle);
        if (string.IsNullOrEmpty(normalizedRoleTitle))
        {
            throw new ArgumentException("Role title is required.", nameof(roleTitle));
        }

        if (!Enum.IsDefined(typeof(WorkModel), workModel))
        {
            throw new ArgumentException("Work model must be a valid work model.", nameof(workModel));
        }

        var appliedAtValue = appliedAt ?? DateTimeOffset.UtcNow;
        if (appliedAtValue == default)
        {
            throw new ArgumentException("Applied at must be a valid timestamp.", nameof(appliedAt));
        }

        CompanyName = normalizedCompanyName;
        JobTitle = NormalizeText(jobTitle);
        RoleTitle = normalizedRoleTitle;
        WorkModel = workModel;
        Location = NormalizeText(location);
        Source = NormalizeText(source);
        PostLink = NormalizeText(postLink);
        CompanyWebsite = NormalizeText(companyWebsite);
        TechStack = NormalizeText(techStack);
        SalaryRange = NormalizeText(salaryRange);
        AskedSalaryRange = NormalizeText(askedSalaryRange);
        Notes = NormalizeText(notes);
        CurrentStatus = ApplicationStatus.Applied;
        AppliedAt = appliedAtValue.ToUniversalTime();
        LastUpdatedAt = AppliedAt;
    }

    public void UpdateStatus(ApplicationStatus newStatus, string? notes = null, DateTimeOffset? changedAt = null)
    {
        if (!Enum.IsDefined(typeof(ApplicationStatus), newStatus))
        {
            throw new ArgumentException("New status must be a valid application status.", nameof(newStatus));
        }

        if (newStatus == CurrentStatus)
        {
            throw new InvalidOperationException("Application is already in this status.");
        }

        if (!IsTransitionAllowed(CurrentStatus, newStatus))
        {
            throw new InvalidOperationException($"Cannot move application from {CurrentStatus} to {newStatus}.");
        }

        var changedAtValue = changedAt ?? DateTimeOffset.UtcNow;
        if (changedAtValue == default)
        {
            throw new ArgumentException("Changed at must be a valid timestamp.", nameof(changedAt));
        }

        var history = new StatusHistory(Id, CurrentStatus, newStatus, notes, changedAtValue);
        _statusHistory.Add(history);
        CurrentStatus = newStatus;
        LastUpdatedAt = changedAtValue.ToUniversalTime();

        if (newStatus == ApplicationStatus.Rejected)
        {
            RejectedAt = LastUpdatedAt;
        }
        else if (newStatus == ApplicationStatus.Offer)
        {
            HiredAt = LastUpdatedAt;
        }
    }

    public void AddInterview(int round, DateTimeOffset date)
    {
        if (_interviews.Any(i => i.Round == round))
        {
            throw new InvalidOperationException($"Interview round {round} already exists.");
        }

        _interviews.Add(new Interview(Id, round, date));
    }

    private DateTimeOffset? GetInterviewDate(int round)
    {
        return _interviews
            .Where(i => i.Round == round)
            .Select(i => (DateTimeOffset?)i.Date)
            .FirstOrDefault();
    }

    public IReadOnlyCollection<ApplicationStatus> GetAllowedNextStatuses()
    {
        return Enum.GetValues<ApplicationStatus>()
            .Where(s => s != CurrentStatus && IsTransitionAllowed(CurrentStatus, s))
            .ToList();
    }

    public void UpdateDetails(
        string? location,
        string? source,
        string? techStack,
        string? salaryRange,
        string? notes = null,
        DateTimeOffset? updatedAt = null,
        string? askedSalaryRange = null,
        string? jobTitle = null,
        string? postLink = null,
        string? companyWebsite = null)
    {
        var updatedAtValue = updatedAt ?? DateTimeOffset.UtcNow;
        if (updatedAtValue == default)
        {
            throw new ArgumentException("Updated at must be a valid timestamp.", nameof(updatedAt));
        }

        Location = NormalizeText(location);
        Source = NormalizeText(source);
        JobTitle = NormalizeText(jobTitle);
        PostLink = NormalizeText(postLink);
        CompanyWebsite = NormalizeText(companyWebsite);
        TechStack = NormalizeText(techStack);
        SalaryRange = NormalizeText(salaryRange);
        AskedSalaryRange = NormalizeText(askedSalaryRange);
        Notes = NormalizeText(notes);
        LastUpdatedAt = updatedAtValue.ToUniversalTime();
    }

    private static bool IsTransitionAllowed(ApplicationStatus fromStatus, ApplicationStatus toStatus)
    {
        if (fromStatus is ApplicationStatus.Offer or ApplicationStatus.Rejected or ApplicationStatus.Withdrawn)
        {
            return false;
        }

        if (fromStatus == ApplicationStatus.Ghosted)
        {
            return toStatus is ApplicationStatus.Screening
                or ApplicationStatus.TechnicalTest
                or ApplicationStatus.Interview
                or ApplicationStatus.Rejected;
        }

        if (fromStatus is ApplicationStatus.Applied or ApplicationStatus.Screening or ApplicationStatus.TechnicalTest or ApplicationStatus.Interview)
        {
            return toStatus is ApplicationStatus.Screening
                or ApplicationStatus.TechnicalTest
                or ApplicationStatus.Interview
                or ApplicationStatus.Offer
                or ApplicationStatus.Rejected
                or ApplicationStatus.Ghosted
                or ApplicationStatus.Withdrawn;
        }

        return false;
    }

    private static string NormalizeText(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? string.Empty : value.Trim();
    }
}
