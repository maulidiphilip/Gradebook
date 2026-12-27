using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using SchoolResults.Data;

namespace SchoolResults.Tests;

// Starts the real app in memory, with its own temporary database.
public class TestApp : WebApplicationFactory<Program>
{
    public const string AdminEmail = "admin@test.local";
    public const string Password = "Test-Password-123";

    private readonly string _database = "test_" + Guid.NewGuid().ToString("N");
    private string? _connection;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // The server to use, without a database name
        var server = Environment.GetEnvironmentVariable("TEST_DB")
            ?? throw new InvalidOperationException("Set the TEST_DB environment variable. See README.md.");

        _connection = $"{server};Database={_database}";

        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:School", _connection);
        builder.UseSetting("Admin:Email", AdminEmail);
        builder.UseSetting("Admin:Password", Password);
        builder.UseSetting("School:Year", "2026/27");
        builder.UseSetting("School:Term", "1");
        builder.UseSetting("RateLimit:SignInPerMinute", "1000"); // tests sign in often
    }

    // Delete the temporary database afterwards
    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing); // stop the app first

        if (disposing && _connection is not null)
        {
            var options = new DbContextOptionsBuilder<SchoolContext>().UseNpgsql(_connection).Options;
            using var db = new SchoolContext(options);
            db.Database.EnsureDeleted();
        }
    }
}
