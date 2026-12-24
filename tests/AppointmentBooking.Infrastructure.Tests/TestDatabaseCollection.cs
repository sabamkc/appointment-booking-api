namespace AppointmentBooking.Infrastructure.Tests;

// Every database test in this project shares one SQL Server container, started once for the whole collection.
// Tests in the collection run one after another, because they reset the same database.
[CollectionDefinition("Test database")]
public sealed class TestDatabaseCollection : ICollectionFixture<SqlServerFixture>
{
}
