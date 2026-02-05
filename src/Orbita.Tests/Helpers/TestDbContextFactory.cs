using Microsoft.EntityFrameworkCore;
using Orbita.Infrastructure.Data;

namespace Orbita.Tests.Helpers;

public static class TestDbContextFactory
{
    public static OrbitaDbContext Create(string? databaseName = null)
    {
        var options = new DbContextOptionsBuilder<OrbitaDbContext>()
            .UseInMemoryDatabase(databaseName ?? Guid.NewGuid().ToString())
            .Options;

        var context = new OrbitaDbContext(options);
        context.Database.EnsureCreated();
        return context;
    }
}
