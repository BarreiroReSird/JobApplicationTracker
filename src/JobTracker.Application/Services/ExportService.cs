using System.Globalization;
using System.Text;
using System.Text.Json;
using JobTracker.Application.Models;
using JobTracker.Domain.Entities;

namespace JobTracker.Application.Services;

public static class ExportService
{
    public static string ApplicationsToCsv(IEnumerable<JobApplication> apps)
    {
        return BuildCsv(apps, ',', includeRecoveryDetails: false);
    }

    public static string ApplicationsToExcelCsv(IEnumerable<JobApplication> apps)
    {
        return BuildCsv(apps, ';', includeRecoveryDetails: false);
    }

    public static string ApplicationsToBackupCsv(IEnumerable<JobApplication> apps)
    {
        return BuildCsv(apps, ',', includeRecoveryDetails: true);
    }

    private static string BuildCsv(IEnumerable<JobApplication> apps, char delimiter, bool includeRecoveryDetails)
    {
        var builder = new StringBuilder();
        var headerFields = new List<string>
        {
            "Company", "JobTitle", "Role", "WorkModel", "Location", "Source", "PostLink",
            "CompanyWebsite", "TechStack", "SalaryRange", "AskedSalaryRange", "ContractMonths",
            "Status", "AppliedAt", "RejectedAt", "Interview1At", "Interview2At", "Interview3At",
            "Interview4At", "Interview5At", "HiredAt", "FollowUpAt", "InterviewCount", "LastUpdatedAt"
        };

        if (includeRecoveryDetails)
        {
            headerFields.Add("Notes");
            headerFields.Add("StatusHistory");
        }

        builder.AppendLine(string.Join(delimiter, headerFields));

        foreach (var app in apps)
        {
            var fields = new List<string>
            {
                EscapeCsv(app.CompanyName, delimiter),
                EscapeCsv(app.JobTitle, delimiter),
                EscapeCsv(app.RoleTitle, delimiter),
                app.WorkModel.ToString(),
                EscapeCsv(app.Location, delimiter),
                EscapeCsv(app.Source, delimiter),
                EscapeCsv(app.PostLink, delimiter),
                EscapeCsv(app.CompanyWebsite, delimiter),
                EscapeCsv(app.TechStack, delimiter),
                EscapeCsv(app.SalaryRange, delimiter),
                EscapeCsv(app.AskedSalaryRange, delimiter),
                app.ContractMonths?.ToString(CultureInfo.InvariantCulture) ?? string.Empty,
                app.CurrentStatus.ToString(),
                FormatDate(app.AppliedAt),
                FormatDate(app.RejectedAt),
                FormatDate(app.InterviewDate1),
                FormatDate(app.InterviewDate2),
                FormatDate(app.InterviewDate3),
                FormatDate(app.InterviewDate4),
                FormatDate(app.InterviewDate5),
                FormatDate(app.HiredAt),
                FormatDate(app.FollowUpAt),
                app.InterviewCount.ToString(CultureInfo.InvariantCulture),
                FormatDate(app.LastUpdatedAt)
            };

            if (includeRecoveryDetails)
            {
                fields.Add(EscapeCsv(app.Notes, delimiter));
                fields.Add(EscapeCsv(SerializeStatusHistory(app), delimiter));
            }

            builder.AppendLine(string.Join(delimiter, fields));
        }

        return builder.ToString();
    }

    private static string SerializeStatusHistory(JobApplication app)
    {
        var history = app.StatusHistory
            .OrderBy(h => h.ChangedAt)
            .Select(h => new
            {
                From = h.FromStatus.ToString(),
                To = h.ToStatus.ToString(),
                ChangedAt = h.ChangedAt.ToString("O", CultureInfo.InvariantCulture),
                h.Notes
            });

        return JsonSerializer.Serialize(history);
    }

    public static string ApplicationsToMarkdown(IEnumerable<JobApplication> apps)
    {
        var builder = new StringBuilder();
        builder.AppendLine("| Company | Job Title | Role | Work Model | Location | Source | Status | Applied At | Rejected At | Interview Dates | Hired At | Follow Up |");
        builder.AppendLine("| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |");

        foreach (var app in apps)
        {
            var interviewDates = string.Join(", ", app.Interviews
                .OrderBy(i => i.Round)
                .Select(i => $"#{i.Round} {i.Date:yyyy-MM-dd}"));

            var row = string.Join(" | ", new[]
            {
                EscapeMarkdown(app.CompanyName),
                EscapeMarkdown(app.JobTitle),
                EscapeMarkdown(app.RoleTitle),
                app.WorkModel.ToString(),
                EscapeMarkdown(app.Location),
                EscapeMarkdown(app.Source),
                app.CurrentStatus.ToString(),
                FormatDate(app.AppliedAt),
                FormatDate(app.RejectedAt),
                EscapeMarkdown(interviewDates),
                FormatDate(app.HiredAt),
                FormatDate(app.FollowUpAt)
            });
            builder.AppendLine($"| {row} |");
        }

        return builder.ToString();
    }

    public static string StatisticsToMarkdown(ApplicationStatistics stats)
    {
        var builder = new StringBuilder();
        builder.AppendLine("# Job Application Statistics");
        builder.AppendLine();
        builder.AppendLine($"- Total applications: {stats.TotalApplications}");
        builder.AppendLine($"- Response rate: {FormatNumber(stats.ResponseRate)}%");
        builder.AppendLine($"- Interview rate: {FormatNumber(stats.InterviewRate)}%");
        builder.AppendLine($"- Ghost rate: {FormatNumber(stats.GhostRate)}%");
        builder.AppendLine($"- Hired: {stats.HiredCount}");
        builder.AppendLine($"- Average response days: {FormatNumber(stats.AverageResponseDays)}");
        builder.AppendLine($"- Average interview days: {FormatNumber(stats.AverageInterviewDays)}");
        builder.AppendLine($"- Average rejection days: {FormatNumber(stats.AverageRejectionDays)}");
        builder.AppendLine();

        builder.AppendLine("## Status counts");
        builder.AppendLine();
        builder.AppendLine("| Status | Count |");
        builder.AppendLine("| --- | --- |");
        foreach (var item in stats.StatusCounts)
        {
            builder.AppendLine($"| {item.Status} | {item.Count} |");
        }
        builder.AppendLine();

        builder.AppendLine("## Top sources");
        builder.AppendLine();
        builder.AppendLine("| Source | Count |");
        builder.AppendLine("| --- | --- |");
        foreach (var item in stats.TopSources)
        {
            builder.AppendLine($"| {item.Name} | {item.Count} |");
        }
        builder.AppendLine();

        builder.AppendLine("## Top tech tags");
        builder.AppendLine();
        builder.AppendLine("| Tag | Count |");
        builder.AppendLine("| --- | --- |");
        foreach (var item in stats.TopTechTags)
        {
            builder.AppendLine($"| {item.Name} | {item.Count} |");
        }
        builder.AppendLine();

        builder.AppendLine("## Applications per month");
        builder.AppendLine();
        builder.AppendLine("| Month | Count |");
        builder.AppendLine("| --- | --- |");
        foreach (var item in stats.MonthlyCounts)
        {
            builder.AppendLine($"| {item.Name} | {item.Count} |");
        }
        builder.AppendLine();

        builder.AppendLine("## Work models");
        builder.AppendLine();
        builder.AppendLine("| Work model | Count |");
        builder.AppendLine("| --- | --- |");
        foreach (var item in stats.WorkModelCounts)
        {
            builder.AppendLine($"| {item.Name} | {item.Count} |");
        }
        builder.AppendLine();

        builder.AppendLine("## Source performance");
        builder.AppendLine();
        builder.AppendLine("| Source | Applied | Response rate | Interview rate |");
        builder.AppendLine("| --- | --- | --- | --- |");
        foreach (var item in stats.SourceStats)
        {
            builder.AppendLine($"| {item.Name} | {item.Total} | {FormatNumber(item.ResponseRate)}% | {FormatNumber(item.InterviewRate)}% |");
        }
        builder.AppendLine();

        builder.AppendLine("## Top companies");
        builder.AppendLine();
        builder.AppendLine("| Company | Count |");
        builder.AppendLine("| --- | --- |");
        foreach (var item in stats.TopCompanies)
        {
            builder.AppendLine($"| {item.Name} | {item.Count} |");
        }

        return builder.ToString();
    }

    private static string FormatNumber(double value)
    {
        return value.ToString(CultureInfo.InvariantCulture);
    }

    private static string FormatDate(DateTimeOffset? value)
    {
        return value?.ToString("yyyy-MM-dd") ?? string.Empty;
    }

    private static string EscapeCsv(string? value, char delimiter)
    {
        var text = value ?? string.Empty;
        if (text.Length > 0 && text[0] is '=' or '+' or '-' or '@' or '\t' or '\r')
        {
            text = "'" + text;
        }

        if (text.Contains(delimiter) || text.Contains('"') || text.Contains('\n') || text.Contains('\r'))
        {
            return $"\"{text.Replace("\"", "\"\"")}\"";
        }

        return text;
    }

    private static string EscapeMarkdown(string? value)
    {
        return (value ?? string.Empty).Replace("|", "\\|");
    }
}
