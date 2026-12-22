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
        string? jobTitle = null,
        string? postLink = null,
        string? companyWebsite = null,
        string? salaryRange = null,
        string? askedSalaryRange = null,
        int? contractMonths = null,
        string? techStack = null,
        string? notes = null,
        DateTimeOffset? appliedAt = null,
        IReadOnlyList<DateTimeOffset?>? interviewDates = null,
        DateTimeOffset? followUpAt = null)
    {
        var app = new JobApplication(company, role, workModel, location, source,
            techStack: techStack, notes: notes, appliedAt: appliedAt,
            salaryRange: salaryRange, askedSalaryRange: askedSalaryRange,
            jobTitle: jobTitle, postLink: postLink, companyWebsite: companyWebsite,
            contractMonths: contractMonths, followUpAt: followUpAt);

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
            .Where(a => IsActiveStatus(a.CurrentStatus) && a.LastUpdatedAt < cutoff)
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
            .Where(a => IsActiveStatus(a.CurrentStatus) &&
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
            await _repository.AddAsync(app);
        }

        await _repository.SaveChangesAsync();
        return samples.Count;
    }

    private static bool IsActiveStatus(ApplicationStatus status)
    {
        return status is ApplicationStatus.Applied or ApplicationStatus.Interview;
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
    }

    public async Task<ImportResult> ImportApplicationsAsync(
        IEnumerable<ImportedApplication> items,
        IReadOnlyCollection<ImportedApplication>? updateDuplicates = null)
    {
        var existing = await _repository.GetAllAsync();
        var seen = existing
            .Select(a => GetDedupKey(a.CompanyName, a.RoleTitle, a.AppliedAt))
            .ToHashSet();
        var existingApps = new HashSet<JobApplication>(existing);
        var appsByKey = existing
            .GroupBy(a => GetDedupKey(a.CompanyName, a.RoleTitle, a.AppliedAt))
            .ToDictionary(g => g.Key, g => g.First());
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
            if (!seen.Add(key))
            {
                if (updateDuplicates?.Contains(item) == true &&
                    appsByKey.TryGetValue(key, out var duplicate))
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
                    catch (ArgumentException)
                    {
                        result.Invalid++;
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
                    appliedAt: item.AppliedAt,
                    jobTitle: item.JobTitle,
                    postLink: item.PostLink,
                    companyWebsite: item.CompanyWebsite,
                    followUpAt: item.FollowUpAt);

                foreach (var (round, date) in item.InterviewDates)
                {
                    app.AddInterview(round, date);
                }

                if (item.Status != ApplicationStatus.Applied)
                {
                    app.UpdateStatus(item.Status, "Imported from file", item.StatusChangedAt ?? item.AppliedAt);
                }

                company = await ResolveCompanyAsync(item);
            }
            catch (ArgumentException)
            {
                result.Invalid++;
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
            .GroupBy(a => GetDedupKey(a.CompanyName, a.RoleTitle, a.AppliedAt))
            .ToDictionary(g => g.Key, g => g.First());
        var firstItems = new Dictionary<string, ImportedApplication>();
        var duplicates = new List<ImportDuplicate>();

        for (var i = 0; i < items.Count; i++)
        {
            var item = items[i];
            var key = GetDedupKey(item.CompanyName, item.RoleTitle, item.AppliedAt);

            object? current = null;
            JobApplication? existingApp = null;
            if (firstItems.TryGetValue(key, out var first))
            {
                current = first;
            }
            else if (appsByKey.TryGetValue(key, out existingApp))
            {
                current = existingApp;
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
            app.CompanyName, app.JobTitle, app.RoleTitle, app.WorkModel,
            app.Location, app.Source, app.PostLink, app.CompanyWebsite,
            app.TechStack, app.SalaryRange, app.AskedSalaryRange,
            app.ContractMonths, app.Notes, app.FollowUpAt, app.AppliedAt,
            StatusName(app.CurrentStatus));

        for (var round = 1; round <= 5; round++)
        {
            snapshot[$"Entrevista {round}"] = FormatDate(GetInterviewDate(app, round));
        }

        return snapshot;
    }

    private static Dictionary<string, string> Snapshot(ImportedApplication item)
    {
        var snapshot = BaseSnapshot(
            item.CompanyName, item.JobTitle, item.RoleTitle, item.WorkModel,
            item.Location, item.Source, item.PostLink, item.CompanyWebsite,
            item.TechStack, item.SalaryRange, item.AskedSalaryRange,
            item.ContractMonths, item.Notes, item.FollowUpAt, item.AppliedAt,
            StatusName(item.Status));

        for (var round = 1; round <= 5; round++)
        {
            snapshot[$"Entrevista {round}"] = FormatDate(
                item.InterviewDates.TryGetValue(round, out var date) ? date : null);
        }

        return snapshot;
    }

    private static Dictionary<string, string> BaseSnapshot(
        string companyName, string jobTitle, string roleTitle, WorkModel workModel,
        string location, string source, string postLink, string companyWebsite,
        string techStack, string salaryRange, string askedSalaryRange,
        int? contractMonths, string notes, DateTimeOffset? followUpAt,
        DateTimeOffset appliedAt, string statusName)
    {
        return new Dictionary<string, string>
        {
            ["Empresa"] = companyName.Trim(),
            ["Vaga"] = jobTitle.Trim(),
            ["Cargo"] = roleTitle.Trim(),
            ["Presença"] = WorkModelName(workModel),
            ["Localização"] = location.Trim(),
            ["Origem"] = source.Trim(),
            ["Link da Vaga"] = postLink.Trim(),
            ["Site da Empresa"] = companyWebsite.Trim(),
            ["Tech Stack"] = techStack.Trim(),
            ["Salário"] = salaryRange.Trim(),
            ["Salário pedido"] = askedSalaryRange.Trim(),
            ["Meses de contrato"] = contractMonths?.ToString(CultureInfo.InvariantCulture) ?? string.Empty,
            ["Notas"] = notes.Trim(),
            ["Follow-up"] = FormatDate(followUpAt),
            ["Candidatura"] = FormatDate(appliedAt),
            ["Estado"] = statusName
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
            ApplicationStatus.Applied => "Enviada",
            ApplicationStatus.Interview => "Em Entrevistas",
            ApplicationStatus.Rejected => "Rejeitado",
            ApplicationStatus.Ghosted => "Sem Resposta",
            _ => status.ToString()
        };
    }

    private static string WorkModelName(WorkModel model)
    {
        return model switch
        {
            WorkModel.Remote => "Remoto",
            WorkModel.Hybrid => "Híbrido",
            WorkModel.OnSite => "Presencial",
            _ => model.ToString()
        };
    }

    private static void ApplyImportedItem(JobApplication app, ImportedApplication item)
    {
        var interviewDates = new List<DateTimeOffset?>();
        for (var round = 1; round <= 5; round++)
        {
            interviewDates.Add(item.InterviewDates.TryGetValue(round, out var date) ? date : null);
        }

        app.Update(
            item.CompanyName,
            item.JobTitle,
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
            app.HiredAt,
            item.FollowUpAt);

        if (item.Status != app.CurrentStatus)
        {
            try
            {
                app.UpdateStatus(item.Status, "Imported from file", item.StatusChangedAt ?? item.AppliedAt);
            }
            catch (InvalidOperationException)
            {
                // The imported status is not reachable from the current one; keep the current status.
            }
        }
    }

    public async Task<JobApplication?> FindDuplicateAsync(string company, string role, DateTimeOffset appliedAt, int? excludeId = null)
    {
        var key = GetDedupKey(company, role, appliedAt);
        var apps = await _repository.GetAllAsync();

        return apps.FirstOrDefault(a =>
            a.Id != excludeId &&
            GetDedupKey(a.CompanyName, a.RoleTitle, a.AppliedAt) == key);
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

    private static string GetDedupKey(string company, string role, DateTimeOffset appliedAt)
    {
        return $"{TextNormalizer.Normalize(company)}|{TextNormalizer.Normalize(role)}|{appliedAt:yyyy-MM-dd}";
    }

    public async Task<ApplicationStatistics> GetStatisticsAsync()
    {
        var apps = await _repository.GetAllAsync();
        var stats = new ApplicationStatistics();

        stats.TotalApplications = apps.Count;
        stats.RejectedCount = apps.Count(a => a.CurrentStatus == ApplicationStatus.Rejected);
        stats.InterviewCount = apps.Count(a => a.CurrentStatus == ApplicationStatus.Interview);
        stats.GhostedCount = apps.Count(a => a.CurrentStatus == ApplicationStatus.Ghosted);
        stats.HiredCount = apps.Count(a => a.HiredAt.HasValue);
        stats.InterviewReachedCount = apps.Count(HasReachedInterview);

        stats.StatusCounts = apps
            .GroupBy(a => a.CurrentStatus)
            .Select(g => new StatusCount { Status = g.Key, Count = g.Count() })
            .OrderBy(s => s.Status)
            .ToList();

        var respondedApps = apps.Where(a => a.StatusHistory.Any()).ToList();
        stats.RespondedCount = respondedApps.Count;
        if (apps.Count > 0)
        {
            stats.ResponseRate = Math.Round(respondedApps.Count * 100.0 / apps.Count, 1);
            stats.InterviewRate = Math.Round(stats.InterviewReachedCount * 100.0 / apps.Count, 1);
            stats.GhostRate = Math.Round(stats.GhostedCount * 100.0 / apps.Count, 1);
        }

        // Calculate average response time (from Applied to first status change)
        if (respondedApps.Any())
        {
            double totalDays = 0;
            foreach (var app in respondedApps)
            {
                var firstChange = app.StatusHistory.OrderBy(h => h.ChangedAt).First();
                var days = (firstChange.ChangedAt - app.AppliedAt).TotalDays;
                totalDays += days;
            }
            stats.AverageResponseDays = Math.Round(totalDays / respondedApps.Count, 1);
        }

        stats.AverageInterviewDays = AverageDaysToStatus(apps, ApplicationStatus.Interview);
        stats.AverageRejectionDays = AverageDaysToStatus(apps, ApplicationStatus.Rejected);

        stats.TopSources = apps
            .Where(a => !string.IsNullOrWhiteSpace(a.Source))
            .GroupBy(a => a.Source.Trim(), StringComparer.OrdinalIgnoreCase)
            .Select(g => new NameCount { Name = g.Key, Count = g.Count() })
            .OrderByDescending(s => s.Count)
            .ThenBy(s => s.Name)
            .Take(5)
            .ToList();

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

        stats.MonthlyCounts = apps
            .GroupBy(a => a.AppliedAt.ToString("yyyy-MM", CultureInfo.InvariantCulture))
            .Select(g => new NameCount { Name = g.Key, Count = g.Count() })
            .OrderBy(m => m.Name)
            .TakeLast(12)
            .ToList();

        stats.WorkModelCounts = apps
            .GroupBy(a => a.WorkModel.ToString())
            .Select(g => new NameCount { Name = g.Key, Count = g.Count() })
            .OrderByDescending(m => m.Count)
            .ThenBy(m => m.Name)
            .ToList();

        stats.TopCompanies = apps
            .Where(a => !string.IsNullOrWhiteSpace(a.CompanyName))
            .GroupBy(a => TextNormalizer.Normalize(a.CompanyName), StringComparer.Ordinal)
            .Select(g => new NameCount { Name = g.First().CompanyName.Trim(), Count = g.Count() })
            .OrderByDescending(c => c.Count)
            .ThenBy(c => c.Name)
            .Take(5)
            .ToList();

        stats.SourceStats = apps
            .Where(a => !string.IsNullOrWhiteSpace(a.Source))
            .GroupBy(a => a.Source.Trim(), StringComparer.OrdinalIgnoreCase)
            .Select(g =>
            {
                var group = g.ToList();
                var total = group.Count;
                var responded = group.Count(a => a.StatusHistory.Any());
                var interviewed = group.Count(HasReachedInterview);
                return new SourceStat
                {
                    Name = g.Key,
                    Total = total,
                    ResponseRate = total == 0 ? 0 : Math.Round(responded * 100.0 / total, 1),
                    InterviewRate = total == 0 ? 0 : Math.Round(interviewed * 100.0 / total, 1)
                };
            })
            .OrderByDescending(s => s.Total)
            .ThenBy(s => s.Name)
            .Take(8)
            .ToList();

        return stats;
    }

    public async Task<DetailedStatistics> GetDetailedStatisticsAsync(int maturityDays = 30)
    {
        var apps = await _repository.GetAllAsync();
        return StatisticsCalculator.Calculate(apps, DateTimeOffset.UtcNow, maturityDays);
    }

    private static double AverageDaysToStatus(List<JobApplication> apps, ApplicationStatus status)
    {
        double totalDays = 0;
        var count = 0;

        foreach (var app in apps)
        {
            var firstChange = app.StatusHistory
                .Where(h => h.ToStatus == status)
                .OrderBy(h => h.ChangedAt)
                .FirstOrDefault();
            if (firstChange == null)
            {
                continue;
            }

            totalDays += (firstChange.ChangedAt - app.AppliedAt).TotalDays;
            count++;
        }

        return count == 0 ? 0 : Math.Round(totalDays / count, 1);
    }

    private static bool HasReachedInterview(JobApplication app)
    {
        if (app.CurrentStatus == ApplicationStatus.Interview)
        {
            return true;
        }

        return app.StatusHistory.Any(h => h.ToStatus == ApplicationStatus.Interview);
    }
}
