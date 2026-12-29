using JobTracker.Domain;
using JobTracker.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace JobTracker.Infrastructure.Data;

public static class CompanyBackfill
{
    public static void Backfill(AppDbContext context)
    {
        var companies = context.Companies
            .AsEnumerable()
            .GroupBy(c => c.NormalizedName, StringComparer.Ordinal)
            .ToDictionary(g => g.Key, g => g.First(), StringComparer.Ordinal);

        var pending = new List<(JobApplication App, Company Company)>();
        foreach (var app in context.JobApplications.Where(a => a.CompanyId == null))
        {
            var normalized = TextNormalizer.Normalize(app.CompanyName);
            if (normalized.Length == 0)
            {
                continue;
            }

            if (!companies.TryGetValue(normalized, out var company))
            {
                company = new Company(app.CompanyName.Trim());
                context.Companies.Add(company);
                companies[normalized] = company;
            }

            pending.Add((app, company));
        }

        if (pending.Count == 0)
        {
            return;
        }

        // Save once so new companies get their Id, then link the applications.
        context.SaveChanges();
        foreach (var (app, company) in pending)
        {
            app.AssignCompany(company.Id);
        }

        context.SaveChanges();
    }
}
