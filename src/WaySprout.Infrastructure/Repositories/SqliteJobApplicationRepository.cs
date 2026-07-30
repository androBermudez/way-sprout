using Microsoft.EntityFrameworkCore;

using WaySprout.Application.Enums;
using WaySprout.Application.Ports;
using WaySprout.Application.UseCases.GetJobApplications;
using WaySprout.Domain.Entities;
using WaySprout.Infrastructure.Persistence;

namespace WaySprout.Infrastructure.Repositories;

public class SqliteJobApplicationRepository(WaySproutDbContext context) : IJobApplicationRepository
{
  public async Task<IReadOnlyList<JobApplication>> GetAllAsync(JobApplicationFilter filter)
  {
    IQueryable<JobApplication> query = context.JobApplications;

    if (!string.IsNullOrWhiteSpace(filter.SearchText))
    {
      query = query.Where(a =>
        EF.Functions.Like(a.Company, $"%{filter.SearchText}%") ||
        EF.Functions.Like(a.Position, $"%{filter.SearchText}%"));
    }

    if (filter.Statuses.Count > 0)
    {
      query = query.Where(a => filter.Statuses.Contains(a.Status));
    }

    if (filter.AppliedFrom is { } from)
    {
      query = query.Where(a => a.AppliedOn >= from);
    }

    if (filter.AppliedTo is { } to)
    {
      query = query.Where(a => a.AppliedOn <= to);
    }

    query = Sort(query, filter.SortBy, filter.Direction);

    return await query.ToListAsync();
  }

  private static IQueryable<JobApplication> Sort(
    IQueryable<JobApplication> query,
    JobApplicationSortCriteria? sortBy,
    SortDirection? direction)
  {
    var descending = direction == SortDirection.Desc;

    return sortBy switch
    {
      JobApplicationSortCriteria.Company => descending
        ? query.OrderByDescending(a => a.Company)
        : query.OrderBy(a => a.Company),
      JobApplicationSortCriteria.Position => descending
        ? query.OrderByDescending(a => a.Position)
        : query.OrderBy(a => a.Position),
      JobApplicationSortCriteria.DateApplied => descending
        ? query.OrderByDescending(a => a.AppliedOn)
        : query.OrderBy(a => a.AppliedOn),
      _ => query.OrderBy(a => a.AppliedOn),
    };
  }

  public async Task<JobApplication?> GetByIdAsync(Guid id) =>
    await context.JobApplications.FindAsync(id);

  public async Task AddAsync(JobApplication application)
  {
    context.JobApplications.Add(application);
    await context.SaveChangesAsync();
  }

  public async Task<bool> UpdateAsync(JobApplication application)
  {
    var exists = await context.JobApplications.AnyAsync(a => a.Id == application.Id);
    if (!exists)
    {
      return false;
    }

    if (context.Entry(application).State == EntityState.Detached)
    {
      context.JobApplications.Update(application);
    }

    await context.SaveChangesAsync();
    return true;
  }
}
