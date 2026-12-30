using System.Globalization;
using System.Text;
using JobTracker.Application.Models;
using JobTracker.Domain.Enums;

namespace JobTracker.Application.Import;

public static class ApplicationTableImporter
{
    public static List<ImportedApplication> Parse(IEnumerable<IReadOnlyList<string>> sourceRows)
    {
        var rows = sourceRows
            .Select(row => row.Select(cell => (cell ?? string.Empty).Trim()).ToList())
            .ToList();

        var items = new List<ImportedApplication>();
        Dictionary<string, int>? columns = null;

        for (var i = 0; i < rows.Count; i++)
        {
            var map = BuildColumnMap(rows[i]);
            if (map.ContainsKey("company") && map.ContainsKey("applied"))
            {
                columns = map;
                for (var r = i + 1; r < rows.Count; r++)
                {
                    if (rows[r].All(string.IsNullOrWhiteSpace))
                    {
                        continue;
                    }

                    var item = MapRow(rows[r], columns, r + 1);
                    if (item != null)
                    {
                        items.Add(item);
                    }
                }

                break;
            }
        }

        return items;
    }

    private static Dictionary<string, int> BuildColumnMap(List<string> header)
    {
        var columns = new Dictionary<string, int>();
        for (var i = 0; i < header.Count; i++)
        {
            var key = NormalizeKey(header[i]);
            if (key.Length == 0)
            {
                continue;
            }

            if (HeaderAliases.TryGetValue(key, out var field) && !columns.ContainsKey(field))
            {
                columns[field] = i;
            }
        }

        return columns;
    }

    private static ImportedApplication? MapRow(List<string> fields, Dictionary<string, int> columns, int rowNumber)
    {
        string Get(string field)
        {
            return columns.TryGetValue(field, out var index) && index < fields.Count
                ? fields[index].Trim()
                : string.Empty;
        }

        var company = CleanValue(Get("company"));
        var jobTitle = CleanValue(Get("jobtitle"));
        var role = CleanValue(Get("role"));
        if (role.Length == 0)
        {
            role = jobTitle;
        }

        var appliedAt = ParseDate(Get("applied"));
        var rejectionDate = ParseDate(Get("rejected"));
        var hiredDate = ParseDate(Get("hired"));
        var followUpAt = ParseDate(Get("followup"));

        var interviewDates = new Dictionary<int, DateTimeOffset>();
        for (var round = 1; round <= 5; round++)
        {
            var interviewDate = ParseDate(Get($"interview{round}"));
            if (interviewDate.HasValue)
            {
                interviewDates[round] = interviewDate.Value;
            }
        }

        var firstInterviewDate = interviewDates.Count > 0
            ? interviewDates.OrderBy(kv => kv.Key).First().Value
            : (DateTimeOffset?)null;

        var hasAnyData =
            IsInformative(Get("company")) ||
            IsInformative(Get("jobtitle")) ||
            IsInformative(Get("role")) ||
            IsInformative(Get("location")) ||
            IsInformative(Get("source")) ||
            IsInformative(Get("postlink")) ||
            IsInformative(Get("companywebsite")) ||
            IsInformative(Get("salary")) ||
            IsInformative(Get("askedsalary")) ||
            IsInformative(Get("status")) ||
            IsInformative(Get("notes")) ||
            appliedAt.HasValue ||
            rejectionDate.HasValue ||
            hiredDate.HasValue ||
            followUpAt.HasValue ||
            interviewDates.Count > 0;

        if (!hasAnyData)
        {
            return null;
        }

        if (company.Length == 0)
        {
            company = "Nao especificado";
        }

        if (role.Length == 0)
        {
            role = "Nao especificado";
        }

        var appliedAtValue = appliedAt
            ?? rejectionDate
            ?? firstInterviewDate
            ?? hiredDate
            ?? DateTimeOffset.UtcNow;

        var linkPost = Get("postlink");
        var source = CleanValue(Get("source"));
        if (source.Length == 0 && linkPost.Contains("linkedin.com", StringComparison.OrdinalIgnoreCase))
        {
            source = "LinkedIn";
        }

        var status = MapStatus(Get("status"));

        return new ImportedApplication
        {
            CompanyName = company,
            RoleTitle = role,
            WorkModel = MapWorkModel(Get("workmodel")),
            Location = CleanValue(Get("location")),
            Source = source,
            PostLink = CleanValue(linkPost),
            CompanyWebsite = CleanValue(Get("companywebsite")),
            SalaryRange = CleanValue(Get("salary")),
            AskedSalaryRange = CleanValue(Get("askedsalary")),
            TechStack = CleanValue(Get("techstack")),
            ContractMonths = ParseContractMonths(Get("contractmonths")),
            FollowUpAt = followUpAt,
            Notes = CleanValue(Get("notes")),
            AppliedAt = appliedAtValue,
            HiredAt = hiredDate,
            Status = status,
            StatusChangedAt = status switch
            {
                ApplicationStatus.Rejected => rejectionDate ?? appliedAtValue,
                ApplicationStatus.Interview => firstInterviewDate ?? appliedAtValue,
                _ => null
            },
            InterviewDates = interviewDates,
            RowNumber = rowNumber
        };
    }

    private static int? ParseContractMonths(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var trimmed = value.Trim();
        if (int.TryParse(trimmed, NumberStyles.Integer, CultureInfo.InvariantCulture, out var months))
        {
            return months >= 0 ? months : null;
        }

        var digits = new string(trimmed.TakeWhile(char.IsDigit).ToArray());
        return int.TryParse(digits, NumberStyles.Integer, CultureInfo.InvariantCulture, out months) && months >= 0
            ? months
            : null;
    }

    private static DateTimeOffset? ParseDate(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var trimmed = value.Trim();
        var formats = new[]
        {
            "dd/MM/yyyy", "d/M/yyyy", "dd-MM-yyyy", "d-M-yyyy", "yyyy-MM-dd",
            "yyyy/MM/dd", "dd/MM/yy", "yyyy-MM-dd HH:mm:ss", "yyyy-MM-ddTHH:mm:ss",
            "dd/MM/yyyy HH:mm:ss", "dd/MM/yyyy HH:mm"
        };

        if (DateTimeOffset.TryParseExact(
                trimmed,
                formats,
                CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
                out var exact))
        {
            return exact;
        }

        return DateTimeOffset.TryParse(
            trimmed,
            CultureInfo.InvariantCulture,
            DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
            out var parsed)
            ? parsed
            : null;
    }

    private static WorkModel MapWorkModel(string presence)
    {
        if (presence.Contains("Remoto", StringComparison.OrdinalIgnoreCase) ||
            presence.Contains("Remote", StringComparison.OrdinalIgnoreCase))
        {
            return WorkModel.Remote;
        }

        if (presence.Contains("Presencial", StringComparison.OrdinalIgnoreCase) ||
            presence.Contains("OnSite", StringComparison.OrdinalIgnoreCase) ||
            presence.Contains("On-site", StringComparison.OrdinalIgnoreCase) ||
            presence.Contains("On site", StringComparison.OrdinalIgnoreCase))
        {
            return WorkModel.OnSite;
        }

        if (presence.Contains("brido", StringComparison.OrdinalIgnoreCase) ||
            presence.Contains("hybrid", StringComparison.OrdinalIgnoreCase))
        {
            return WorkModel.Hybrid;
        }

        return WorkModel.Hybrid;
    }

    private static ApplicationStatus MapStatus(string state)
    {
        if (state.Contains("Rejeit", StringComparison.OrdinalIgnoreCase) ||
            state.Contains("Rejected", StringComparison.OrdinalIgnoreCase))
        {
            return ApplicationStatus.Rejected;
        }

        if (state.Contains("Entrevista", StringComparison.OrdinalIgnoreCase) ||
            state.Contains("Interview", StringComparison.OrdinalIgnoreCase))
        {
            return ApplicationStatus.Interview;
        }

        if (state.Contains("Contrat", StringComparison.OrdinalIgnoreCase) ||
            state.Contains("Hired", StringComparison.OrdinalIgnoreCase))
        {
            return ApplicationStatus.Interview;
        }

        if (state.Contains("Ghost", StringComparison.OrdinalIgnoreCase) ||
            state.Contains("Sem Resposta", StringComparison.OrdinalIgnoreCase))
        {
            return ApplicationStatus.Ghosted;
        }

        if (state.Contains("consider", StringComparison.OrdinalIgnoreCase) ||
            state.Contains("ponder", StringComparison.OrdinalIgnoreCase) ||
            state.Contains("saved", StringComparison.OrdinalIgnoreCase) ||
            state.Contains("shortlist", StringComparison.OrdinalIgnoreCase) ||
            state.Contains("watchlist", StringComparison.OrdinalIgnoreCase) ||
            state.Contains("to apply", StringComparison.OrdinalIgnoreCase))
        {
            return ApplicationStatus.Considering;
        }

        return ApplicationStatus.Applied;
    }

    private static string CleanValue(string value)
    {
        return IsInformative(value.Trim()) ? value.Trim() : string.Empty;
    }

    private static readonly string[] EmptyMarkers =
    {
        "Nao divulgado", "Nao perguntado", "Sem resposta", "Nao ocorreu", "Nao guardado",
        "Not disclosed", "Not asked", "N/A", "Did not occur"
    };

    private static bool IsInformative(string value)
    {
        return value.Length > 0 && !EmptyMarkers.Contains(value, StringComparer.OrdinalIgnoreCase);
    }

    private static readonly Dictionary<string, string> HeaderAliases = new(StringComparer.Ordinal)
    {
        ["empresa"] = "company",
        ["company"] = "company",
        ["companyname"] = "company",
        ["vaga"] = "jobtitle",
        ["jobtitle"] = "jobtitle",
        ["titulodavaga"] = "jobtitle",
        ["cargo"] = "role",
        ["role"] = "role",
        ["roletitle"] = "role",
        ["funcao"] = "role",
        ["modelo"] = "workmodel",
        ["tipopresenca"] = "workmodel",
        ["workmodel"] = "workmodel",
        ["modelodetrabalho"] = "workmodel",
        ["presenca"] = "workmodel",
        ["localizacao"] = "location",
        ["location"] = "location",
        ["local"] = "location",
        ["cidade"] = "location",
        ["origem"] = "source",
        ["source"] = "source",
        ["fonte"] = "source",
        ["canal"] = "source",
        ["linkpost"] = "postlink",
        ["postlink"] = "postlink",
        ["linkdavaga"] = "postlink",
        ["urldavaga"] = "postlink",
        ["linkempresa"] = "companywebsite",
        ["companywebsite"] = "companywebsite",
        ["sitedaempresa"] = "companywebsite",
        ["website"] = "companywebsite",
        ["techstack"] = "techstack",
        ["stack"] = "techstack",
        ["salario"] = "salary",
        ["salary"] = "salary",
        ["salaryrange"] = "salary",
        ["salariopedido"] = "askedsalary",
        ["askedsalary"] = "askedsalary",
        ["askedsalaryrange"] = "askedsalary",
        ["pretensao"] = "askedsalary",
        ["meses"] = "contractmonths",
        ["contractmonths"] = "contractmonths",
        ["mesesdecontrato"] = "contractmonths",
        ["estado"] = "status",
        ["estadoatual"] = "status",
        ["status"] = "status",
        ["currentstatus"] = "status",
        ["datasubmissao"] = "applied",
        ["candidatura"] = "applied",
        ["datacandidatura"] = "applied",
        ["datadecandidatura"] = "applied",
        ["appliedat"] = "applied",
        ["datarejeicao"] = "rejected",
        ["rejeicao"] = "rejected",
        ["rejectedat"] = "rejected",
        ["dataentrevista1"] = "interview1",
        ["entrevista1"] = "interview1",
        ["interview1"] = "interview1",
        ["interview1at"] = "interview1",
        ["dataentrevista2"] = "interview2",
        ["entrevista2"] = "interview2",
        ["interview2"] = "interview2",
        ["interview2at"] = "interview2",
        ["dataentrevista3"] = "interview3",
        ["entrevista3"] = "interview3",
        ["interview3"] = "interview3",
        ["interview3at"] = "interview3",
        ["dataentrevista4"] = "interview4",
        ["entrevista4"] = "interview4",
        ["interview4"] = "interview4",
        ["interview4at"] = "interview4",
        ["dataentrevista5"] = "interview5",
        ["entrevista5"] = "interview5",
        ["interview5"] = "interview5",
        ["interview5at"] = "interview5",
        ["datacontratacao"] = "hired",
        ["contratacao"] = "hired",
        ["hiredat"] = "hired",
        ["datafollowup"] = "followup",
        ["datadefollowup"] = "followup",
        ["followup"] = "followup",
        ["followupat"] = "followup",
        ["ndeentrevistas"] = "interviewcount",
        ["nodeentrevistas"] = "interviewcount",
        ["ndentrevistas"] = "interviewcount",
        ["numeroentrevistas"] = "interviewcount",
        ["interviewcount"] = "interviewcount",
        ["ultimaatualizacao"] = "lastupdated",
        ["lastupdatedat"] = "lastupdated",
        ["notas"] = "notes",
        ["notes"] = "notes"
    };

    private static string NormalizeKey(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }

        var decomposed = value.Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(decomposed.Length);
        foreach (var c in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark)
            {
                continue;
            }

            if (char.IsLetterOrDigit(c))
            {
                builder.Append(char.ToLowerInvariant(c));
            }
        }

        return builder.ToString();
    }
}
