using Microsoft.EntityFrameworkCore;
using WaySprout.Domain.Entities;

using WaySprout.Infrastructure.Persistence;

namespace WaySprout.Infrastructure.Tests.Persistence;

public class WaySproutDbContextTests
{
  [Fact]
  public async Task Notes_RoundTrip_PreservesListContents()
  {
    using var fixture = new SqliteInMemoryFixture();
    var application = JobApplication.Create(
      Guid.NewGuid(), Guid.NewGuid(), "Nébula Soft", "Backend Engineer", "Desc.", new DateOnly(2026, 7, 16));

    await using (var writeContext = fixture.CreateContext())
    {
      writeContext.JobApplications.Add(application);
      // JobApplication no expone hoy un método público para añadir notas;
      // Entry(...).Property(...).CurrentValue es la vía soportada por EF Core
      // para fijar el valor de una propiedad directamente sobre una entidad rastreada.
      writeContext.Entry(application).Property(a => a.Notes).CurrentValue =
        new List<string> { "Called recruiter", "Sent portfolio" };
      await writeContext.SaveChangesAsync();
    }

    await using var readContext = fixture.CreateContext();
    var reloaded = await readContext.JobApplications.SingleAsync(a => a.Id == application.Id);

    Assert.Equal(["Called recruiter", "Sent portfolio"], reloaded.Notes);
  }
}