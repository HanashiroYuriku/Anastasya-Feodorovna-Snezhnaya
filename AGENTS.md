# AGENTS.md

Anastasya is a modular monolith template built with Domain-Driven Design on .NET 10, ASP.NET Core, EF Core and PostgreSQL. The Identity module is finished and is the pattern for every new module. See [README.md](README.md) for the full description.

## Starting a New Project

There is no `dotnet new` template yet, so a new project starts as a copy.

1. Copy the repository without `.git`, then run `git init`.
2. Replace `Anastasya` in file names, folder names and file contents, including `Anastasya.sln`.
3. Replace the lowercase `anastasya` in `docker-compose.yml` and in `appsettings.json` and `appsettings.Development.json` under `src/Host/Anastasya.Api/`.
4. Run `dotnet build` and `dotnet test` before adding anything.
5. Keep the Identity module. Add your own modules next to it.

## Commands

Run these from the root of the repository. `dotnet test` needs Docker running.

| Command | Purpose |
| --- | --- |
| `dotnet tool restore` | Install `dotnet-ef` in the pinned version |
| `docker compose up -d --wait` | Start PostgreSQL on `localhost:5433` |
| `dotnet run --project src/Host/Anastasya.Api` | Start the API on `http://localhost:5080` |
| `dotnet build` | Build and analyze; any warning fails |
| `dotnet test` | Run all tests |
| `dotnet test --project tests/Anastasya.Architecture.Tests` | Run one test project |
| `dotnet format` | Format the code |

Migrations of the Identity module:

```bash
# Add one after changing an entity or its mapping
dotnet ef migrations add <Name> --project src/Modules/Identity/Anastasya.Modules.Identity.Infrastructure --startup-project src/Host/Anastasya.Api --context IdentityDbContext -o Persistence/Migrations

# Apply them
dotnet ef database update --project src/Modules/Identity/Anastasya.Modules.Identity.Infrastructure --startup-project src/Host/Anastasya.Api --context IdentityDbContext
```

## Project Structure

- `src/Host/Anastasya.Api/`: startup, middleware, CORS, API docs. No business code.
- `src/Shared/`: technical building blocks only (`Result`, `AggregateRoot`, behaviors, `ModuleDbContext`). Code of one business area belongs in a module.
- `src/Modules/<Name>/`: one business area in four projects: `Domain`, `Application`, `Infrastructure`, `Contracts`.
- `tests/`: architecture, shared, domain and integration tests.

## Architecture

- References go `Infrastructure` → `Application` → `Domain`. `Domain` and `Contracts` use no library at all. `Application` uses no EF Core and no ASP.NET Core.
- A module may reference only the `Contracts` project of another module. Never join tables across modules; each module has its own DbContext and schema.
- `tests/Anastasya.Architecture.Tests` checks these rules for every project under `src/`. When it fails, move the code instead of changing the test.
- A request goes: endpoint (`Infrastructure/Endpoints/AuthEndpoints.cs`) → mediator behaviors (`Anastasya.Shared.Application/Behaviors/`) → handler (`Application/Auth/Login.cs`) → aggregate (`Domain/Users/User.cs`) → `Result` → HTTP response.

## Conventions

- Business rules live in the aggregate, not in handlers, validators or endpoints. Validators only make input errors friendlier.
- One use case is one file with the command or query, its validator and its handler. Copy from `Application/Users/UpdateProfile.cs` in the Identity module.
- Expected failures return `Result` or `Result<T>` with an `Error`; see `Domain/Users/UserErrors.cs`. Exceptions are for bugs and infrastructure failures.
- Entities have private setters and change only through their methods. Value objects are sealed records created through a method that returns a `Result`; see `Domain/Users/Email.cs`.
- Never set audit fields by hand; `AuditInterceptor` does it. Soft delete comes from `ISoftDeletable`, and `ExecuteDelete` and `ExecuteUpdate` bypass it.
- Load a user you will change with a `ForUpdate` method of `IUserRepository`. It locks the row until `SaveChangesAsync`.
- Package versions live only in `Directory.Packages.props`; a `.csproj` names the package without a version.
- Commits: small, English, Conventional Commits (`feat:`, `fix:`, `docs:`). No `Co-Authored-By` line and no AI attribution.

## Common Tasks

### Add a use case

1. Put the rule in the aggregate under `Domain/`, with a test in the module's `Domain.Tests` project.
2. Add one file under `Application/<Area>/` with the command or query, validator and handler.
3. Map the route in a class under `Infrastructure/Endpoints/`.
4. Add a migration when an entity or its mapping changed. `HostTests` fails if you forget.
5. Add an integration test in `tests/Anastasya.Modules.Identity.IntegrationTests/`, and update the API table in `README.md`.

### Add a module

1. Create `src/Modules/<Name>/` with the four projects, using the same references as Identity.
2. Add a `<Name>Module` class with `Add<Name>Module` and `Map<Name>Module`, like `IdentityModule.cs`.
3. Reference its `Infrastructure` project from `Anastasya.Api` and call both methods in `Program.cs`.
4. Add the projects to `Anastasya.sln`, create the first migration, and run `dotnet test`.

## Boundaries

- Do not edit files under `Persistence/Migrations/` that are already committed; add a new migration.
- Do not silence warnings or change `Directory.Build.props` to make the build pass.
- Never commit `.env` or real secrets. `appsettings.Development.json` holds local values only.
- Ask before adding a package, changing a rule under "Identity Rules" in the README, or letting modules depend on each other in a new way.

## Before You Finish

```bash
dotnet format
dotnet build
dotnet test
```
