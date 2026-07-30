using WaySprout.Application.Enums;
using WaySprout.Application.UseCases.GetJobApplications;
using WaySprout.Domain.Entities;
using WaySprout.Domain.Enums;
using WaySprout.Infrastructure.Repositories;
using WaySprout.Infrastructure.Tests.Persistence;

namespace WaySprout.Infrastructure.Tests.Repositories;

public class SqliteJobApplicationRepositoryTests
{
  private static readonly Guid UserId = Guid.Parse("11111111-1111-1111-1111-111111111111");

  [Fact]
  public async Task GetAllAsync_NoFilter_ReturnsAllSeeded()
  {
    using var fixture = new SqliteInMemoryFixture();
    await SeedThreeApplicationsAsync(fixture);

    var result = await Repository(fixture).GetAllAsync(EmptyFilter());

    Assert.Equal(["Nébula Soft", "Cronos Digital", "Vertice Labs"], result.Select(a => a.Company));
  }

  [Fact]
  public async Task GetAllAsync_SearchTextMatchesCompany_ReturnsOnlyThatApplication()
  {
    using var fixture = new SqliteInMemoryFixture();
    await SeedThreeApplicationsAsync(fixture);

    var result = await Repository(fixture).GetAllAsync(EmptyFilter() with { SearchText = "nébula" });

    var application = Assert.Single(result);
    Assert.Equal("Nébula Soft", application.Company);
  }

  [Fact]
  public async Task GetAllAsync_SearchTextMatchesPosition_ReturnsOnlyThatApplication()
  {
    using var fixture = new SqliteInMemoryFixture();
    await SeedThreeApplicationsAsync(fixture);

    var result = await Repository(fixture).GetAllAsync(EmptyFilter() with { SearchText = "analyst" });

    var application = Assert.Single(result);
    Assert.Equal("Vertice Labs", application.Company);
  }

  [Fact]
  public async Task GetAllAsync_SearchTextMatchesNothing_ReturnsEmpty()
  {
    using var fixture = new SqliteInMemoryFixture();
    await SeedThreeApplicationsAsync(fixture);

    var result = await Repository(fixture).GetAllAsync(EmptyFilter() with { SearchText = "nonexistent" });

    Assert.Empty(result);
  }

  [Fact]
  public async Task GetAllAsync_StatusFilterMatchesSeededStatus_ReturnsAll()
  {
    using var fixture = new SqliteInMemoryFixture();
    await SeedThreeApplicationsAsync(fixture);

    var result = await Repository(fixture).GetAllAsync(
      EmptyFilter() with { Statuses = new HashSet<ApplicationStatus> { ApplicationStatus.Applied } });

    Assert.Equal(3, result.Count);
  }

  [Fact]
  public async Task GetAllAsync_StatusFilterMatchesNoSeededStatus_ReturnsEmpty()
  {
    using var fixture = new SqliteInMemoryFixture();
    await SeedThreeApplicationsAsync(fixture);

    var result = await Repository(fixture).GetAllAsync(
      EmptyFilter() with { Statuses = new HashSet<ApplicationStatus> { ApplicationStatus.Rejected } });

    Assert.Empty(result);
  }

  [Fact]
  public async Task GetAllAsync_AppliedFrom_ExcludesEarlierApplications()
  {
    using var fixture = new SqliteInMemoryFixture();
    await SeedThreeApplicationsAsync(fixture);

    var result = await Repository(fixture).GetAllAsync(
      EmptyFilter() with { AppliedFrom = new DateOnly(2026, 6, 1) });

    Assert.Equal(["Cronos Digital", "Vertice Labs"], result.Select(a => a.Company));
  }

  [Fact]
  public async Task GetAllAsync_AppliedTo_ExcludesLaterApplications()
  {
    using var fixture = new SqliteInMemoryFixture();
    await SeedThreeApplicationsAsync(fixture);

    var result = await Repository(fixture).GetAllAsync(
      EmptyFilter() with { AppliedTo = new DateOnly(2026, 6, 2) });

    Assert.Equal(["Nébula Soft", "Cronos Digital"], result.Select(a => a.Company));
  }

  [Fact]
  public async Task GetAllAsync_AppliedFromAndTo_ReturnsOnlyWithinRange()
  {
    using var fixture = new SqliteInMemoryFixture();
    await SeedThreeApplicationsAsync(fixture);

    var result = await Repository(fixture).GetAllAsync(
      EmptyFilter() with { AppliedFrom = new DateOnly(2026, 6, 1), AppliedTo = new DateOnly(2026, 6, 10) });

    var application = Assert.Single(result);
    Assert.Equal("Cronos Digital", application.Company);
  }

  [Fact]
  public async Task GetAllAsync_SortByCompanyAscending_ReturnsAlphabeticalOrder()
  {
    using var fixture = new SqliteInMemoryFixture();
    await SeedThreeApplicationsAsync(fixture);

    var result = await Repository(fixture).GetAllAsync(
      EmptyFilter() with { SortBy = JobApplicationSortCriteria.Company, Direction = SortDirection.Asc });

    Assert.Equal(["Cronos Digital", "Nébula Soft", "Vertice Labs"], result.Select(a => a.Company));
  }

  [Fact]
  public async Task GetAllAsync_SortByCompanyDescending_ReturnsReverseAlphabeticalOrder()
  {
    using var fixture = new SqliteInMemoryFixture();
    await SeedThreeApplicationsAsync(fixture);

    var result = await Repository(fixture).GetAllAsync(
      EmptyFilter() with { SortBy = JobApplicationSortCriteria.Company, Direction = SortDirection.Desc });

    Assert.Equal(["Vertice Labs", "Nébula Soft", "Cronos Digital"], result.Select(a => a.Company));
  }

  [Fact]
  public async Task GetAllAsync_SortByDateAppliedDescending_ReturnsMostRecentFirst()
  {
    using var fixture = new SqliteInMemoryFixture();
    await SeedThreeApplicationsAsync(fixture);

    var result = await Repository(fixture).GetAllAsync(
      EmptyFilter() with { SortBy = JobApplicationSortCriteria.DateApplied, Direction = SortDirection.Desc });

    Assert.Equal(["Vertice Labs", "Cronos Digital", "Nébula Soft"], result.Select(a => a.Company));
  }

  [Fact]
  public async Task GetByIdAsync_ExistingId_ReturnsApplication()
  {
    using var fixture = new SqliteInMemoryFixture();
    await SeedThreeApplicationsAsync(fixture);
    var seeded = await Repository(fixture).GetAllAsync(EmptyFilter());
    var targetId = seeded.First(a => a.Company == "Cronos Digital").Id;

    var found = await Repository(fixture).GetByIdAsync(targetId);

    Assert.NotNull(found);
    Assert.Equal("Cronos Digital", found.Company);
  }

  [Fact]
  public async Task GetByIdAsync_UnknownId_ReturnsNull()
  {
    using var fixture = new SqliteInMemoryFixture();

    var found = await Repository(fixture).GetByIdAsync(Guid.NewGuid());

    Assert.Null(found);
  }

  [Fact]
  public async Task AddAsync_NewApplication_AppearsInGetAll()
  {
    using var fixture = new SqliteInMemoryFixture();
    await SeedThreeApplicationsAsync(fixture);
    var repository = Repository(fixture);
    var newApp = JobApplication.Create(
      Guid.NewGuid(), UserId, "New Corp", "Tester", "Desc.", new DateOnly(2026, 7, 13));

    await repository.AddAsync(newApp);
    var result = await Repository(fixture).GetAllAsync(EmptyFilter());

    Assert.Equal(4, result.Count);
    Assert.Contains(result, a => a.Id == newApp.Id);
  }

  [Fact]
  public async Task UpdateAsync_ExistingApplication_ReflectsChange()
  {
    using var fixture = new SqliteInMemoryFixture();
    await SeedThreeApplicationsAsync(fixture);
    var repository = Repository(fixture);
    var existing = (await repository.GetAllAsync(EmptyFilter())).First();

    existing.Update(ApplicationStatus.Interviewing, DateTime.UtcNow);
    var found = await repository.UpdateAsync(existing);
    var updated = await repository.GetByIdAsync(existing.Id);

    Assert.True(found);
    Assert.NotNull(updated);
    Assert.Equal(ApplicationStatus.Interviewing, updated.Status);
  }

  [Fact]
  public async Task UpdateAsync_UnknownId_ReturnsFalse()
  {
    using var fixture = new SqliteInMemoryFixture();
    var repository = Repository(fixture);
    var unknown = JobApplication.Create(
      Guid.NewGuid(), UserId, "Ghost Corp", "Dev", "Desc.", new DateOnly(2026, 7, 13));

    var found = await repository.UpdateAsync(unknown);

    Assert.False(found);
  }

  private static SqliteJobApplicationRepository Repository(SqliteInMemoryFixture fixture) =>
    new(fixture.CreateContext());

  private static async Task SeedThreeApplicationsAsync(SqliteInMemoryFixture fixture)
  {
    await using var context = fixture.CreateContext();
    context.JobApplications.AddRange(
      JobApplication.Create(Guid.NewGuid(), UserId, "Nébula Soft", "Backend Engineer", "Desc.", new DateOnly(2026, 5, 12)),
      JobApplication.Create(Guid.NewGuid(), UserId, "Cronos Digital", "Frontend Engineer", "Desc.", new DateOnly(2026, 6, 2)),
      JobApplication.Create(Guid.NewGuid(), UserId, "Vertice Labs", "Data Analyst", "Desc.", new DateOnly(2026, 6, 20)));
    await context.SaveChangesAsync();
  }

  private static JobApplicationFilter EmptyFilter() =>
    new(SearchText: null, Statuses: new HashSet<ApplicationStatus>(), AppliedFrom: null, AppliedTo: null, SortBy: null, Direction: null);
}
