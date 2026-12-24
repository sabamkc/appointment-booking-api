# Appointment Booking API

A small API for a salon. Customers see free times, book one, and cancel. Staff set the opening hours in
configuration, and can clear a customer's name and phone number. There is no screen: the API is tested
with automated tests and with the `src/AppointmentBooking.Api/AppointmentBooking.Api.http` file.

## What is in the repo

| Folder | What it holds |
|---|---|
| `src/AppointmentBooking.Domain` | The rules: no database, no web |
| `src/AppointmentBooking.Application` | The use cases, and the interfaces they need |
| `src/AppointmentBooking.Infrastructure` | Entity Framework Core and SQL Server, with the migrations |
| `src/AppointmentBooking.Api` | The HTTP endpoints, settings and start-up |
| `tests/` | Domain, application, database and API tests |
| `tests/AppointmentBooking.TestSupport` | Starts the SQL Server container that the database tests use |
| `docs/adr/` | Decision records (ADR 0001 monolith, ADR 0002 deleting personal data) |

## Requirements

- .NET 10 SDK
- Docker, for SQL Server. The tests need it, and so does a local database.

## Run the API locally

1. Have a SQL Server 2025 database you can reach (for example the Docker container you use for development).
2. Store the secrets in user secrets. Replace each placeholder with your own value. Never put real values in this repo.

   ```bash
   dotnet user-secrets set "ConnectionStrings:Default" "<connection string to your development database>" --project src/AppointmentBooking.Api
   dotnet user-secrets set "StaffApiKey" "<a long random value>" --project src/AppointmentBooking.Api
   dotnet user-secrets set "DeletionRegister:Path" "<a file outside this repo and outside database backups>" --project src/AppointmentBooking.Api
   ```

3. Apply the migrations:

   ```bash
   dotnet ef database update --project src/AppointmentBooking.Infrastructure --startup-project src/AppointmentBooking.Api
   ```

4. Start the API from its project folder. The settings file (`appsettings.json`) is read from the folder the app starts in.

   ```bash
   cd src/AppointmentBooking.Api
   dotnet run
   ```

5. Check it: `GET /health` returns `Healthy` when the API and the database work.

## Run the tests

Start Docker first. The database tests start their own SQL Server container, with a password made up for
each run, and remove the container when the run ends. No secrets are needed.

```bash
dotnet test AppointmentBooking.slnx
```

## Settings

These live in `src/AppointmentBooking.Api/appsettings.json`.

- `SalonTimeZone`: the salon's time zone. Times are stored in this zone.
- `SalonHours`: opening hours for each weekday. A day that is not listed is closed. A wrong setting stops the app at start.
- `RateLimits`: how many customer sign-ups (`CustomerSignUpPerHour`) and booking requests (`BookingRequestsPerMinute`) one IP address may make. A zero or negative value stops the app at start.
- `Serilog`: the log levels. Logs go to the console.

## Endpoints

| Method and path | Who | What it does |
|---|---|---|
| `GET /services` | anyone | Lists the services |
| `GET /services/{id}/slots?date=2027-04-05` | anyone | Lists the free start times on that day |
| `POST /customers` | anyone | Registers a customer with a name and a phone number. Returns the id. Rate limited. |
| `GET /customers/{id}` | staff (`X-Staff-Key` header) | Shows a customer's details |
| `DELETE /customers/{id}/personal-data` | staff (`X-Staff-Key` header) | Clears the name and phone number. Keeps the booking history. Returns 409 while the customer has upcoming bookings. |
| `POST /bookings` | anyone with a customer id | Books a slot. An optional `Idempotency-Key` header makes a repeated request return the same booking. Rate limited. |
| `POST /bookings/{id}/cancel` | the customer who owns the booking | Cancels the booking, until 2 hours before the start |
| `GET /health` | anyone | Checks the API and the database |

There is no customer login yet. Whoever knows a customer id can book or cancel for that customer.
Staff login is also still the shared key. Both are open items before real customers use the API.

## Personal data and logs

- The logs hold ids only, such as `CustomerId`. They never hold a name or a phone number. A test checks this for a deletion.
- The deletion register (a file named by `DeletionRegister:Path`) holds customer ids and times only.
- Rate limits are counted in memory, per IP address, and IP addresses are not logged.

## Continuous integration

`.github/workflows/ci.yml` runs on every pull request and on every push to `main`. It restores the packages,
checks them for known vulnerabilities, builds in Release with warnings as errors, and runs all the tests.
The job is named `verify`.
