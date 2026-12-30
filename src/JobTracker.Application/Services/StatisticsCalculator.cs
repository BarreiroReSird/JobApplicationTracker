using JobTracker.Application.Models;
using JobTracker.Domain;
using JobTracker.Domain.Entities;
using JobTracker.Domain.Enums;

namespace JobTracker.Application.Services;

public static class StatisticsCalculator
{
    private static readonly (string Label, int MinDays, int? MaxDays)[] AgingRanges =
    {
        ("0-7", 0, 7),
        ("8-14", 8, 14),
        ("15-30", 15, 30),
        ("31-60", 31, 60),
        (">60", 61, null)
    };

    public static DetailedStatistics Calculate(
        IReadOnlyList<JobApplication> apps,
        DateTimeOffset? now = null,
        int maturityDays = 30)
    {
        var nowValue = now ?? DateTimeOffset.UtcNow;
        var matureCutoff = nowValue - TimeSpan.FromDays(maturityDays);
        var consideringCount = apps.Count(a => a.CurrentStatus == ApplicationStatus.Considering);
        apps = apps.Where(a => a.CurrentStatus != ApplicationStatus.Considering).ToList();
        var stats = new DetailedStatistics
        {
            TotalApplications = apps.Count,
            ConsideringCount = consideringCount
        };

        if (apps.Count == 0)
        {
            return stats;
        }

        var responded = apps.Where(HasRealResponse).ToList();
        var interviewed = apps.Where(HasReachedInterview).ToList();
        var interviewData = apps.Where(HasInterviewEvidence).ToList();
        var hired = apps.Where(a => a.HiredAt.HasValue).ToList();
        var ghosted = apps.Where(a => a.CurrentStatus == ApplicationStatus.Ghosted).ToList();
        var mature = apps.Where(a => a.AppliedAt <= matureCutoff).ToList();
        var matureResponded = mature.Count(HasRealResponse);
        var matureInterviewed = mature.Count(HasReachedInterview);
        var matureGhosted = mature.Count(a => a.CurrentStatus == ApplicationStatus.Ghosted);
        var matureHired = mature.Count(a => a.HiredAt.HasValue);

        stats.RespondedCount = responded.Count;
        stats.InterviewReachedCount = interviewed.Count;
        stats.HiredCount = hired.Count;
        stats.GhostedCount = ghosted.Count;
        stats.MatureApplicationCount = mature.Count;

        stats.ResponseRate = Rate(responded.Count, apps.Count);
        stats.InterviewRate = Rate(interviewed.Count, apps.Count);
        stats.HireRate = Rate(hired.Count, apps.Count);
        stats.GhostRate = Rate(ghosted.Count, apps.Count);
        stats.MatureResponseRate = Rate(matureResponded, mature.Count);
        stats.MatureInterviewRate = Rate(matureInterviewed, mature.Count);
        stats.MatureGhostRate = Rate(matureGhosted, mature.Count);
        stats.MatureHireRate = Rate(matureHired, mature.Count);

        stats.Funnel = BuildFunnel(apps);
        stats.ResponseTiming = BuildTiming(responded.Select(ResponseDays));
        stats.InterviewTiming = BuildTiming(interviewed.Select(a => DaysToFirstStatus(a, ApplicationStatus.Interview)));
        stats.RejectionTiming = BuildTiming(
            apps.Where(a => HasReachedStatus(a, ApplicationStatus.Rejected))
                .Select(a => DaysToFirstStatus(a, ApplicationStatus.Rejected)));
        stats.HireTiming = BuildTiming(hired.Select(a => (a.HiredAt!.Value - a.AppliedAt).TotalDays));
        stats.PipelineAging = BuildPipelineAging(apps, nowValue);
        stats.InterviewRoundReach = BuildRoundReach(interviewData);
        var withRounds = interviewData.Where(a => a.Interviews.Count > 0).ToList();
        stats.InterviewEvidenceCount = interviewData.Count;
        stats.InterviewedAppsWithRounds = withRounds.Count;
        stats.AverageInterviewsPerAppWithRounds = withRounds.Count == 0
            ? 0
            : Math.Round(withRounds.Average(a => a.Interviews.Count), 1);
        stats.InterviewGapTiming = BuildTiming(InterviewGaps(interviewData));
        stats.Transitions = BuildTransitions(apps);
        stats.Salary = BuildSalaryStats(apps, matureCutoff);

        stats.WorkModelBreakdown = BuildBreakdown(
            apps.Select(a => (Label: a.WorkModel.ToString(), App: a)),
            StringComparer.Ordinal,
            matureCutoff);

        stats.CompanyBreakdown = BuildBreakdown(
            apps.GroupBy(a => TextNormalizer.Normalize(a.CompanyName), StringComparer.Ordinal)
                .SelectMany(g => g.Select(a => (Label: g.First().CompanyName.Trim(), App: a))),
            StringComparer.Ordinal,
            matureCutoff);

        stats.SourceBreakdown = BuildBreakdown(
            apps.Select(a => (Label: string.IsNullOrWhiteSpace(a.Source) ? "(no source)" : a.Source.Trim(), App: a)),
            StringComparer.OrdinalIgnoreCase,
            matureCutoff);

        stats.MonthlyBreakdown = BuildBreakdown(
            apps.Select(a => (Label: a.AppliedAt.ToString("yyyy-MM"), App: a)),
            StringComparer.Ordinal,
            matureCutoff);

        stats.TopTechTags = apps
            .SelectMany(a => a.TechStack.Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries))
            .Select(t => t.Trim())
            .Where(t => t.Length > 0)
            .GroupBy(t => t, StringComparer.OrdinalIgnoreCase)
            .Select(g => new NameCount { Name = g.Key, Count = g.Count() })
            .OrderByDescending(t => t.Count)
            .ThenBy(t => t.Name)
            .Take(5)
            .ToList();

        return stats;
    }

    private static bool HasRealResponse(JobApplication app)
    {
        return app.StatusHistory.Any(h =>
            h.ToStatus is ApplicationStatus.Interview or ApplicationStatus.Rejected);
    }

    private static bool HasReachedInterview(JobApplication app)
    {
        return app.CurrentStatus == ApplicationStatus.Interview ||
               app.StatusHistory.Any(h => h.ToStatus == ApplicationStatus.Interview);
    }

    private static bool HasInterviewEvidence(JobApplication app)
    {
        return HasReachedInterview(app) || app.Interviews.Count > 0;
    }

    private static bool IsHired(JobApplication app)
    {
        return app.HiredAt.HasValue;
    }

    private static bool IsRejected(JobApplication app)
    {
        return app.RejectedAt.HasValue ||
               app.CurrentStatus == ApplicationStatus.Rejected ||
               HasReachedStatus(app, ApplicationStatus.Rejected);
    }

    private static bool HasReachedStatus(JobApplication app, ApplicationStatus status)
    {
        return app.StatusHistory.Any(h => h.ToStatus == status);
    }

    private static bool IsActiveStatus(ApplicationStatus status)
    {
        return status is ApplicationStatus.Applied or ApplicationStatus.Interview;
    }

    private static double ResponseDays(JobApplication app)
    {
        var firstResponse = app.StatusHistory
            .Where(h => h.ToStatus is ApplicationStatus.Interview or ApplicationStatus.Rejected)
            .OrderBy(h => h.ChangedAt)
            .Select(h => (DateTimeOffset?)h.ChangedAt)
            .FirstOrDefault();
        return firstResponse.HasValue ? (firstResponse.Value - app.AppliedAt).TotalDays : 0;
    }

    private static double DaysToFirstStatus(JobApplication app, ApplicationStatus status)
    {
        var first = app.StatusHistory
            .Where(h => h.ToStatus == status)
            .OrderBy(h => h.ChangedAt)
            .Select(h => (DateTimeOffset?)h.ChangedAt)
            .FirstOrDefault();
        return first.HasValue ? (first.Value - app.AppliedAt).TotalDays : 0;
    }

    private static List<FunnelStep> BuildFunnel(IReadOnlyList<JobApplication> apps)
    {
        var total = apps.Count;
        var hired = apps.Count(IsHired);
        var rejected = apps.Count(a => !IsHired(a) && IsRejected(a));
        var inProgress = apps.Count(a => !IsHired(a) && !IsRejected(a) && HasInterviewEvidence(a));
        var responded = hired + rejected + inProgress;
        var noResponse = total - responded;
        var interviewed = apps.Count(HasInterviewEvidence);

        var steps = new[]
        {
            new FunnelStep { Label = "Total", Count = total },
            new FunnelStep { Label = "Responded", Count = responded },
            new FunnelStep { Label = "Rejected", Count = rejected },
            new FunnelStep { Label = "No response", Count = noResponse },
            new FunnelStep { Label = "Interviewed", Count = interviewed },
            new FunnelStep { Label = "In progress", Count = inProgress },
            new FunnelStep { Label = "Hired", Count = hired }
        };

        foreach (var step in steps)
        {
            step.PercentOfTotal = Rate(step.Count, total);
        }

        return steps.ToList();
    }

    private static TimingStats BuildTiming(IEnumerable<double> days)
    {
        var sorted = days.OrderBy(d => d).ToList();
        var stats = new TimingStats { Count = sorted.Count };
        if (sorted.Count == 0)
        {
            return stats;
        }

        stats.MeanDays = Math.Round(sorted.Average(), 1);
        stats.MedianDays = Percentile(sorted, 50);
        stats.P25Days = Percentile(sorted, 25);
        stats.P75Days = Percentile(sorted, 75);
        return stats;
    }

    private static double Percentile(IReadOnlyList<double> sorted, double percentile)
    {
        if (sorted.Count == 0)
        {
            return 0;
        }

        var rank = percentile / 100.0 * (sorted.Count - 1);
        var lower = (int)Math.Floor(rank);
        var upper = (int)Math.Ceiling(rank);
        if (lower == upper)
        {
            return Math.Round(sorted[lower], 1);
        }

        var weight = rank - lower;
        return Math.Round(sorted[lower] + (sorted[upper] - sorted[lower]) * weight, 1);
    }

    private static List<AgingBucket> BuildPipelineAging(IReadOnlyList<JobApplication> apps, DateTimeOffset now)
    {
        var pending = apps
            .Where(a => IsActiveStatus(a.CurrentStatus) && !a.HiredAt.HasValue)
            .Select(a => Math.Max(0, (int)(now.Date - a.LastUpdatedAt.Date).TotalDays))
            .ToList();

        return AgingRanges
            .Select(range => new AgingBucket
            {
                Label = range.Label,
                Count = pending.Count(d => d >= range.MinDays && (range.MaxDays == null || d <= range.MaxDays.Value))
            })
            .ToList();
    }

    private static List<RoundReachStat> BuildRoundReach(List<JobApplication> interviewed)
    {
        if (interviewed.Count == 0)
        {
            return new List<RoundReachStat>();
        }

        var maxRound = interviewed.Max(a => a.Interviews.Count == 0 ? 0 : a.Interviews.Max(i => i.Round));
        var reach = new List<RoundReachStat>();
        for (var round = 1; round <= Math.Max(maxRound, 1); round++)
        {
            reach.Add(new RoundReachStat
            {
                Round = round,
                AppsReached = interviewed.Count(a => a.Interviews.Any(i => i.Round >= round))
            });
        }

        return reach;
    }

    private static IEnumerable<double> InterviewGaps(IEnumerable<JobApplication> interviewed)
    {
        foreach (var app in interviewed)
        {
            var ordered = app.Interviews.OrderBy(i => i.Date).ToList();
            for (var i = 1; i < ordered.Count; i++)
            {
                yield return (ordered[i].Date - ordered[i - 1].Date).TotalDays;
            }
        }
    }

    private static List<TransitionStat> BuildTransitions(IReadOnlyList<JobApplication> apps)
    {
        return apps
            .SelectMany(a => a.StatusHistory)
            .GroupBy(h => (h.FromStatus, h.ToStatus))
            .Select(g => new TransitionStat
            {
                FromStatus = g.Key.FromStatus,
                ToStatus = g.Key.ToStatus,
                Count = g.Count()
            })
            .OrderBy(t => t.FromStatus)
            .ThenBy(t => t.ToStatus)
            .ToList();
    }

    private static readonly string[] SalaryBandOrder = BuildSalaryBandOrder();

    private static string[] BuildSalaryBandOrder()
    {
        var bands = new List<string> { "0-899", "900-999" };
        for (var low = 1000; low < 5000; low += 100)
        {
            bands.Add($"{low}-{low + 99}");
        }
        bands.Add("5000+");
        bands.Add("(no salary)");
        return bands.ToArray();
    }

    private static SalaryStatistics BuildSalaryStats(IReadOnlyList<JobApplication> apps, DateTimeOffset matureCutoff)
    {
        var salary = new SalaryStatistics();
        var offeredMids = new List<decimal>();
        var offeredValues = new List<(JobApplication App, ParsedSalary Parsed)>();
        var askedParsed = new List<ParsedSalary>();
        var askedByApp = new Dictionary<JobApplication, ParsedSalary>();

        foreach (var app in apps)
        {
            var offered = SalaryRangeParser.Parse(app.SalaryRange);
            if (offered.HasValue)
            {
                offeredValues.Add((app, offered.Value));
                offeredMids.Add(offered.Value.Midpoint);
            }

            var asked = SalaryRangeParser.Parse(app.AskedSalaryRange);
            if (asked.HasValue)
            {
                askedParsed.Add(asked.Value);
                askedByApp[app] = asked.Value;
            }
        }

        salary.OfferedCoveredCount = offeredValues.Count;
        salary.OfferedCoverageRate = Rate(offeredValues.Count, apps.Count);
        salary.AskedCoveredCount = askedParsed.Count;

        if (offeredValues.Count > 0)
        {
            salary.MinOffered = offeredValues.Min(v => v.Parsed.Min);
            salary.MaxOffered = offeredValues.Max(v => v.Parsed.Max);
            salary.MedianOffered = MedianDecimal(offeredMids);
        }

        var diffs = offeredValues
            .Where(v => askedByApp.TryGetValue(v.App, out _))
            .Select(v => askedByApp[v.App].Midpoint - v.Parsed.Midpoint)
            .OrderBy(d => d)
            .ToList();
        salary.ComparedCount = diffs.Count;
        salary.MedianAskedMinusOffered = MedianDecimal(diffs);

        salary.SalaryBandBreakdown = BuildBreakdown(
                apps.Select(a => (Label: SalaryBand(SalaryRangeParser.Parse(a.SalaryRange)), App: a)),
                StringComparer.Ordinal,
                matureCutoff)
            .OrderBy(s => Array.IndexOf(SalaryBandOrder, s.Label) is var i && i < 0 ? int.MaxValue : i)
            .ToList();

        return salary;
    }

    private static string SalaryBand(ParsedSalary? salary)
    {
        if (!salary.HasValue)
        {
            return "(no salary)";
        }

        var mid = salary.Value.Midpoint;
        if (mid < 900m) return "0-899";
        if (mid < 5000m)
        {
            var low = (int)(mid / 100m) * 100;
            return $"{low}-{low + 99}";
        }
        return "5000+";
    }

    private static decimal? MedianDecimal(IReadOnlyList<decimal> sorted)
    {
        if (sorted.Count == 0)
        {
            return null;
        }

        var ordered = sorted.OrderBy(v => v).ToList();
        var mid = ordered.Count / 2;
        return ordered.Count % 2 == 1
            ? ordered[mid]
            : (ordered[mid - 1] + ordered[mid]) / 2m;
    }

    private static List<OutcomeStat> BuildBreakdown(
        IEnumerable<(string Label, JobApplication App)> entries,
        StringComparer comparer,
        DateTimeOffset matureCutoff)
    {
        return entries
            .GroupBy(e => e.Label, e => e.App, comparer)
            .Select(g => BuildOutcomeStat(g.Key, g.ToList(), matureCutoff))
            .OrderByDescending(s => s.Total)
            .ThenBy(s => s.Label)
            .ToList();
    }

    private static OutcomeStat BuildOutcomeStat(string label, List<JobApplication> apps, DateTimeOffset matureCutoff)
    {
        var responded = apps.Where(HasRealResponse).ToList();
        var interviewed = apps.Where(HasReachedInterview).ToList();
        var hired = apps.Count(a => a.HiredAt.HasValue);
        var ghosted = apps.Count(a => a.CurrentStatus == ApplicationStatus.Ghosted);
        var mature = apps.Where(a => a.AppliedAt <= matureCutoff).ToList();
        var matureResponded = mature.Count(HasRealResponse);
        var matureInterviewed = mature.Count(HasReachedInterview);
        var matureHired = mature.Count(a => a.HiredAt.HasValue);

        return new OutcomeStat
        {
            Label = label,
            Total = apps.Count,
            Responded = responded.Count,
            Interviewed = interviewed.Count,
            Hired = hired,
            Ghosted = ghosted,
            ResponseRate = Rate(responded.Count, apps.Count),
            InterviewRate = Rate(interviewed.Count, apps.Count),
            HireRate = Rate(hired, apps.Count),
            MedianResponseDays = Median(responded.Select(ResponseDays)),
            MatureTotal = mature.Count,
            MatureResponded = matureResponded,
            MatureInterviewed = matureInterviewed,
            MatureHired = matureHired,
            MatureResponseRate = Rate(matureResponded, mature.Count),
            MatureInterviewRate = Rate(matureInterviewed, mature.Count),
            MatureHireRate = Rate(matureHired, mature.Count)
        };
    }

    private static double Median(IEnumerable<double> values)
    {
        var sorted = values.OrderBy(v => v).ToList();
        return sorted.Count == 0 ? 0 : Percentile(sorted, 50);
    }

    private static double Rate(int part, int total)
    {
        return total == 0 ? 0 : Math.Round(part * 100.0 / total, 1);
    }

    /// <summary>
    /// Keeps the top <paramref name="top"/> groups and merges the rest into a single
    /// "Others" row whose counts (and therefore rates) are recomputed from the tail.
    /// </summary>
    public static List<OutcomeStat> TopWithOthers(
        IReadOnlyList<OutcomeStat> stats, int top, string othersLabel = "Others")
    {
        if (stats.Count <= top)
        {
            return stats.ToList();
        }

        var head = stats.Take(top).ToList();
        var tail = stats.Skip(top).ToList();

        head.Add(new OutcomeStat
        {
            Label = othersLabel,
            Total = tail.Sum(s => s.Total),
            Responded = tail.Sum(s => s.Responded),
            Interviewed = tail.Sum(s => s.Interviewed),
            Hired = tail.Sum(s => s.Hired),
            Ghosted = tail.Sum(s => s.Ghosted),
            ResponseRate = Rate(tail.Sum(s => s.Responded), tail.Sum(s => s.Total)),
            InterviewRate = Rate(tail.Sum(s => s.Interviewed), tail.Sum(s => s.Total)),
            HireRate = Rate(tail.Sum(s => s.Hired), tail.Sum(s => s.Total)),
            MatureTotal = tail.Sum(s => s.MatureTotal),
            MatureResponded = tail.Sum(s => s.MatureResponded),
            MatureInterviewed = tail.Sum(s => s.MatureInterviewed),
            MatureHired = tail.Sum(s => s.MatureHired),
            MatureResponseRate = Rate(tail.Sum(s => s.MatureResponded), tail.Sum(s => s.MatureTotal)),
            MatureInterviewRate = Rate(tail.Sum(s => s.MatureInterviewed), tail.Sum(s => s.MatureTotal)),
            MatureHireRate = Rate(tail.Sum(s => s.MatureHired), tail.Sum(s => s.MatureTotal))
        });

        return head;
    }
}
