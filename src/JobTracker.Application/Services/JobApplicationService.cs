using System.Globalization;
using JobTracker.Application.Interfaces;
using JobTracker.Domain;
using JobTracker.Application.Models;
using JobTracker.Domain.Entities;
using JobTracker.Domain.Enums;

namespace JobTracker.Application.Services;

public class JobApplicationService
{
    private readonly IJobApplicationRepository _repository;

    public JobApplicationService(IJobApplicationRepository repository)
    {
        _repository = repository;
    }

    public async Task<List<JobApplication>> GetApplicationsAsync()
    {
        return await _repository.GetAllAsync();
    }

    public async Task AddApplicationAsync(
        string company,
        string role,
        WorkModel workModel,
        string location,
        string source,
        string? postLink = null,
        string? companyWebsite = null,
        string? salaryRange = null,
        string? askedSalaryRange = null,
        int? contractMonths = null,
        string? techStack = null,
        string? notes = null,
        DateTimeOffset? appliedAt = null,
        IReadOnlyList<DateTimeOffset?>? interviewDates = null,
        DateTimeOffset? followUpAt = null,
        ApplicationStatus status = ApplicationStatus.Applied,
        DateTimeOffset? savedAt = null)
    {
        var app = new JobApplication(company, role, workModel, location, source,
            techStack: techStack, notes: notes, appliedAt: appliedAt,
            salaryRange: salaryRange, askedSalaryRange: askedSalaryRange,
            postLink: postLink, companyWebsite: companyWebsite,
            contractMonths: contractMonths, followUpAt: followUpAt,
            savedAt: savedAt, status: status);

        if (interviewDates != null)
        {
            for (var round = 1; round <= interviewDates.Count && round <= 5; round++)
            {
                if (interviewDates[round - 1] is { } date)
                {
                    app.AddInterview(round, date);
                }
            }
        }

        var companyEntity = await GetOrCreateCompanyAsync(company);
        if (companyEntity.Id == 0)
        {
            await _repository.SaveChangesAsync();
        }

        app.AssignCompany(companyEntity.Id);
        await _repository.AddAsync(app);
        await _repository.SaveChangesAsync();
    }

    public async Task UpdateApplicationAsync(JobApplication application)
    {
        var companyEntity = await GetOrCreateCompanyAsync(application.CompanyName);
        if (companyEntity.Id == 0)
        {
            await _repository.SaveChangesAsync();
        }

        application.AssignCompany(companyEntity.Id);
        await _repository.UpdateAsync(application);
        await _repository.SaveChangesAsync();
    }

    public async Task UpdateStatusAsync(int id, ApplicationStatus newStatus, string notes)
    {
        var app = await _repository.GetByIdAsync(id);
        if (app == null) return;

        app.UpdateStatus(newStatus, notes);
        await _repository.UpdateAsync(app);
        await _repository.SaveChangesAsync();
    }

    public async Task<List<JobApplication>> GetPossibleGhostsAsync(int inactiveDays = 60, DateTimeOffset? now = null)
    {
        if (inactiveDays <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(inactiveDays), "Inactive days must be greater than zero.");
        }

        var nowValue = now ?? DateTimeOffset.UtcNow;
        var cutoff = nowValue - TimeSpan.FromDays(inactiveDays);
        var apps = await _repository.GetAllAsync();

        return apps
            .Where(a => IsActive(a) && a.LastUpdatedAt < cutoff)
            .ToList();
    }

    public async Task MarkAsGhostedAsync(int id, string? notes = null, DateTimeOffset? changedAt = null)
    {
        var app = await _repository.GetByIdAsync(id);
        if (app == null) return;

        app.UpdateStatus(ApplicationStatus.Ghosted, notes, changedAt);
        await _repository.UpdateAsync(app);
        await _repository.SaveChangesAsync();
    }

    public async Task<List<JobApplication>> GetDueFollowUpsAsync(DateTimeOffset? now = null)
    {
        var nowValue = now ?? DateTimeOffset.UtcNow;
        var apps = await _repository.GetAllAsync();

        return apps
            .Where(a => (IsActive(a) || a.CurrentStatus == ApplicationStatus.Considering) &&
                        a.FollowUpAt.HasValue &&
                        a.FollowUpAt.Value <= nowValue)
            .OrderBy(a => a.FollowUpAt)
            .ToList();
    }

    public async Task<int> SeedExampleApplicationsAsync()
    {
        var existing = await _repository.GetAllAsync();
        if (existing.Count > 0)
        {
            return 0;
        }

        var samples = SampleApplications.Create();
        foreach (var app in samples)
        {
            var company = await GetOrCreateCompanyAsync(app.CompanyName);
            if (company.Id == 0)
            {
                await _repository.SaveChangesAsync();
            }

            app.AssignCompany(company.Id);
            await _repository.AddAsync(app);
        }

        await _repository.SaveChangesAsync();
        return samples.Count;
    }

    private static bool IsActiveStatus(ApplicationStatus status)
    {
        return status is ApplicationStatus.Applied or ApplicationStatus.Interview;
    }

    private static bool IsActive(JobApplication app)
    {
        return IsActiveStatus(app.CurrentStatus) && !app.HiredAt.HasValue;
    }

    public async Task DeleteApplicationAsync(int id)
    {
        var app = await _repository.GetByIdAsync(id);
        if (app == null) return;

        await _repository.DeleteAsync(app);
        await _repository.SaveChangesAsync();
    }

    public async Task DeleteAllApplicationsAsync()
    {
        var apps = await _repository.GetAllAsync();
        foreach (var app in apps)
        {
            await _repository.DeleteAsync(app);
        }

        await _repository.SaveChangesAsync();
        await _repository.DeleteCompaniesWithoutApplicationsAsync();
        await _repository.SaveChangesAsync();
    }

    public async Task<ImportResult> ImportApplicationsAsync(
        IEnumerable<ImportedApplication> items,
        IReadOnlyCollection<ImportedApplication>? updateDuplicates = null)
    {
        var existing = await _repository.GetAllAsync();
        var seen = existing
            .Select(a => GetDedupKey(a.CompanyName, a.RoleTitle, GetDedupDate(a)))
            .ToHashSet();
        var seenLinks = existing
            .Select(a => NormalizePostLink(a.PostLink))
            .Where(link => link.Length > 0)
            .ToHashSet();
        var existingApps = new HashSet<JobApplication>(existing);
        var appsByKey = existing
            .GroupBy(a => GetDedupKey(a.CompanyName, a.RoleTitle, GetDedupDate(a)))
            .ToDictionary(g => g.Key, g => g.First());
        var appsByLink = existing
            .Select(a => (Link: NormalizePostLink(a.PostLink), App: a))
            .Where(x => x.Link.Length > 0)
            .GroupBy(x => x.Link, StringComparer.Ordinal)
            .ToDictionary(g => g.Key, g => g.First().App, StringComparer.Ordinal);
        var result = new ImportResult();

        var companies = (await _repository.GetCompaniesAsync())
            .GroupBy(c => c.NormalizedName, StringComparer.Ordinal)
            .ToDictionary(g => g.Key, g => g.First(), StringComparer.Ordinal);

        var pending = new List<(JobApplication App, Company? Company)>();
        var pendingUpdates = new List<(JobApplication App, Company? Company)>();

        async Task<Company?> ResolveCompanyAsync(ImportedApplication item)
        {
            var normalizedCompany = TextNormalizer.Normalize(item.CompanyName);
            if (normalizedCompany.Length == 0)
            {
                return null;
            }

            if (!companies.TryGetValue(normalizedCompany, out var company))
            {
                company = new Company(item.CompanyName.Trim());
                await _repository.AddCompanyAsync(company);
                companies[normalizedCompany] = company;
            }

            return company;
        }

        foreach (var item in items)
        {
            var key = GetDedupKey(item.CompanyName, item.RoleTitle, item.AppliedAt);
            var linkKey = NormalizePostLink(item.PostLink);
            var isDuplicate = !seen.Add(key) ||
                (linkKey.Length > 0 && !seenLinks.Add(linkKey));
            if (isDuplicate)
            {
                var duplicate = appsByKey.TryGetValue(key, out var byKey)
                    ? byKey
                    : linkKey.Length > 0 && appsByLink.TryGetValue(linkKey, out var byLink)
                        ? byLink
                        : null;

                if (updateDuplicates?.Contains(item) == true && duplicate != null)
                {
                    try
                    {
                        ApplyImportedItem(duplicate, item);
                        var duplicateCompany = await ResolveCompanyAsync(item);
                        result.Updated++;
                        if (existingApps.Contains(duplicate))
                        {
                            pendingUpdates.Add((duplicate, duplicateCompany));
                        }
                    }
                    catch (ArgumentException ex)
                    {
                        result.Invalid++;
                        result.Issues.Add(new ImportIssue
                        {
                            RowNumber = item.RowNumber,
                            Reason = ex.Message
                        });
                    }
                }
                else
                {
                    result.Duplicates++;
                }

                continue;
            }

            JobApplication app;
            Company? company = null;
            try
            {
                app = new JobApplication(
                    item.CompanyName,
                    item.RoleTitle,
                    item.WorkModel,
                    item.Location,
                    item.Source,
                    salaryRange: item.SalaryRange,
                    askedSalaryRange: item.AskedSalaryRange,
                    techStack: item.TechStack,
                    notes: item.Notes,
                    contractMonths: item.ContractMonths,
                    appliedAt: item.Status == ApplicationStatus.Considering ? null : item.AppliedAt,
                    postLink: item.PostLink,
                    companyWebsite: item.CompanyWebsite,
                    followUpAt: item.FollowUpAt,
                    savedAt: item.AppliedAt,
                    status: item.Status == ApplicationStatus.Considering
                        ? ApplicationStatus.Considering
                        : ApplicationStatus.Applied);

                if (item.Status != ApplicationStatus.Considering)
                {
                    foreach (var (round, date) in item.InterviewDates)
                    {
                        app.AddInterview(round, date);
                    }
                }

                if (item.Status != app.CurrentStatus)
                {
                    app.UpdateStatus(
                        item.Status,
                        "Imported from file",
                        item.StatusChangedAt ?? item.AppliedAt,
                        item.Status == ApplicationStatus.Applied ? item.AppliedAt : null);
                }

                if (item.HiredAt.HasValue)
                {
                    app.MarkAsHired(item.HiredAt.Value);
                }

                company = await ResolveCompanyAsync(item);
            }
            catch (ArgumentException ex)
            {
                result.Invalid++;
                result.Issues.Add(new ImportIssue
                {
                    RowNumber = item.RowNumber,
                    Reason = ex.Message
                });
                continue;
            }

            appsByKey[key] = app;
            pending.Add((app, company));
            result.Imported++;
        }

        if (pending.Count == 0 && pendingUpdates.Count == 0)
        {
            return result;
        }

        // Save once so new companies get their Id, then link and store the applications.
        await _repository.SaveChangesAsync();
        foreach (var (app, company) in pending)
        {
            if (company != null)
            {
                app.AssignCompany(company.Id);
            }

            await _repository.AddAsync(app);
        }

        foreach (var (app, company) in pendingUpdates)
        {
            if (company != null)
            {
                app.AssignCompany(company.Id);
            }

            await _repository.UpdateAsync(app);
        }

        await _repository.SaveChangesAsync();
        return result;
    }

    public async Task<List<ImportDuplicate>> FindDuplicateImportsAsync(IReadOnlyList<ImportedApplication> items)
    {
        var existing = await _repository.GetAllAsync();
        var appsByKey = existing
            .GroupBy(a => GetDedupKey(a.CompanyName, a.RoleTitle, GetDedupDate(a)))
            .ToDictionary(g => g.Key, g => g.First());
        var appsByLink = existing
            .Select(a => (Link: NormalizePostLink(a.PostLink), App: a))
            .Where(x => x.Link.Length > 0)
            .GroupBy(x => x.Link, StringComparer.Ordinal)
            .ToDictionary(g => g.Key, g => g.First().App, StringComparer.Ordinal);
        var firstItems = new Dictionary<string, ImportedApplication>();
        var firstLinks = new Dictionary<string, ImportedApplication>(StringComparer.Ordinal);
        var duplicates = new List<ImportDuplicate>();

        for (var i = 0; i < items.Count; i++)
        {
            var item = items[i];
            var key = GetDedupKey(item.CompanyName, item.RoleTitle, item.AppliedAt);
            var linkKey = NormalizePostLink(item.PostLink);

            object? current = null;
            JobApplication? existingApp = null;
            if (firstItems.TryGetValue(key, out var first))
            {
                current = first;
            }
            else if (linkKey.Length > 0 && firstLinks.TryGetValue(linkKey, out var firstByLink))
            {
                current = firstByLink;
            }
            else if (appsByKey.TryGetValue(key, out existingApp))
            {
                current = existingApp;
            }
            else if (linkKey.Length > 0 && appsByLink.TryGetValue(linkKey, out var existingByLink))
            {
                existingApp = existingByLink;
                current = existingByLink;
            }

            if (current != null)
            {
                var differences = CompareImport(current, item);
                if (differences.Count > 0)
                {
                    duplicates.Add(new ImportDuplicate
                    {
                        Index = i,
                        Item = item,
                        Existing = existingApp,
                        Differences = differences
                    });
                }
            }

            if (!firstItems.ContainsKey(key))
            {
                firstItems[key] = item;
            }

            if (linkKey.Length > 0 && !firstLinks.ContainsKey(linkKey))
            {
                firstLinks[linkKey] = item;
            }
        }

        return duplicates;
    }

    private static List<ImportFieldDifference> CompareImport(object current, ImportedApplication item)
    {
        var currentSnapshot = current is JobApplication app
            ? Snapshot(app)
            : Snapshot((ImportedApplication)current);
        var importedSnapshot = Snapshot(item);
        var differences = new List<ImportFieldDifference>();

        foreach (var (field, importedValue) in importedSnapshot)
        {
            var currentValue = currentSnapshot[field];
            if (!string.Equals(currentValue, importedValue, StringComparison.Ordinal))
            {
                differences.Add(new ImportFieldDifference
                {
                    Field = field,
                    CurrentValue = currentValue,
                    ImportedValue = importedValue
                });
            }
        }

        return differences;
    }

    private static Dictionary<string, string> Snapshot(JobApplication app)
    {
        var snapshot = BaseSnapshot(
            app.CompanyName, app.RoleTitle, app.WorkModel,
            app.Location, app.Source, app.PostLink, app.CompanyWebsite,
            app.TechStack, app.SalaryRange, app.AskedSalaryRange,
            app.ContractMonths, app.Notes, app.FollowUpAt, app.AppliedAt,
            StatusName(app.CurrentStatus));

        for (var round = 1; round <= 5; round++)
        {
            snapshot[$"Interview {round}"] = FormatDate(GetInterviewDate(app, round));
        }

        snapshot["Hired"] = FormatDate(app.HiredAt);

        return snapshot;
    }

    private static Dictionary<string, string> Snapshot(ImportedApplication item)
    {
        var snapshot = BaseSnapshot(
            item.CompanyName, item.RoleTitle, item.WorkModel,
            item.Location, item.Source, item.PostLink, item.CompanyWebsite,
            item.TechStack, item.SalaryRange, item.AskedSalaryRange,
            item.ContractMonths, item.Notes, item.FollowUpAt, item.AppliedAt,
            StatusName(item.Status));

        for (var round = 1; round <= 5; round++)
        {
            snapshot[$"Interview {round}"] = FormatDate(
                item.InterviewDates.TryGetValue(round, out var date) ? date : null);
        }

        snapshot["Hired"] = FormatDate(item.HiredAt);

        return snapshot;
    }

    private static Dictionary<string, string> BaseSnapshot(
        string companyName, string roleTitle, WorkModel workModel,
        string location, string source, string postLink, string companyWebsite,
        string techStack, string salaryRange, string askedSalaryRange,
        int? contractMonths, string notes, DateTimeOffset? followUpAt,
        DateTimeOffset appliedAt, string statusName)
    {
        return new Dictionary<string, string>
        {
            ["Company"] = companyName.Trim(),
            ["Role"] = roleTitle.Trim(),
            ["Work Model"] = WorkModelName(workModel),
            ["Location"] = location.Trim(),
            ["Source"] = source.Trim(),
            ["Job Link"] = postLink.Trim(),
            ["Company Website"] = companyWebsite.Trim(),
            ["Tech Stack"] = techStack.Trim(),
            ["Salary"] = salaryRange.Trim(),
            ["Asked Salary"] = askedSalaryRange.Trim(),
            ["Contract Months"] = contractMonths?.ToString(CultureInfo.InvariantCulture) ?? string.Empty,
            ["Notes"] = notes.Trim(),
            ["Follow-up"] = FormatDate(followUpAt),
            ["Applied"] = FormatDate(appliedAt),
            ["Status"] = statusName
        };
    }

    private static DateTimeOffset? GetInterviewDate(JobApplication app, int round)
    {
        return round switch
        {
            1 => app.InterviewDate1,
            2 => app.InterviewDate2,
            3 => app.InterviewDate3,
            4 => app.InterviewDate4,
            _ => app.InterviewDate5
        };
    }

    private static string FormatDate(DateTimeOffset? date)
    {
        return date?.ToString("dd/MM/yyyy") ?? string.Empty;
    }

    private static string StatusName(ApplicationStatus status)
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

    private static string WorkModelName(WorkModel model)
    {
        return model switch
        {
            WorkModel.Remote => "Remote",
            WorkModel.Hybrid => "Hybrid",
            WorkModel.OnSite => "On-site",
            _ => model.ToString()
        };
    }

    private static void ApplyImportedItem(JobApplication app, ImportedApplication item)
    {
        if (app.CurrentStatus == ApplicationStatus.Considering &&
            item.Status == ApplicationStatus.Applied)
        {
            app.UpdateStatus(
                ApplicationStatus.Applied,
                "Imported from file",
                item.StatusChangedAt ?? item.AppliedAt,
                item.AppliedAt);
        }

        var interviewDates = app.CurrentStatus == ApplicationStatus.Considering
            ? new List<DateTimeOffset?>()
            : Enumerable.Range(1, 5)
                .Select(round => item.InterviewDates.TryGetValue(round, out var date) ? date : (DateTimeOffset?)null)
                .ToList();

        app.Update(
            item.CompanyName,
            item.RoleTitle,
            item.WorkModel,
            item.Location,
            item.Source,
            item.PostLink,
            item.CompanyWebsite,
            item.TechStack,
            item.SalaryRange,
            item.AskedSalaryRange,
            item.Notes,
            item.AppliedAt,
            interviewDates,
            item.ContractMonths,
            app.RejectedAt,
            item.HiredAt ?? app.HiredAt,
            item.FollowUpAt,
            savedAt: item.Status == ApplicationStatus.Considering ? item.AppliedAt : null);

        if (item.Status != app.CurrentStatus)
        {
            try
            {
                app.UpdateStatus(
                    item.Status,
                    "Imported from file",
                    item.StatusChangedAt ?? item.AppliedAt,
                    item.Status == ApplicationStatus.Applied ? item.AppliedAt : null);
            }
            catch (InvalidOperationException)
            {
                // The imported status is not reachable from the current one; keep the current status.
            }
        }
    }

    public async Task<JobApplication?> FindDuplicateAsync(string company, string role, DateTimeOffset? appliedAt, int? excludeId = null)
    {
        var key = GetDedupKey(company, role, appliedAt);
        var apps = await _repository.GetAllAsync();

        return apps.FirstOrDefault(a =>
            a.Id != excludeId &&
            GetDedupKey(a.CompanyName, a.RoleTitle, GetDedupDate(a)) == key);
    }

    private async Task<Company> GetOrCreateCompanyAsync(string companyName)
    {
        var normalized = TextNormalizer.Normalize(companyName);
        var companies = await _repository.GetCompaniesAsync();
        var company = companies.FirstOrDefault(c => c.NormalizedName == normalized);
        if (company != null)
        {
            return company;
        }

        company = new Company(companyName.Trim());
        await _repository.AddCompanyAsync(company);
        return company;
    }

    private static DateTimeOffset GetDedupDate(JobApplication app)
    {
        return app.CurrentStatus == ApplicationStatus.Considering ? app.SavedAt : app.AppliedAt;
    }

    private static string GetDedupKey(string company, string role, DateTimeOffset? appliedAt)
    {
        var dateKey = appliedAt?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? string.Empty;
        return $"{TextNormalizer.Normalize(company)}|{TextNormalizer.Normalize(role)}|{dateKey}";
    }

    private static string NormalizePostLink(string? postLink)
    {
        if (string.IsNullOrWhiteSpace(postLink))
        {
            return string.Empty;
        }

        var link = postLink.Trim().ToLowerInvariant();
        return link.EndsWith('/') ? link[..^1] : link;
    }

    public async Task<ApplicationStatistics> GetStatisticsAsync()
    {
        var apps = await _repository.GetAllAsync();
        var detail = StatisticsCalculator.Calculate(apps);
        var applications = apps
            .Where(a => a.CurrentStatus != ApplicationStatus.Considering)
            .ToList();

        var stats = new ApplicationStatistics
        {
            TotalApplications = detail.TotalApplications,
            RejectedCount = applications.Count(a => a.CurrentStatus == ApplicationStatus.Rejected),
            InterviewCount = applications.Count(a => a.CurrentStatus == ApplicationStatus.Interview),
            RespondedCount = detail.RespondedCount,
            InterviewReachedCount = detail.InterviewReachedCount,
            GhostedCount = detail.GhostedCount,
            HiredCount = detail.HiredCount,
            ConsideringCount = detail.ConsideringCount,
            ResponseRate = detail.ResponseRate,
            InterviewRate = detail.InterviewRate,
            GhostRate = detail.GhostRate,
            AverageResponseDays = detail.ResponseTiming.MeanDays,
            AverageInterviewDays = detail.InterviewTiming.MeanDays,
            AverageRejectionDays = detail.RejectionTiming.MeanDays,
            StatusCounts = apps
                .GroupBy(a => a.CurrentStatus)
                .Select(g => new StatusCount { Status = g.Key, Count = g.Count() })
                .OrderBy(s => s.Status)
                .ToList(),
            TopSources = BuildTopCounts(applications
                .Where(a => !string.IsNullOrWhiteSpace(a.Source))
                .Select(a => a.Source.Trim()), 5),
            TopTechTags = detail.TopTechTags,
            MonthlyCounts = applications
                .GroupBy(a => a.AppliedAt.ToString("yyyy-MM", CultureInfo.InvariantCulture))
                .Select(g => new NameCount { Name = g.Key, Count = g.Count() })
                .OrderBy(m => m.Name)
                .TakeLast(12)
                .ToList(),
            WorkModelCounts = applications
                .GroupBy(a => a.WorkModel.ToString())
                .Select(g => new NameCount { Name = g.Key, Count = g.Count() })
                .OrderByDescending(m => m.Count)
                .ThenBy(m => m.Name)
                .ToList(),
            TopCompanies = applications
                .Where(a => !string.IsNullOrWhiteSpace(a.CompanyName))
                .GroupBy(a => TextNormalizer.Normalize(a.CompanyName), StringComparer.Ordinal)
                .Select(g => new NameCount { Name = g.First().CompanyName.Trim(), Count = g.Count() })
                .OrderByDescending(c => c.Count)
                .ThenBy(c => c.Name)
                .Take(5)
                .ToList()
        };

        return stats;
    }

    private static List<NameCount> BuildTopCounts(IEnumerable<string> values, int take)
    {
        return values
            .GroupBy(v => v, StringComparer.OrdinalIgnoreCase)
            .Select(g => new NameCount { Name = g.First(), Count = g.Count() })
            .OrderByDescending(c => c.Count)
            .ThenBy(c => c.Name)
            .Take(take)
            .ToList();
    }

    public async Task<DetailedStatistics> GetDetailedStatisticsAsync(int maturityDays = 30)
    {
        var apps = await _repository.GetAllAsync();
        return StatisticsCalculator.Calculate(apps, DateTimeOffset.UtcNow, maturityDays);
    }
}
