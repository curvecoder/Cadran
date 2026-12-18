using Ledger.Features.Security.Context;
using Ledger.Infrastructure.Data;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Ledger.Tests.Fixtures;

public static class TestDbContextFactory
{
    public static (AppDbContext context, SqliteConnection connection) Create(string userId = "test-user-id", TimeProvider? timeProvider = null, IInterceptor? interceptor = null)
    {
        var connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();

        var optionsBuilder = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connection);
        if (interceptor is not null)
        {
            optionsBuilder.AddInterceptors(interceptor);
        }

        var options = optionsBuilder.Options;

        var mockCurrentUserService = new TestCurrentUserService(userId);
        var context = new AppDbContext(options, mockCurrentUserService, timeProvider);
        context.Database.EnsureCreated();

        return (context, connection);
    }

    private class TestCurrentUserService : ICurrentUserService
    {
        public TestCurrentUserService(string userId)
        {
            UserId = userId;
        }

        public string? UserId { get; }
        public string? UserEmail => "test@Ledger.local";
        public bool IsAuthenticated => true;
    }
}
