namespace AppointmentBooking.Api.Tests;

// Every API database test shares one SQL Server container, started once for the whole collection.
// Tests in the collection run one after another, because they reset the same database.
[CollectionDefinition("API database")]
public sealed class ApiDatabaseCollection : ICollectionFixture<SqlServerFixture>
{
}
