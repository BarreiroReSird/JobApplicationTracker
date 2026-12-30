using JobTracker.Domain.Enums;

namespace JobTracker.Domain.Entities;

public class JobApplication
{
    private readonly List<StatusHistory> _statusHistory = new();
    private readonly List<Interview> _interviews = new();

    public int Id { get; private set; }

    public string CompanyName { get; private set; } = string.Empty;

    public int? CompanyId { get; private set; }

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

    public DateTimeOffset SavedAt { get; private set; }

    public DateTimeOffset? RejectedAt { get; private set; }

    public DateTimeOffset? HiredAt { get; private set; }

    public DateTimeOffset LastUpdatedAt { get; private set; }

    public string Notes { get; private set; } = string.Empty;

    public IReadOnlyCollection<StatusHistory> StatusHistory => _statusHistory.AsReadOnly();

    public IReadOnlyCollection<Interview> Interviews => _interviews.AsReadOnly();

    public int InterviewCount => _interviews.Count;

    public int? ContractMonths { get; private set; }

    public DateTimeOffset? FollowUpAt { get; private set; }

    public DateTimeOffset? ReplyReceivedAt { get; private set; }

    public DateTimeOffset? InterviewDate1 => GetInterviewDate(1);

    public DateTimeOffset? InterviewDate2 => GetInterviewDate(2);

    public DateTimeOffset? InterviewDate3 => GetInterviewDate(3);

    public DateTimeOffset? InterviewDate4 => GetInterviewDate(4);

    public DateTimeOffset? InterviewDate5 => GetInterviewDate(5);

    public string HiredDisplay => HiredAt.HasValue
        ? HiredAt.Value.ToString("yyyy-MM-dd")
        : RejectedAt.HasValue ? "Cancelled" : string.Empty;

    public int DaysElapsed
    {
        get
        {
            var end = RejectedAt ?? DateTimeOffset.UtcNow;
            var days = (int)(end.Date - AppliedAt.Date).TotalDays;
            return days < 0 ? 0 : days;
        }
    }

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
        string? postLink = null,
        string? companyWebsite = null,
        int? contractMonths = null,
        DateTimeOffset? followUpAt = null,
        DateTimeOffset? savedAt = null,
        ApplicationStatus status = ApplicationStatus.Applied)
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

        if (status is not (ApplicationStatus.Applied or ApplicationStatus.Considering))
        {
            throw new ArgumentException("Initial status must be Applied or Considering.", nameof(status));
        }

        CompanyName = normalizedCompanyName;
        RoleTitle = normalizedRoleTitle;
        WorkModel = workModel;
        Location = NormalizeText(location);
        Source = NormalizeText(source);
        PostLink = NormalizeUrl(postLink, nameof(postLink));
        CompanyWebsite = NormalizeUrl(companyWebsite, nameof(companyWebsite));
        TechStack = NormalizeText(techStack);
        SalaryRange = NormalizeText(salaryRange);
        AskedSalaryRange = NormalizeText(askedSalaryRange);
        ContractMonths = contractMonths;
        FollowUpAt = followUpAt?.ToUniversalTime();
        Notes = NormalizeText(notes);
        CurrentStatus = status;

        if (status == ApplicationStatus.Considering)
        {
            var savedAtValue = savedAt ?? appliedAt ?? DateTimeOffset.UtcNow;
            if (savedAtValue == default)
            {
                throw new ArgumentException("Saved at must be a valid timestamp.", nameof(savedAt));
            }

            if (savedAtValue.Date > DateTimeOffset.UtcNow.Date)
            {
                throw new ArgumentException("Saved at cannot be in the future.", nameof(savedAt));
            }

            SavedAt = savedAtValue.ToUniversalTime();
            AppliedAt = SavedAt;
            LastUpdatedAt = SavedAt;
            return;
        }

        var appliedAtValue = appliedAt ?? DateTimeOffset.UtcNow;
        if (appliedAtValue == default)
        {
            throw new ArgumentException("Applied at must be a valid timestamp.", nameof(appliedAt));
        }

        if (appliedAtValue.Date > DateTimeOffset.UtcNow.Date)
        {
            throw new ArgumentException("Applied at cannot be in the future.", nameof(appliedAt));
        }

        var savedAtOrApplied = savedAt ?? appliedAtValue;
        if (savedAtOrApplied == default)
        {
            throw new ArgumentException("Saved at must be a valid timestamp.", nameof(savedAt));
        }

        if (savedAtOrApplied.Date > DateTimeOffset.UtcNow.Date)
        {
            throw new ArgumentException("Saved at cannot be in the future.", nameof(savedAt));
        }

        SavedAt = savedAtOrApplied.ToUniversalTime();
        AppliedAt = appliedAtValue.ToUniversalTime();
        LastUpdatedAt = AppliedAt;
    }

    public void UpdateStatus(
        ApplicationStatus newStatus,
        string? notes = null,
        DateTimeOffset? changedAt = null,
        DateTimeOffset? appliedAt = null)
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

        ValidateTimestamp(changedAtValue, nameof(changedAt));

        DateTimeOffset? appliedAtValue = null;
        if (appliedAt.HasValue)
        {
            if (appliedAt.Value == default)
            {
                throw new ArgumentException("Applied at must be a valid timestamp.", nameof(appliedAt));
            }

            ValidateTimestamp(appliedAt.Value, nameof(appliedAt));
            appliedAtValue = appliedAt.Value.ToUniversalTime();
        }

        if (newStatus == ApplicationStatus.Applied && CurrentStatus == ApplicationStatus.Considering)
        {
            AppliedAt = appliedAtValue ?? changedAtValue.ToUniversalTime();
        }

        var history = new StatusHistory(Id, CurrentStatus, newStatus, notes, changedAtValue);
        _statusHistory.Add(history);
        CurrentStatus = newStatus;
        LastUpdatedAt = changedAtValue.ToUniversalTime();

        if (newStatus == ApplicationStatus.Rejected)
        {
            RejectedAt = LastUpdatedAt;
        }

        if (newStatus == ApplicationStatus.Interview && !ReplyReceivedAt.HasValue)
        {
            ReplyReceivedAt = LastUpdatedAt;
        }
    }

    public void MarkAsHired(DateTimeOffset hiredAt)
    {
        if (hiredAt == default)
        {
            throw new ArgumentException("Hired at must be a valid timestamp.", nameof(hiredAt));
        }

        if (hiredAt.Date < AppliedAt.Date)
        {
            throw new ArgumentException("Hired at cannot be before the applied date.", nameof(hiredAt));
        }

        HiredAt = hiredAt.ToUniversalTime();
    }

    public void AssignCompany(int companyId)
    {
        if (companyId <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(companyId), "Company id must be positive.");
        }

        CompanyId = companyId;
    }

    public void AddInterview(int round, DateTimeOffset date)
    {
        if (CurrentStatus == ApplicationStatus.Considering)
        {
            throw new InvalidOperationException("Considering applications cannot have interview dates.");
        }

        if (_interviews.Any(i => i.Round == round))
        {
            throw new InvalidOperationException($"Interview round {round} already exists.");
        }

        if (date.Date < AppliedAt.Date)
        {
            throw new ArgumentException("Interview date cannot be before the applied date.", nameof(date));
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
        string? postLink = null,
        string? companyWebsite = null,
        int? contractMonths = null,
        DateTimeOffset? followUpAt = null)
    {
        var updatedAtValue = updatedAt ?? DateTimeOffset.UtcNow;
        if (updatedAtValue == default)
        {
            throw new ArgumentException("Updated at must be a valid timestamp.", nameof(updatedAt));
        }

        if (updatedAtValue.ToUniversalTime() > DateTimeOffset.UtcNow)
        {
            throw new ArgumentException("Updated at cannot be in the future.", nameof(updatedAt));
        }

        Location = NormalizeText(location);
        Source = NormalizeText(source);
        PostLink = NormalizeUrl(postLink, nameof(postLink));
        CompanyWebsite = NormalizeUrl(companyWebsite, nameof(companyWebsite));
        TechStack = NormalizeText(techStack);
        SalaryRange = NormalizeText(salaryRange);
        AskedSalaryRange = NormalizeText(askedSalaryRange);
        ContractMonths = contractMonths;
        FollowUpAt = followUpAt?.ToUniversalTime();
        Notes = NormalizeText(notes);
        LastUpdatedAt = updatedAtValue.ToUniversalTime();
    }

    public void Update(
        string companyName,
        string roleTitle,
        WorkModel workModel,
        string? location,
        string? source,
        string? postLink,
        string? companyWebsite,
        string? techStack,
        string? salaryRange,
        string? askedSalaryRange,
        string? notes,
        DateTimeOffset appliedAt,
        IReadOnlyList<DateTimeOffset?> interviewDates,
        int? contractMonths = null,
        DateTimeOffset? rejectedAt = null,
        DateTimeOffset? hiredAt = null,
        DateTimeOffset? followUpAt = null,
        DateTimeOffset? savedAt = null)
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

        if (appliedAt == default)
        {
            throw new ArgumentException("Applied at must be a valid timestamp.", nameof(appliedAt));
        }

        if (appliedAt.Date > DateTimeOffset.UtcNow.Date)
        {
            throw new ArgumentException("Applied at cannot be in the future.", nameof(appliedAt));
        }

        if (savedAt.HasValue)
        {
            if (savedAt.Value == default)
            {
                throw new ArgumentException("Saved at must be a valid timestamp.", nameof(savedAt));
            }

            if (savedAt.Value.Date > DateTimeOffset.UtcNow.Date)
            {
                throw new ArgumentException("Saved at cannot be in the future.", nameof(savedAt));
            }
        }

        if (rejectedAt.HasValue && rejectedAt.Value.Date < appliedAt.Date)
        {
            throw new ArgumentException("Rejected at cannot be before the applied date.", nameof(rejectedAt));
        }

        if (hiredAt.HasValue && hiredAt.Value.Date < appliedAt.Date)
        {
            throw new ArgumentException("Hired at cannot be before the applied date.", nameof(hiredAt));
        }

        for (var i = 0; i < interviewDates.Count && i < 5; i++)
        {
            var interviewDate = interviewDates[i];
            if (interviewDate.HasValue && interviewDate.Value.Date < appliedAt.Date)
            {
                throw new ArgumentException("Interview dates cannot be before the applied date.", nameof(interviewDates));
            }
        }

        if (CurrentStatus == ApplicationStatus.Considering && interviewDates.Any(d => d.HasValue))
        {
            throw new ArgumentException("Considering applications cannot have interview dates.", nameof(interviewDates));
        }

        CompanyName = normalizedCompanyName;
        RoleTitle = normalizedRoleTitle;
        WorkModel = workModel;
        Location = NormalizeText(location);
        Source = NormalizeText(source);
        PostLink = NormalizeUrl(postLink, nameof(postLink));
        CompanyWebsite = NormalizeUrl(companyWebsite, nameof(companyWebsite));
        TechStack = NormalizeText(techStack);
        SalaryRange = NormalizeText(salaryRange);
        AskedSalaryRange = NormalizeText(askedSalaryRange);
        Notes = NormalizeText(notes);
        SavedAt = savedAt?.ToUniversalTime() ?? SavedAt;
        AppliedAt = appliedAt.ToUniversalTime();
        ContractMonths = contractMonths;
        FollowUpAt = followUpAt?.ToUniversalTime();
        RejectedAt = rejectedAt?.ToUniversalTime();
        HiredAt = hiredAt?.ToUniversalTime();
        LastUpdatedAt = DateTimeOffset.UtcNow;

        _interviews.Clear();
        for (var round = 1; round <= interviewDates.Count && round <= 5; round++)
        {
            var date = interviewDates[round - 1];
            if (date.HasValue)
            {
                _interviews.Add(new Interview(Id, round, date.Value));
            }
        }
    }

    private static bool IsTransitionAllowed(ApplicationStatus fromStatus, ApplicationStatus toStatus)
    {
        if (fromStatus == ApplicationStatus.Considering)
        {
            return toStatus == ApplicationStatus.Applied;
        }

        if (fromStatus == ApplicationStatus.Rejected)
        {
            return false;
        }

        if (fromStatus == ApplicationStatus.Ghosted)
        {
            return toStatus is ApplicationStatus.Interview or ApplicationStatus.Rejected;
        }

        return toStatus is ApplicationStatus.Interview
            or ApplicationStatus.Rejected
            or ApplicationStatus.Ghosted;
    }

    private static void ValidateTimestamp(DateTimeOffset value, string paramName)
    {
        if (value.ToUniversalTime() > DateTimeOffset.UtcNow)
        {
            throw new ArgumentException("Changed at cannot be in the future.", paramName);
        }
    }

    private static string NormalizeUrl(string? value, string paramName)
    {
        var trimmed = NormalizeText(value);
        if (trimmed.Length == 0)
        {
            return string.Empty;
        }

        var candidate = trimmed.Contains("://", StringComparison.Ordinal)
            ? trimmed
            : $"https://{trimmed}";

        if (!Uri.TryCreate(candidate, UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
        {
            throw new ArgumentException($"{paramName} must be a valid http or https URL.", paramName);
        }

        var port = uri.IsDefaultPort ? string.Empty : $":{uri.Port}";
        var path = uri.AbsolutePath == "/" ? string.Empty : uri.AbsolutePath;
        return $"{uri.Scheme.ToLowerInvariant()}://{uri.Host.ToLowerInvariant()}{port}{path}{uri.Query}{uri.Fragment}";
    }

    private static string NormalizeText(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? string.Empty : value.Trim();
    }
}
