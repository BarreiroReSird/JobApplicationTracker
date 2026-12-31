using JobTracker.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace JobTracker.Infrastructure.Data;

public class AppDbContext : DbContext
{
    public DbSet<JobApplication> JobApplications { get; set; }
    public DbSet<Company> Companies { get; set; }
    public DbSet<StatusHistory> StatusHistories { get; set; }
    public DbSet<Interview> Interviews { get; set; }

    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<JobApplication>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.CompanyName).IsRequired();
            entity.Property(e => e.RoleTitle).IsRequired();
            
            // Optional link to a shared company. CompanyName stays as the display snapshot.
            entity.HasOne<Company>()
                  .WithMany()
                  .HasForeignKey(a => a.CompanyId);

            // One-to-many: A JobApplication has many StatusHistory items
            entity.HasMany(e => e.StatusHistory)
                  .WithOne()
                  .HasForeignKey(h => h.JobApplicationId)
                  .OnDelete(DeleteBehavior.Cascade);

            // One-to-many: A JobApplication has many Interviews
            entity.HasMany(e => e.Interviews)
                  .WithOne()
                  .HasForeignKey(i => i.JobApplicationId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Company>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).IsRequired();
            entity.Property(e => e.NormalizedName).IsRequired();
            entity.HasIndex(e => e.NormalizedName).IsUnique();
        });

        modelBuilder.Entity<StatusHistory>(entity =>
        {
            entity.HasKey(e => e.Id);
        });

        modelBuilder.Entity<Interview>(entity =>
        {
            entity.HasKey(e => e.Id);
        });
    }
}
