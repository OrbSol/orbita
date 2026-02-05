using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Moq;
using Orbita.Infrastructure.Data;
using Orbita.Infrastructure.Services;
using Orbita.Tests.Helpers;

namespace Orbita.Tests.Services;

public class ErrorLogServiceTests
{
    [Fact]
    public async Task LogErrorAsync_WritesToDatabase()
    {
        var dbName = Guid.NewGuid().ToString();
        var db = TestDbContextFactory.Create(dbName);

        var services = new ServiceCollection();
        services.AddDbContext<OrbitaDbContext>(o =>
            o.UseInMemoryDatabase(dbName));
        var sp = services.BuildServiceProvider();

        var logger = new Mock<ILogger<ErrorLogService>>();
        var service = new ErrorLogService(sp, logger.Object);

        await service.LogErrorAsync("TestSource", "Test error message", "stack trace", "context info", tenantId: 1);

        // Use a fresh context to verify
        var verifyDb = TestDbContextFactory.Create(dbName);
        var errors = verifyDb.ErrorLogs.ToList();

        errors.Should().HaveCount(1);
        errors[0].Source.Should().Be("TestSource");
        errors[0].Message.Should().Be("Test error message");
        errors[0].StackTrace.Should().Be("stack trace");
        errors[0].Context.Should().Be("context info");
        errors[0].TenantId.Should().Be(1);
    }

    [Fact]
    public async Task LogErrorAsync_WithNullTenantId_Succeeds()
    {
        var dbName = Guid.NewGuid().ToString();

        var services = new ServiceCollection();
        services.AddDbContext<OrbitaDbContext>(o =>
            o.UseInMemoryDatabase(dbName));
        var sp = services.BuildServiceProvider();

        var logger = new Mock<ILogger<ErrorLogService>>();
        var service = new ErrorLogService(sp, logger.Object);

        await service.LogErrorAsync("TestSource", "Error with no tenant");

        var verifyDb = TestDbContextFactory.Create(dbName);
        var errors = verifyDb.ErrorLogs.ToList();

        errors.Should().HaveCount(1);
        errors[0].TenantId.Should().BeNull();
        errors[0].StackTrace.Should().BeNull();
        errors[0].Context.Should().BeNull();
    }
}
