using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Crab.MockCrm.Data;

public sealed class MockCrmDbContextFactory : IDesignTimeDbContextFactory<MockCrmDbContext>
{
    public MockCrmDbContext CreateDbContext(string[] args)
    {
        var dataDirectory = Path.Combine(Directory.GetCurrentDirectory(), "Data");
        Directory.CreateDirectory(dataDirectory);

        var options = new DbContextOptionsBuilder<MockCrmDbContext>()
            .UseSqlite($"Data Source={Path.Combine(dataDirectory, "crab-mock-crm.db")}")
            .Options;

        return new MockCrmDbContext(options);
    }
}
