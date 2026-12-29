using JobTracker.Domain.Enums;

namespace JobTracker.Desktop;

public static class UiText
{
    public static string StatusName(ApplicationStatus status)
    {
        return status switch
        {
            ApplicationStatus.Considering => "Considering",
            ApplicationStatus.Applied => "Applied",
            ApplicationStatus.Interview => "In Interview",
            ApplicationStatus.Rejected => "Rejected",
            ApplicationStatus.Ghosted => "No Response",
            _ => status.ToString()
        };
    }

    public static string WorkModelName(WorkModel model)
    {
        return model switch
        {
            WorkModel.Remote => "Remote",
            WorkModel.Hybrid => "Hybrid",
            WorkModel.OnSite => "On-site",
            _ => model.ToString()
        };
    }
}
