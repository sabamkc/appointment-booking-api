using Testcontainers.MsSql;
using Xunit;

namespace AppointmentBooking.TestSupport;

// Starts one throwaway SQL Server container for a test project, and removes it when the tests finish.
// Docker must be running. The password is made up for each run and is never written to a file.
public sealed class SqlServerFixture : IAsyncLifetime
{
    // The only databases the tests may reset. Any other name is refused.
    private static readonly string[] AllowedDatabases = ["AppointmentBooking_Test", "AppointmentBooking_ApiTest"];

    private readonly string _password = $"Aa1!{Guid.NewGuid():N}";
    private MsSqlContainer? _container;

    public async Task InitializeAsync()
    {
        _container = new MsSqlBuilder("mcr.microsoft.com/mssql/server:2025-latest")
            .WithPassword(_password)
            // Two test projects can run at the same time, each with its own container.
            // Limiting SQL Server's memory lets both fit inside Docker Desktop.
            .WithEnvironment("MSSQL_MEMORY_LIMIT_MB", "2048")
            .Build();

        await _container.StartAsync();
    }

    // A connection string for one of the test databases on this container.
    public string ConnectionString(string database)
    {
        if (_container is null)
        {
            throw new InvalidOperationException("The SQL Server container is not running. xUnit starts it before the tests.");
        }

        if (!AllowedDatabases.Contains(database))
        {
            throw new ArgumentException(
                $"Tests may only reset these databases: {string.Join(", ", AllowedDatabases)}.", nameof(database));
        }

        var port = _container.GetMappedPublicPort(1433);
        return $"Server={_container.Hostname},{port};Database={database};User Id=sa;Password={_password};TrustServerCertificate=True";
    }

    public async Task DisposeAsync()
    {
        if (_container is not null)
        {
            await _container.DisposeAsync();
        }
    }
}
