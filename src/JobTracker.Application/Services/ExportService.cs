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

    public static readonly string[] ApplicationFields =
    {
        "Company", "JobTitle", "Role", "WorkModel", "Location", "Source", "PostLink",
        "CompanyWebsite", "TechStack", "SalaryRange", "AskedSalaryRange", "ContractMonths",
        "Status", "AppliedAt", "RejectedAt", "Interview1At", "Interview2At", "Interview3At",
        "Interview4At", "Interview5At", "HiredAt", "FollowUpAt", "InterviewCount", "LastUpdatedAt"
    };

    public static string[] ApplicationRow(JobApplication app)
    {
        return new[]
        {
            app.CompanyName,
            app.JobTitle,
            app.RoleTitle,
            app.WorkModel.ToString(),
            app.Location,
            app.Source,
            app.PostLink,
            app.CompanyWebsite,
            app.TechStack,
            app.SalaryRange,
            app.AskedSalaryRange,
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
    }

    public static string ApplicationsToBackupCsv(IEnumerable<JobApplication> apps)
    {
        return BuildCsv(apps, ',', includeRecoveryDetails: true);
    }

    public static string ApplicationsToTsv(IEnumerable<JobApplication> apps)
    {
        return BuildCsv(apps, '\t', includeRecoveryDetails: false);
    }

    private static string BuildCsv(IEnumerable<JobApplication> apps, char delimiter, bool includeRecoveryDetails)
    {
        var builder = new StringBuilder();
        var headerFields = ApplicationFields.ToList();

        if (includeRecoveryDetails)
        {
            headerFields.Add("Notes");
            headerFields.Add("StatusHistory");
        }

        builder.AppendLine(string.Join(delimiter, headerFields));

        foreach (var app in apps)
        {
            var fields = ApplicationRow(app).Select(value => EscapeCsv(value, delimiter)).ToList();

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

    public static string DetailedStatisticsToMarkdown(DetailedStatistics stats)
    {
        var builder = new StringBuilder();
        builder.AppendLine("# JobTracker Detailed Report");
        builder.AppendLine();
        builder.AppendLine($"- Total applications: {stats.TotalApplications}");
        builder.AppendLine($"- Response rate: {FormatNumber(stats.ResponseRate)}%");
        builder.AppendLine($"- Interview rate: {FormatNumber(stats.InterviewRate)}%");
        builder.AppendLine($"- Hire rate: {FormatNumber(stats.HireRate)}%");
        builder.AppendLine($"- Ghost rate: {FormatNumber(stats.GhostRate)}%");
        if (stats.MatureApplicationCount > 0)
        {
            builder.AppendLine($"- Mature applications (>= 30 days): {stats.MatureApplicationCount}");
            builder.AppendLine($"- Mature response rate: {FormatNumber(stats.MatureResponseRate)}%");
            builder.AppendLine($"- Mature interview rate: {FormatNumber(stats.MatureInterviewRate)}%");
        }
        builder.AppendLine();

        if (stats.Funnel.Count > 0)
        {
            builder.AppendLine("## Conversion funnel");
            builder.AppendLine();
            builder.AppendLine("| Step | Count | % of total | % of previous |");
            builder.AppendLine("| --- | --- | --- | --- |");
            foreach (var step in stats.Funnel)
            {
                builder.AppendLine($"| {step.Label} | {step.Count} | {FormatNumber(step.PercentOfTotal)}% | {FormatNumber(step.PercentOfPrevious)}% |");
            }
            builder.AppendLine();
        }

        AppendTimingSection(builder, stats);
        AppendAgingSection(builder, stats);
        AppendBreakdownSection(builder, "Source breakdown", stats.SourceBreakdown);
        AppendBreakdownSection(builder, "Work model breakdown", stats.WorkModelBreakdown);
        AppendBreakdownSection(builder, "Company breakdown", stats.CompanyBreakdown);
        AppendBreakdownSection(builder, "Monthly cohort breakdown", stats.MonthlyBreakdown);
        AppendInterviewSection(builder, stats);
        AppendTransitionsSection(builder, stats);
        AppendSalarySection(builder, stats);

        return builder.ToString();
    }

    private static void AppendTimingSection(StringBuilder builder, DetailedStatistics stats)
    {
        var rows = new (string Label, TimingStats Timing)[]
        {
            ("Response", stats.ResponseTiming),
            ("Interview", stats.InterviewTiming),
            ("Rejection", stats.RejectionTiming),
            ("Hire", stats.HireTiming),
            ("Between interview rounds", stats.InterviewGapTiming)
        };

        if (rows.All(r => r.Timing.Count == 0))
        {
            return;
        }

        builder.AppendLine("## Timing (days)");
        builder.AppendLine();
        builder.AppendLine("| Metric | Count | Mean | Median | P25 | P75 |");
        builder.AppendLine("| --- | --- | --- | --- | --- | --- |");
        foreach (var (label, timing) in rows.Where(r => r.Timing.Count > 0))
        {
            builder.AppendLine($"| {label} | {timing.Count} | {FormatNumber(timing.MeanDays)} | {FormatNumber(timing.MedianDays)} | {FormatNumber(timing.P25Days)} | {FormatNumber(timing.P75Days)} |");
        }
        builder.AppendLine();
    }

    private static void AppendAgingSection(StringBuilder builder, DetailedStatistics stats)
    {
        if (stats.PipelineAging.Count == 0 || stats.PipelineAging.All(b => b.Count == 0))
        {
            return;
        }

        builder.AppendLine("## Pipeline aging (pending applications)");
        builder.AppendLine();
        builder.AppendLine("| Days since applied | Count |");
        builder.AppendLine("| --- | --- |");
        foreach (var bucket in stats.PipelineAging.Where(b => b.Count > 0))
        {
            builder.AppendLine($"| {bucket.Label} | {bucket.Count} |");
        }
        builder.AppendLine();
    }

    private static void AppendBreakdownSection(StringBuilder builder, string title, List<OutcomeStat> items)
    {
        if (items.Count == 0)
        {
            return;
        }

        builder.AppendLine($"## {title}");
        builder.AppendLine();
        builder.AppendLine("| Label | Total | Responded | Interviewed | Hired | Response % | Interview % | Hire % | Median response days | Mature response % | Mature interview % |");
        builder.AppendLine("| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |");
        foreach (var item in items)
        {
            builder.AppendLine($"| {EscapeMarkdown(item.Label)} | {item.Total} | {item.Responded} | {item.Interviewed} | {item.Hired} | {FormatNumber(item.ResponseRate)}% | {FormatNumber(item.InterviewRate)}% | {FormatNumber(item.HireRate)}% | {FormatNumber(item.MedianResponseDays)} | {FormatNumber(item.MatureResponseRate)}% | {FormatNumber(item.MatureInterviewRate)}% |");
        }
        builder.AppendLine();
    }

    private static void AppendInterviewSection(StringBuilder builder, DetailedStatistics stats)
    {
        if (stats.InterviewRoundReach.Count == 0 && stats.InterviewGapTiming.Count == 0)
        {
            return;
        }

        builder.AppendLine("## Interview rounds");
        builder.AppendLine();
        if (stats.InterviewRoundReach.Count > 0)
        {
            builder.AppendLine($"- Applications reaching interview: average {FormatNumber(stats.AverageInterviewsPerInterviewedApp)} interviews per application");
            builder.AppendLine();
            builder.AppendLine("| Round reached | Applications |");
            builder.AppendLine("| --- | --- |");
            foreach (var round in stats.InterviewRoundReach)
            {
                builder.AppendLine($"| {round.Round} | {round.AppsReached} |");
            }
            builder.AppendLine();
        }

        if (stats.InterviewGapTiming.Count > 0)
        {
            var gap = stats.InterviewGapTiming;
            builder.AppendLine($"- Days between rounds: mean {FormatNumber(gap.MeanDays)}, median {FormatNumber(gap.MedianDays)}, p25 {FormatNumber(gap.P25Days)}, p75 {FormatNumber(gap.P75Days)} ({gap.Count} gaps)");
            builder.AppendLine();
        }
    }

    private static void AppendTransitionsSection(StringBuilder builder, DetailedStatistics stats)
    {
        if (stats.Transitions.Count == 0)
        {
            return;
        }

        builder.AppendLine("## Status transitions");
        builder.AppendLine();
        builder.AppendLine("| From | To | Count |");
        builder.AppendLine("| --- | --- | --- |");
        foreach (var transition in stats.Transitions)
        {
            builder.AppendLine($"| {transition.FromStatus} | {transition.ToStatus} | {transition.Count} |");
        }
        builder.AppendLine();
    }

    private static void AppendSalarySection(StringBuilder builder, DetailedStatistics stats)
    {
        var salary = stats.Salary;
        if (salary.OfferedCoveredCount == 0)
        {
            return;
        }

        builder.AppendLine("## Salary");
        builder.AppendLine();
        builder.AppendLine($"- Offered salary coverage: {FormatNumber(salary.OfferedCoverageRate)}% ({salary.OfferedCoveredCount}/{stats.TotalApplications})");
        if (salary.MinOffered.HasValue)
        {
            builder.AppendLine($"- Offered range: {FormatNumber((double)salary.MinOffered.Value)} - {FormatNumber((double)salary.MaxOffered!.Value)}");
            builder.AppendLine($"- Offered median (midpoint): {FormatNumber((double)salary.MedianOffered!.Value)}");
        }
        if (salary.ComparedCount > 0)
        {
            builder.AppendLine($"- Asked vs offered compared: {salary.ComparedCount} applications, median asked-minus-offered {FormatNumber((double)salary.MedianAskedMinusOffered!.Value)}");
        }
        builder.AppendLine();

        if (salary.SalaryBandBreakdown.Count > 0)
        {
            builder.AppendLine("| Salary band | Total | Interview % | Hire % |");
            builder.AppendLine("| --- | --- | --- | --- |");
            foreach (var band in salary.SalaryBandBreakdown)
            {
                builder.AppendLine($"| {band.Label} | {band.Total} | {FormatNumber(band.InterviewRate)}% | {FormatNumber(band.HireRate)}% |");
            }
            builder.AppendLine();
        }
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
