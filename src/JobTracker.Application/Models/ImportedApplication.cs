using JobTracker.Domain.Enums;

namespace JobTracker.Application.Models;

public class ImportedApplication
{
    public string CompanyName { get; set; } = string.Empty;
    public string RoleTitle { get; set; } = string.Empty;
    public WorkModel WorkModel { get; set; }
    public string Location { get; set; } = string.Empty;
    public string Source { get; set; } = string.Empty;
    public string SalaryRange { get; set; } = string.Empty;
    public DateTimeOffset AppliedAt { get; set; }
    public ApplicationStatus Status { get; set; } = ApplicationStatus.Applied;
    public DateTimeOffset? StatusChangedAt { get; set; }
}
