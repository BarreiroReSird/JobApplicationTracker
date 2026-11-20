using System.Globalization;
using System.Text;
using JobTracker.Application.Models;
using JobTracker.Domain.Enums;

namespace JobTracker.Application.Services;

public static class CareerCsvImporter
{
    public static List<ImportedApplication> Parse(string csvContent)
    {
        var lines = csvContent.Split('\n');
        var items = new List<ImportedApplication>();

        var headerIndex = -1;
        List<string>? headerFields = null;
        for (var i = 0; i < lines.Length; i++)
        {
            var fields = ParseCsvLine(lines[i]);
            if (fields.Any(f => f.Trim() == "Empresa") && fields.Any(f => f.Trim() == "Data Submissao"))
            {
                headerIndex = i;
                headerFields = fields;
                break;
            }
        }

        if (headerIndex < 0 || headerFields == null)
        {
            return items;
        }

        var columns = new Dictionary<string, int>();
        for (var i = 0; i < headerFields.Count; i++)
        {
            var name = headerFields[i].Trim();
            if (name.Length > 0 && !columns.ContainsKey(name))
            {
                columns[name] = i;
            }
        }

        for (var i = headerIndex + 1; i < lines.Length; i++)
        {
            var fields = ParseCsvLine(lines[i]);
            if (fields.All(f => string.IsNullOrWhiteSpace(f)))
            {
                continue;
            }

            var item = MapRow(fields, columns);
            if (item != null)
            {
                items.Add(item);
            }
        }

        return items;
    }

    private static ImportedApplication? MapRow(List<string> fields, Dictionary<string, int> columns)
    {
        var company = CleanValue(GetField(fields, columns, "Empresa"));
        var role = CleanValue(GetField(fields, columns, "Cargo"));
        if (role.Length == 0)
        {
            role = CleanValue(GetField(fields, columns, "Vaga"));
        }

        if (company.Length == 0 || role.Length == 0)
        {
            return null;
        }

        var appliedAt = ParseDate(GetField(fields, columns, "Data Submissao"));
        if (appliedAt == null)
        {
            return null;
        }

        var rejectionDate = ParseDate(GetField(fields, columns, "Data Rejeicao"));
        var firstInterviewDate = ParseDate(GetField(fields, columns, "Data Entrevista 1"))
            ?? ParseDate(GetField(fields, columns, "Data Entrevista 2"))
            ?? ParseDate(GetField(fields, columns, "Data Entrevista 3"))
            ?? ParseDate(GetField(fields, columns, "Data Entrevista 4"))
            ?? ParseDate(GetField(fields, columns, "Data Entrevista 5"));

        var linkPost = GetField(fields, columns, "Link Post");
        var state = GetField(fields, columns, "Estado Atual");
        var status = MapStatus(state);

        var item = new ImportedApplication
        {
            CompanyName = company,
            RoleTitle = role,
            WorkModel = MapWorkModel(GetField(fields, columns, "Tipo Presenca")),
            Location = CleanValue(GetField(fields, columns, "Localizacao")),
            Source = linkPost.Contains("linkedin.com", StringComparison.OrdinalIgnoreCase) ? "LinkedIn" : string.Empty,
            SalaryRange = ResolveSalary(
                GetField(fields, columns, "Salario"),
                GetField(fields, columns, "Salario pedido")),
            AppliedAt = appliedAt.Value,
            Status = status,
            StatusChangedAt = status switch
            {
                ApplicationStatus.Rejected => rejectionDate ?? appliedAt,
                ApplicationStatus.Interview => firstInterviewDate ?? appliedAt,
                ApplicationStatus.Offer => ParseDate(GetField(fields, columns, "Data Contratacao")) ?? appliedAt,
                _ => null
            }
        };

        return item;
    }

    private static string GetField(List<string> fields, Dictionary<string, int> columns, string name)
    {
        if (!columns.TryGetValue(name, out var index) || index >= fields.Count)
        {
            return string.Empty;
        }

        return fields[index].Trim();
    }

    private static DateTimeOffset? ParseDate(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        return DateTimeOffset.TryParseExact(
            value.Trim(),
            "dd/MM/yyyy",
            CultureInfo.InvariantCulture,
            DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
            out var result)
            ? result
            : null;
    }

    private static WorkModel MapWorkModel(string presence)
    {
        if (presence.Contains("Remoto", StringComparison.OrdinalIgnoreCase))
        {
            return WorkModel.Remote;
        }

        if (presence.Contains("Presencial", StringComparison.OrdinalIgnoreCase))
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
        if (state.Contains("Rejeit", StringComparison.OrdinalIgnoreCase))
        {
            return ApplicationStatus.Rejected;
        }

        if (state.Contains("Entrevista", StringComparison.OrdinalIgnoreCase))
        {
            return ApplicationStatus.Interview;
        }

        if (state.Contains("Contrat", StringComparison.OrdinalIgnoreCase))
        {
            return ApplicationStatus.Offer;
        }

        return ApplicationStatus.Applied;
    }

    private static string CleanValue(string value)
    {
        return IsInformative(value.Trim()) ? value.Trim() : string.Empty;
    }

    private static string ResolveSalary(string salary, string askedSalary)
    {
        if (IsInformative(salary))
        {
            return salary;
        }

        return IsInformative(askedSalary) ? askedSalary : string.Empty;
    }

    private static readonly string[] EmptyMarkers =
    {
        "Nao divulgado", "Nao perguntado", "Sem resposta", "Nao ocorreu"
    };

    private static bool IsInformative(string value)
    {
        return value.Length > 0 && !EmptyMarkers.Contains(value, StringComparer.OrdinalIgnoreCase);
    }

    private static List<string> ParseCsvLine(string line)
    {
        var fields = new List<string>();
        var current = new StringBuilder();
        var inQuotes = false;

        for (var i = 0; i < line.Length; i++)
        {
            var c = line[i];
            if (inQuotes)
            {
                if (c == '"')
                {
                    if (i + 1 < line.Length && line[i + 1] == '"')
                    {
                        current.Append('"');
                        i++;
                    }
                    else
                    {
                        inQuotes = false;
                    }
                }
                else
                {
                    current.Append(c);
                }
            }
            else if (c == '"')
            {
                inQuotes = true;
            }
            else if (c == ',')
            {
                fields.Add(current.ToString());
                current.Clear();
            }
            else
            {
                current.Append(c);
            }
        }

        fields.Add(current.ToString());
        return fields;
    }
}
