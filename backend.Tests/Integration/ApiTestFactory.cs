using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Npgsql;

namespace backend.Tests.Integration;

// Starts the real API in memory, pointed at the TEST database.
// The connection string comes from the TEST_DB_CONNECTION environment variable.
public class ApiTestFactory : WebApplicationFactory<Program>
{
    public const string ConnectionEnvironmentVariable = "TEST_DB_CONNECTION";

    public string ConnectionString { get; } = ReadConnectionString();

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
