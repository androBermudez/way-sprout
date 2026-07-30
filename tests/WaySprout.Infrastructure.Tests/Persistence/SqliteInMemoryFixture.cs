using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

using WaySprout.Infrastructure.Persistence;

namespace WaySprout.Infrastructure.Tests.Persistence;

public sealed class SqliteInMemoryFixture : IDisposable
{
  private readonly SqliteConnection _connection = new("Data Source=:memory:");

  public SqliteInMemoryFixture()
  {
    _connection.Open();

    using var context = CreateContext();
    context.Database.EnsureCreated();
  }

  public WaySproutDbContext CreateContext()
  {
    var options = new DbContextOptionsBuilder<WaySproutDbContext>()
      .UseSqlite(_connection)
      .Options;

    return new WaySproutDbContext(options);
  }

  public void Dispose() => _connection.Dispose();
}