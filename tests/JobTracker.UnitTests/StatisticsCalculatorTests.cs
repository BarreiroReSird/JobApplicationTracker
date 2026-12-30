using JobTracker.Application.Models;
using JobTracker.Application.Services;
using JobTracker.Domain.Entities;
using JobTracker.Domain.Enums;

namespace JobTracker.UnitTests;

public class StatisticsCalculatorTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 1, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Calculate_GhostedOnlyTransition_DoesNotCountAsRealResponse()
    {
        var appliedAt = Now.AddDays(-40);
        var ghostedOnly = new JobApplication("A", "Dev", WorkModel.Remote, appliedAt: appliedAt);
        ghostedOnly.UpdateStatus(ApplicationStatus.Ghosted, changedAt: appliedAt.AddDays(-35));
        var interviewed = new JobApplication("B", "Dev", WorkModel.Remote, appliedAt: appliedAt);
        interviewed.UpdateStatus(ApplicationStatus.Interview, changedAt: appliedAt.AddDays(-30));

        var stats = StatisticsCalculator.Calculate(new[] { ghostedOnly, interviewed }, Now);

        Assert.Equal(1, stats.RespondedCount);
        Assert.Equal(50, stats.ResponseRate);
        Assert.Equal(1, stats.GhostedCount);

        var funnel = stats.Funnel.ToDictionary(f => f.Label, f => f.Count);
        Assert.Equal(2, funnel["Total"]);
        Assert.Equal(1, funnel["Responded"]);
        Assert.Equal(0, funnel["Rejected"]);
        Assert.Equal(1, funnel["No response"]);
        Assert.Equal(1, funnel["Interviewed"]);
        Assert.Equal(1, funnel["In progress"]);
        Assert.Equal(0, funnel["Hired"]);
        Assert.Equal(50, stats.Funnel[1].PercentOfTotal);
    }

    [Fact]
    public void Calculate_Funnel_BreaksDownOutcomesWithoutDuplicates()
    {
        var appliedAt = Now.AddDays(-60);
        var silent = new JobApplication("A", "Dev", WorkModel.Remote, appliedAt: appliedAt);
        var rejected = new JobApplication("B", "Dev", WorkModel.Remote, appliedAt: appliedAt);
        rejected.UpdateStatus(ApplicationStatus.Rejected, changedAt: appliedAt.AddDays(-50));
        var interviewed = new JobApplication("C", "Dev", WorkModel.Remote, appliedAt: appliedAt);
        interviewed.UpdateStatus(ApplicationStatus.Interview, changedAt: appliedAt.AddDays(-40));
        var hired = CreateHired(applyDaysAgo: 45, interviewDaysAgo: 35, hiredDaysAgo: 10);

        var stats = StatisticsCalculator.Calculate(new[] { silent, rejected, interviewed, hired }, Now);

        Assert.Equal(new[] { "Total", "Responded", "Rejected", "No response", "Interviewed", "In progress", "Hired" },
            stats.Funnel.Select(f => f.Label));

        var funnel = stats.Funnel.ToDictionary(f => f.Label, f => f.Count);
        Assert.Equal(4, funnel["Total"]);
        Assert.Equal(3, funnel["Responded"]);
        Assert.Equal(1, funnel["Rejected"]);
        Assert.Equal(1, funnel["No response"]);
        Assert.Equal(2, funnel["Interviewed"]);
        Assert.Equal(1, funnel["In progress"]);
        Assert.Equal(1, funnel["Hired"]);
        Assert.Equal(75, stats.Funnel[1].PercentOfTotal);
        Assert.Equal(1, stats.HiredCount);
        Assert.Equal(25, stats.HireRate);
    }

    [Fact]
    public void Calculate_Funnel_CountsInterviewRecordsAsInterviewEvidence()
    {
        var appliedAt = Now.AddDays(-60);
        var app = new JobApplication("A", "Dev", WorkModel.Remote, appliedAt: appliedAt);
        app.AddInterview(1, appliedAt.AddDays(50));

        var stats = StatisticsCalculator.Calculate(new[] { app }, Now);
        var funnel = stats.Funnel.ToDictionary(f => f.Label, f => f.Count);

        Assert.Equal(1, funnel["Total"]);
        Assert.Equal(1, funnel["Responded"]);
        Assert.Equal(0, funnel["Rejected"]);
        Assert.Equal(0, funnel["No response"]);
        Assert.Equal(1, funnel["Interviewed"]);
        Assert.Equal(1, funnel["In progress"]);
        Assert.Equal(0, funnel["Hired"]);
    }

    [Fact]
    public void Calculate_Funnel_DoesNotDuplicateHiredApplicationThatWasRejected()
    {
        var appliedAt = Now.AddDays(-60);
        var app = new JobApplication("A", "Dev", WorkModel.Remote, appliedAt: appliedAt);
        app.UpdateStatus(ApplicationStatus.Interview, changedAt: appliedAt.AddDays(10));
        app.UpdateStatus(ApplicationStatus.Rejected, changedAt: appliedAt.AddDays(20));
        app.Update(
            app.CompanyName, app.RoleTitle, app.WorkModel, app.Location, app.Source,
            app.PostLink, app.CompanyWebsite, app.TechStack, app.SalaryRange, app.AskedSalaryRange,
            app.Notes, app.AppliedAt, Array.Empty<DateTimeOffset?>(),
            rejectedAt: app.RejectedAt, hiredAt: appliedAt.AddDays(30));

        var stats = StatisticsCalculator.Calculate(new[] { app }, Now);
        var funnel = stats.Funnel.ToDictionary(f => f.Label, f => f.Count);

        Assert.Equal(1, funnel["Total"]);
        Assert.Equal(1, funnel["Responded"]);
        Assert.Equal(0, funnel["Rejected"]);
        Assert.Equal(0, funnel["In progress"]);
        Assert.Equal(1, funnel["Interviewed"]);
        Assert.Equal(1, funnel["Hired"]);
        Assert.Equal(0, funnel["No response"]);
    }

    [Fact]
    public void Calculate_TimingStats_MedianDiffersFromMean()
    {
        var apps = new List<JobApplication>();
        foreach (var days in new[] { 1.0, 2.0, 100.0 })
        {
            var app = new JobApplication($"C{days}", "Dev", WorkModel.Remote,
                appliedAt: Now.AddDays(-120));
            app.UpdateStatus(ApplicationStatus.Rejected,
                changedAt: Now.AddDays(-120).AddDays(days));
            apps.Add(app);
        }

        var stats = StatisticsCalculator.Calculate(apps, Now);

        Assert.Equal(3, stats.ResponseTiming.Count);
        Assert.Equal(34.3, stats.ResponseTiming.MeanDays);
        Assert.Equal(2, stats.ResponseTiming.MedianDays);
        Assert.Equal(1.5, stats.ResponseTiming.P25Days);
        Assert.Equal(51, stats.ResponseTiming.P75Days);
        Assert.Equal(2, stats.RejectionTiming.MedianDays);
    }

    [Fact]
    public void Calculate_Maturity_RatesOnlyCountApplicationsOlderThanThreshold()
    {
        var mature = new JobApplication("Old", "Dev", WorkModel.Remote, appliedAt: Now.AddDays(-45));
        mature.UpdateStatus(ApplicationStatus.Rejected, changedAt: Now.AddDays(-40));
        var recentSilent = new JobApplication("New", "Dev", WorkModel.Remote, appliedAt: Now.AddDays(-5));
        var recentReplied = new JobApplication("Newer", "Dev", WorkModel.Remote, appliedAt: Now.AddDays(-5));
        recentReplied.UpdateStatus(ApplicationStatus.Interview, changedAt: Now.AddDays(-2));

        var stats = StatisticsCalculator.Calculate(
            new[] { mature, recentSilent, recentReplied }, Now, maturityDays: 30);

        Assert.Equal(3, stats.TotalApplications);
        Assert.Equal(1, stats.MatureApplicationCount);
        Assert.Equal(100, stats.MatureResponseRate);
        Assert.Equal(0, stats.MatureInterviewRate);
        Assert.Equal(66.7, stats.ResponseRate);
    }

    [Fact]
    public void Calculate_PipelineAging_GroupsActiveApplicationsByDaysSinceLastUpdate()
    {
        JobApplication Pending(int daysAgo) => new($"C{daysAgo}", "Dev", WorkModel.Remote,
            appliedAt: Now.AddDays(-daysAgo));
        var apps = new List<JobApplication>
        {
            Pending(3), Pending(10), Pending(20), Pending(45), Pending(90)
        };
        var interviewed = Pending(50);
        interviewed.UpdateStatus(ApplicationStatus.Interview, changedAt: Now.AddDays(-40));
        apps.Add(interviewed);
        var hired = CreateHired(applyDaysAgo: 80, interviewDaysAgo: 70, hiredDaysAgo: 60);
        apps.Add(hired);
        var rejected = Pending(100);
        rejected.UpdateStatus(ApplicationStatus.Rejected, changedAt: Now.AddDays(-90));
        apps.Add(rejected);

        var stats = StatisticsCalculator.Calculate(apps, Now);

        var buckets = stats.PipelineAging.ToDictionary(b => b.Label, b => b.Count);
        Assert.Equal(1, buckets["0-7"]);
        Assert.Equal(1, buckets["8-14"]);
        Assert.Equal(1, buckets["15-30"]);
        Assert.Equal(2, buckets["31-60"]);
        Assert.Equal(1, buckets[">60"]);
    }

    [Fact]
    public void Calculate_WorkModelBreakdown_ReportsOutcomesPerModel()
    {
        var remote = new JobApplication("A", "Dev", WorkModel.Remote, appliedAt: Now.AddDays(-60));
        remote.UpdateStatus(ApplicationStatus.Interview, changedAt: Now.AddDays(-50));
        var remote2 = new JobApplication("B", "Dev", WorkModel.Remote, appliedAt: Now.AddDays(-60));
        remote2.UpdateStatus(ApplicationStatus.Rejected, changedAt: Now.AddDays(-55));
        var onsite = new JobApplication("C", "Dev", WorkModel.OnSite, appliedAt: Now.AddDays(-60));

        var stats = StatisticsCalculator.Calculate(new[] { remote, remote2, onsite }, Now);

        Assert.Equal(2, stats.WorkModelBreakdown.Count);
        var remoteStat = stats.WorkModelBreakdown[0];
        Assert.Equal("Remote", remoteStat.Label);
        Assert.Equal(2, remoteStat.Total);
        Assert.Equal(100, remoteStat.ResponseRate);
        Assert.Equal(50, remoteStat.InterviewRate);
        var onsiteStat = stats.WorkModelBreakdown[1];
        Assert.Equal("OnSite", onsiteStat.Label);
        Assert.Equal(0, onsiteStat.MatureResponseRate);
    }

    [Fact]
    public void Calculate_CompanyBreakdown_GroupsByNormalizedName()
    {
        var app1 = new JobApplication("Ação", "Dev", WorkModel.Remote, appliedAt: Now.AddDays(-60));
        app1.UpdateStatus(ApplicationStatus.Rejected, changedAt: Now.AddDays(-50));
        var app2 = new JobApplication("ACAO", "QA", WorkModel.Remote, appliedAt: Now.AddDays(-60));
        var app3 = new JobApplication("Beta", "Dev", WorkModel.Remote, appliedAt: Now.AddDays(-60));

        var stats = StatisticsCalculator.Calculate(new[] { app1, app2, app3 }, Now);

        Assert.Equal(2, stats.CompanyBreakdown.Count);
        var acao = stats.CompanyBreakdown[0];
        Assert.Equal("Ação", acao.Label);
        Assert.Equal(2, acao.Total);
        Assert.Equal(1, acao.Responded);
        Assert.Equal(50, acao.ResponseRate);
        Assert.Equal(0, acao.HireRate);
    }

    [Fact]
    public void Calculate_MonthlyBreakdown_GroupsByAppliedMonth()
    {
        var oct = new JobApplication("A", "Dev", WorkModel.Remote,
            appliedAt: new DateTimeOffset(2026, 10, 5, 0, 0, 0, TimeSpan.Zero));
        oct.UpdateStatus(ApplicationStatus.Interview,
            changedAt: new DateTimeOffset(2026, 10, 20, 0, 0, 0, TimeSpan.Zero));
        var nov1 = new JobApplication("B", "Dev", WorkModel.Remote,
            appliedAt: new DateTimeOffset(2026, 11, 3, 0, 0, 0, TimeSpan.Zero));
        var nov2 = new JobApplication("C", "Dev", WorkModel.Remote,
            appliedAt: new DateTimeOffset(2026, 11, 9, 0, 0, 0, TimeSpan.Zero));
        nov2.UpdateStatus(ApplicationStatus.Rejected,
            changedAt: new DateTimeOffset(2026, 11, 20, 0, 0, 0, TimeSpan.Zero));

        var stats = StatisticsCalculator.Calculate(new[] { oct, nov1, nov2 }, Now);

        Assert.Equal(2, stats.MonthlyBreakdown.Count);
        var november = stats.MonthlyBreakdown[0];
        Assert.Equal("2026-11", november.Label);
        Assert.Equal(2, november.Total);
        Assert.Equal(50, november.ResponseRate);
        Assert.Equal(11, november.MedianResponseDays);
        var october = stats.MonthlyBreakdown[1];
        Assert.Equal("2026-10", october.Label);
        Assert.Equal(1, october.Total);
        Assert.Equal(100, october.InterviewRate);
    }

    [Fact]
    public void Calculate_EmptyInput_ReturnsZeroedStatistics()
    {
        var stats = StatisticsCalculator.Calculate(Array.Empty<JobApplication>(), Now);

        Assert.Equal(0, stats.TotalApplications);
        Assert.Empty(stats.Funnel);
        Assert.Empty(stats.PipelineAging);
        Assert.Equal(0, stats.ResponseTiming.Count);
    }

    [Fact]
    public void Calculate_InterviewRounds_GapsAndAverage()
    {
        var appliedAt = Now.AddDays(-60);
        var deep = new JobApplication("A", "Dev", WorkModel.Remote, appliedAt: appliedAt);
        deep.UpdateStatus(ApplicationStatus.Interview, changedAt: appliedAt.AddDays(45));
        deep.AddInterview(1, appliedAt.AddDays(50));
        deep.AddInterview(2, appliedAt.AddDays(55));
        deep.AddInterview(3, appliedAt.AddDays(60));
        var shallow = new JobApplication("B", "Dev", WorkModel.Remote, appliedAt: appliedAt);
        shallow.UpdateStatus(ApplicationStatus.Interview, changedAt: appliedAt.AddDays(45));
        shallow.AddInterview(1, appliedAt.AddDays(48));

        var stats = StatisticsCalculator.Calculate(new[] { deep, shallow }, Now);

        Assert.Equal(2, stats.InterviewReachedCount);
        Assert.Equal(2, stats.InterviewedAppsWithRounds);
        Assert.Equal(2.0, stats.AverageInterviewsPerAppWithRounds);
        Assert.Equal(3, stats.InterviewRoundReach.Count);
        Assert.Equal(1, stats.InterviewRoundReach[0].Round);
        Assert.Equal(2, stats.InterviewRoundReach[0].AppsReached);
        Assert.Equal(1, stats.InterviewRoundReach[1].AppsReached);
        Assert.Equal(1, stats.InterviewRoundReach[2].AppsReached);
        Assert.Equal(2, stats.InterviewGapTiming.Count);
        Assert.Equal(5, stats.InterviewGapTiming.MedianDays);
        Assert.Equal(5, stats.InterviewGapTiming.MeanDays);
    }

    [Fact]
    public void Calculate_Transitions_CountsStatusFlows()
    {
        var appliedAt = Now.AddDays(-60);
        var progressed = new JobApplication("A", "Dev", WorkModel.Remote, appliedAt: appliedAt);
        progressed.UpdateStatus(ApplicationStatus.Interview, changedAt: appliedAt.AddDays(-50));
        progressed.UpdateStatus(ApplicationStatus.Rejected, changedAt: appliedAt.AddDays(-30));
        var ghosted = new JobApplication("B", "Dev", WorkModel.Remote, appliedAt: appliedAt);
        ghosted.UpdateStatus(ApplicationStatus.Ghosted, changedAt: appliedAt.AddDays(-40));
        var silent = new JobApplication("C", "Dev", WorkModel.Remote, appliedAt: appliedAt);

        var stats = StatisticsCalculator.Calculate(new[] { progressed, ghosted, silent }, Now);

        Assert.Equal(3, stats.Transitions.Count);
        var appliedToInterview = stats.Transitions.Single(
            t => t.FromStatus == ApplicationStatus.Applied && t.ToStatus == ApplicationStatus.Interview);
        Assert.Equal(1, appliedToInterview.Count);
        var interviewToRejected = stats.Transitions.Single(
            t => t.FromStatus == ApplicationStatus.Interview && t.ToStatus == ApplicationStatus.Rejected);
        Assert.Equal(1, interviewToRejected.Count);
        var appliedToGhosted = stats.Transitions.Single(
            t => t.FromStatus == ApplicationStatus.Applied && t.ToStatus == ApplicationStatus.Ghosted);
        Assert.Equal(1, appliedToGhosted.Count);
    }

    [Fact]
    public void Calculate_SalaryStats_CoverageBandsAndComparison()
    {
        var appliedAt = Now.AddDays(-60);
        var a1 = new JobApplication("A", "Dev", WorkModel.Remote,
            salaryRange: "2000-3000€", appliedAt: appliedAt);
        a1.UpdateStatus(ApplicationStatus.Interview, changedAt: appliedAt.AddDays(-50));
        var a2 = new JobApplication("B", "Dev", WorkModel.Remote,
            salaryRange: "35k - 45k", appliedAt: appliedAt);
        var a3 = new JobApplication("C", "Dev", WorkModel.Remote, appliedAt: appliedAt);
        var a4 = new JobApplication("D", "Dev", WorkModel.Remote,
            salaryRange: "1800", askedSalaryRange: "2000", appliedAt: appliedAt);
        a4.UpdateStatus(ApplicationStatus.Rejected, changedAt: appliedAt.AddDays(-40));

        var stats = StatisticsCalculator.Calculate(new[] { a1, a2, a3, a4 }, Now);
        var salary = stats.Salary;

        Assert.Equal(3, salary.OfferedCoveredCount);
        Assert.Equal(75, salary.OfferedCoverageRate);
        Assert.Equal(1, salary.AskedCoveredCount);
        Assert.Equal(1800m, salary.MinOffered!.Value);
        Assert.Equal(45000m / 14m, salary.MaxOffered!.Value);
        Assert.Equal(2500m, salary.MedianOffered!.Value);
        Assert.Equal(1, salary.ComparedCount);
        Assert.Equal(200m, salary.MedianAskedMinusOffered!.Value);

        Assert.Equal(4, salary.SalaryBandBreakdown.Count);
        Assert.Equal("1800-1899", salary.SalaryBandBreakdown[0].Label);
        Assert.Equal("2500-2599", salary.SalaryBandBreakdown[1].Label);
        Assert.Equal(100, salary.SalaryBandBreakdown[1].InterviewRate);
        Assert.Equal("2800-2899", salary.SalaryBandBreakdown[2].Label);
        Assert.Equal("(no salary)", salary.SalaryBandBreakdown[3].Label);
    }

    [Fact]
    public void Calculate_Maturity_IncludesGhostAndHireRates()
    {
        var matureGhosted = new JobApplication("G", "Dev", WorkModel.Remote, appliedAt: Now.AddDays(-45));
        matureGhosted.UpdateStatus(ApplicationStatus.Ghosted, changedAt: Now.AddDays(-40));
        var matureHired = CreateHired(applyDaysAgo: 60, interviewDaysAgo: 50, hiredDaysAgo: 20);
        var recent = new JobApplication("R", "Dev", WorkModel.Remote, appliedAt: Now.AddDays(-5));

        var stats = StatisticsCalculator.Calculate(new[] { matureGhosted, matureHired, recent }, Now);

        Assert.Equal(2, stats.MatureApplicationCount);
        Assert.Equal(50, stats.MatureGhostRate);
        Assert.Equal(50, stats.MatureHireRate);
    }

    [Fact]
    public void Calculate_SourceBreakdown_GroupsCaseInsensitiveAndLabelsMissing()
    {
        var a = new JobApplication("A", "Dev", WorkModel.Remote,
            source: "LinkedIn", appliedAt: Now.AddDays(-60));
        a.UpdateStatus(ApplicationStatus.Rejected, changedAt: Now.AddDays(-50));
        var b = new JobApplication("B", "Dev", WorkModel.Remote,
            source: " linkedin ", appliedAt: Now.AddDays(-60));
        var c = new JobApplication("C", "Dev", WorkModel.Remote, appliedAt: Now.AddDays(-60));

        var stats = StatisticsCalculator.Calculate(new[] { a, b, c }, Now);

        Assert.Equal(2, stats.SourceBreakdown.Count);
        var linkedin = stats.SourceBreakdown[0];
        Assert.Equal("LinkedIn", linkedin.Label);
        Assert.Equal(2, linkedin.Total);
        Assert.Equal(1, linkedin.Responded);
        Assert.Equal("(no source)", stats.SourceBreakdown[1].Label);
        Assert.Equal(1, stats.SourceBreakdown[1].Total);
    }

    [Fact]
    public void TopWithOthers_MergesTailAndRecomputesRates()
    {
        var stats = new List<OutcomeStat>
        {
            new() { Label = "A", Total = 10, MatureTotal = 8, MatureResponded = 4, MatureResponseRate = 50 },
            new() { Label = "B", Total = 6, MatureTotal = 5, MatureResponded = 5, MatureResponseRate = 100 },
            new() { Label = "C", Total = 4, MatureTotal = 4, MatureResponded = 1, MatureResponseRate = 25 },
            new() { Label = "D", Total = 2, MatureTotal = 2, MatureResponded = 0, MatureResponseRate = 0 }
        };

        var result = StatisticsCalculator.TopWithOthers(stats, 2);

        Assert.Equal(3, result.Count);
        var others = result[2];
        Assert.Equal("Others", others.Label);
        Assert.Equal(6, others.Total);
        Assert.Equal(6, others.MatureTotal);
        Assert.Equal(1, others.MatureResponded);
        Assert.Equal(16.7, others.MatureResponseRate);
    }

    [Fact]
    public void Calculate_ConsideringApplications_AreCountedSeparatelyAndExcludedFromRates()
    {
        var appliedAt = Now.AddDays(-40);
        var applied = new JobApplication("A", "Dev", WorkModel.Remote, appliedAt: appliedAt);
        applied.UpdateStatus(ApplicationStatus.Rejected, changedAt: appliedAt.AddDays(10));
        var considering = new JobApplication("B", "Dev", WorkModel.Remote,
            savedAt: Now.AddDays(-10), status: ApplicationStatus.Considering);

        var stats = StatisticsCalculator.Calculate(new[] { applied, considering }, Now);

        Assert.Equal(1, stats.TotalApplications);
        Assert.Equal(1, stats.ConsideringCount);
        Assert.Equal(100, stats.ResponseRate);
        Assert.Equal(1, stats.Funnel.Single(f => f.Label == "Total").Count);
    }

    private static JobApplication CreateHired(int applyDaysAgo, int interviewDaysAgo, int hiredDaysAgo)
    {
        var appliedAt = Now.AddDays(-applyDaysAgo);
        var app = new JobApplication("HiredCo", "Dev", WorkModel.Remote, appliedAt: appliedAt);
        app.UpdateStatus(ApplicationStatus.Interview, changedAt: Now.AddDays(-interviewDaysAgo));
        app.Update(
            app.CompanyName, app.RoleTitle, app.WorkModel, app.Location, app.Source,
            app.PostLink, app.CompanyWebsite, app.TechStack, app.SalaryRange, app.AskedSalaryRange,
            app.Notes, app.AppliedAt,
            new List<DateTimeOffset?>
            {
                app.InterviewDate1, app.InterviewDate2, app.InterviewDate3, app.InterviewDate4, app.InterviewDate5
            },
            app.ContractMonths, app.RejectedAt, Now.AddDays(-hiredDaysAgo), app.FollowUpAt);
        return app;
    }
}
