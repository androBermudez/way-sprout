using Microsoft.EntityFrameworkCore;

using WaySprout.Domain.Entities;

namespace WaySprout.Infrastructure.Persistence;

public class WaySproutDbContext(DbContextOptions<WaySproutDbContext> options) : DbContext(options)
{
  public DbSet<JobApplication> JobApplications => Set<JobApplication>();

  protected override void OnModelCreating(ModelBuilder modelBuilder)
  {
    modelBuilder.ApplyConfiguration(new JobApplicationEntityConfiguration());
  }
}