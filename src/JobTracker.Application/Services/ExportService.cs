using System.Globalization;
using System.Text;
using JobTracker.Application.Models;
using JobTracker.Domain.Entities;

namespace JobTracker.Application.Services;

public static class ExportService
{
    public static string ApplicationsToCsv(IEnumerable<JobApplication> apps)
    {
        var builder = new StringBuilder();
        builder.AppendLine("Company,Role,WorkModel,Location,Source,TechStack,SalaryRange,Status,AppliedAt,LastUpdatedAt");

        foreach (var app in apps)
        {
            builder.AppendLine(string.Join(",", new[]
            {
                EscapeCsv(app.CompanyName),
                EscapeCsv(app.RoleTitle),
                app.WorkModel.ToString(),
                EscapeCsv(app.Location),
                EscapeCsv(app.Source),
                EscapeCsv(app.TechStack),
                EscapeCsv(app.SalaryRange),
                app.CurrentStatus.ToString(),
                app.AppliedAt.ToString("yyyy-MM-dd"),
                app.LastUpdatedAt.ToString("yyyy-MM-dd")
            }));
        }

        return builder.ToString();
    }

    public static string ApplicationsToMarkdown(IEnumerable<JobApplication> apps)
    {
        var builder = new StringBuilder();
        builder.AppendLine("| Company | Role | Work Model | Location | Source | Status | Applied At |");
        builder.AppendLine("| --- | --- | --- | --- | --- | --- | --- |");

        foreach (var app in apps)
        {
            var row = string.Join(" | ", new[]
            {
                EscapeMarkdown(app.CompanyName),
                EscapeMarkdown(app.RoleTitle),
                app.WorkModel.ToString(),
                EscapeMarkdown(app.Location),
                EscapeMarkdown(app.Source),
                app.CurrentStatus.ToString(),
                app.AppliedAt.ToString("yyyy-MM-dd")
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
        builder.AppendLine($"- Average response days: {FormatNumber(stats.AverageResponseDays)}");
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

        return builder.ToString();
    }

    private static string FormatNumber(double value)
    {
        return value.ToString(CultureInfo.InvariantCulture);
    }

    private static string EscapeCsv(string? value)
    {
        var text = value ?? string.Empty;
        if (text.Contains(',') || text.Contains('"') || text.Contains('\n'))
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
