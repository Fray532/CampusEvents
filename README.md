# Campus Events Management System (CEMS)

CEMS is a server-rendered ASP.NET Core MVC/Razor application with Identity,
EF Core, SQL Server, project-owned CSS, and an xUnit test project.

## Repository layout

- `CampusEvents.slnx`: solution file
- `src/CampusEvents/`: MVC application
- `tests/CampusEvents.Tests/`: relational and authenticated HTTP tests
- `docs/Project1-Traceability.md`: requirements and acceptance record
- `docs/Production-Readiness.md`: operational readiness
- `docs/Operations-SOP.md`: deployment procedure
- `docs/Recovery-and-Incident-Response.md`: recovery and incident procedures

## Prerequisites and Development configuration

- .NET 10 SDK
- SQL Server LocalDB
- Entity Framework Core tools

From `src/CampusEvents`, initialize user secrets if necessary and configure
`ConnectionStrings:DefaultConnection` to point to an isolated Development database.

Configure the following Development user secrets:

- `SeedAccounts:Organizer:Email`
- `SeedAccounts:Organizer:Password`
- `SeedAccounts:Administrator:Email`
- `SeedAccounts:Administrator:Password`

Do not commit passwords or production connection strings.

## Database and application

From the solution root:

```powershell
dotnet ef migrations list -p src\CampusEvents -s src\CampusEvents -- --environment Development
dotnet ef database update -p src\CampusEvents -s src\CampusEvents -- --environment Development
dotnet run --project src\CampusEvents
```

## Automated tests

From the solution root:

```powershell
dotnet test .\tests\CampusEvents.Tests\CampusEvents.Tests.csproj
```

Tests use isolated SQL Server databases.

## Roles, error handling, and quality checks

Participant access follows account registration; Organizer and Administrator
privileges are assigned through protected administrative/development workflows.

Protected actions enforce server authorization and anti-forgery.
The shared Error page handles unexpected non-Development failures.

Follow the project traceability record for browser, accessibility, security,
concurrency, and performance checks.

## Release and deployment

```powershell
dotnet publish .\src\CampusEvents\CampusEvents.csproj -c Release -o .\artifacts\CampusEvents-Release
```

Record the source commit, artifact checksum, test results and required host
settings in the project traceability record.

Lesson 10 covers the approved host, schema migration, deployment and live
verification.

## Operational documentation

- [Traceability](docs/Project1-Traceability.md)
- [Production Readiness](docs/Production-Readiness.md)
- [Operations SOP](docs/Operations-SOP.md)
- [Recovery and Incident Response](docs/Recovery-and-Incident-Response.md)