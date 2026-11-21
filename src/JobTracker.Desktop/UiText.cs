using JobTracker.Domain.Enums;

namespace JobTracker.Desktop;

public static class UiText
{
    public static string StatusName(ApplicationStatus status)
    {
        return status switch
        {
            ApplicationStatus.Applied => "Enviada",
            ApplicationStatus.Interview => "Em Entrevistas",
            ApplicationStatus.Rejected => "Rejeitado",
            ApplicationStatus.Ghosted => "Sem Resposta",
            _ => status.ToString()
        };
    }

    public static string WorkModelName(WorkModel model)
    {
        return model switch
        {
            WorkModel.Remote => "Remoto",
            WorkModel.Hybrid => "Híbrido",
            WorkModel.OnSite => "Presencial",
            _ => model.ToString()
        };
    }
}
