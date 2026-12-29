using JobTracker.Domain.Entities;

namespace JobTracker.Application.Interfaces;

public interface IJobApplicationRepository
{
    Task<List<JobApplication>> GetAllAsync();
    Task<JobApplication?> GetByIdAsync(int id);
    Task<List<Company>> GetCompaniesAsync();
    Task AddCompanyAsync(Company company);
    Task AddAsync(JobApplication application);
    Task UpdateAsync(JobApplication application);
    Task DeleteAsync(JobApplication application);
    Task DeleteCompaniesWithoutApplicationsAsync();
    Task SaveChangesAsync();
}
