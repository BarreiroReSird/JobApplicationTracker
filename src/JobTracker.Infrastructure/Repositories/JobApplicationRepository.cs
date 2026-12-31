using JobTracker.Application.Interfaces;
using JobTracker.Domain.Entities;
using JobTracker.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace JobTracker.Infrastructure.Repositories;

public class JobApplicationRepository : IJobApplicationRepository
{
    private readonly AppDbContext _context;

    public JobApplicationRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<List<JobApplication>> GetAllAsync()
    {
        return await _context.JobApplications
            .Include(a => a.StatusHistory)
            .Include(a => a.Interviews)
            .ToListAsync();
    }

    public async Task<JobApplication?> GetByIdAsync(int id)
    {
        return await _context.JobApplications
            .Include(a => a.StatusHistory)
            .Include(a => a.Interviews)
            .FirstOrDefaultAsync(a => a.Id == id);
    }

    public async Task<List<Company>> GetCompaniesAsync()
    {
        return await _context.Companies.ToListAsync();
    }

    public async Task AddCompanyAsync(Company company)
    {
        await _context.Companies.AddAsync(company);
    }

    public async Task AddAsync(JobApplication application)
    {
        await _context.JobApplications.AddAsync(application);
    }

    public Task UpdateAsync(JobApplication application)
    {
        _context.JobApplications.Update(application);
        return Task.CompletedTask;
    }

    public Task DeleteAsync(JobApplication application)
    {
        _context.JobApplications.Remove(application);
        return Task.CompletedTask;
    }

    public async Task DeleteCompaniesWithoutApplicationsAsync()
    {
        var usedCompanyIds = await _context.JobApplications
            .Where(a => a.CompanyId != null)
            .Select(a => a.CompanyId!.Value)
            .Distinct()
            .ToListAsync();

        var orphanCompanies = await _context.Companies
            .Where(c => !usedCompanyIds.Contains(c.Id))
            .ToListAsync();

        _context.Companies.RemoveRange(orphanCompanies);
    }

    public async Task SaveChangesAsync()
    {
        await _context.SaveChangesAsync();
    }
}
