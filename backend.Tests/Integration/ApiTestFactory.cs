using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using backend.Application.Interfaces.Services;
using Microsoft.Extensions.DependencyInjection.Extensions;
using backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Npgsql;

namespace backend.Tests.Integration;

// Starts the real API in memory, pointed at the TEST database.
// The connection string comes from the TEST_DB_CONNECTION environment variable.
public class ApiTestFactory : WebApplicationFactory<Program>
{
    public const string ConnectionEnvironmentVariable = "TEST_DB_CONNECTION";

    public string ConnectionString { get; } = ReadConnectionString();

    // Every email the app sends during the tests.
    public FakeEmailSender Emails { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // "Testing" keeps the development seeder from writing sample data.
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:DefaultConnection", ConnectionString);

        // User secrets only load in Development, so the test host needs its own JWT settings.
        // This key is for tests only; it is not your real key.
        builder.UseSetting("Jwt:Issuer", "SoccerClub");
        builder.UseSetting("Jwt:Audience", "SoccerClub.Client");
        builder.UseSetting("Jwt:Key", "integration-tests-only-key-do-not-use-in-production-0123456789");
        builder.UseSetting("Jwt:ExpiresMinutes", "15");

        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IEmailSender>();
            services.AddSingleton<IEmailSender>(Emails);
        });
    }

    // Builds the app once per factory, then brings the test database schema up to date.
    // The name check in ReadConnectionString has already run, so this only ever touches a *_tests database.
    protected override IHost CreateHost(IHostBuilder builder)
    {
        var host = base.CreateHost(builder);

        using var scope = host.Services.CreateScope();
        scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.Migrate();

        return host;
    }

    private static string ReadConnectionString()
    {
        var connection = Environment.GetEnvironmentVariable(ConnectionEnvironmentVariable);

        if (string.IsNullOrWhiteSpace(connection))
        {
            throw new InvalidOperationException(
                $"Set the {ConnectionEnvironmentVariable} environment variable to the test database connection string.");
        }

        // Safety check: refuse to run against anything that isn't a test database.
        var database = new NpgsqlConnectionStringBuilder(connection).Database ?? string.Empty;
        if (!database.EndsWith("_tests", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                $"Refusing to run tests against database '{database}'. The name must end with '_tests'.");
        }

        return connection;
    }
}
