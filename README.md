# Anastasya Feodorovna Snezhnaya

Anastasya is a .NET 10 backend template for a modular monolith built with Domain-Driven Design. It comes with one finished module, Identity (accounts, sessions and user administration), as the pattern for your own modules. The code uses the short name `Anastasya`.

> **Status:** registration, login, sessions, profile and user administration work end to end on PostgreSQL. Not included yet: email verification, password reset, and communication between modules, see [Known Limitations](#known-limitations).
>
> **Using an AI agent?** This project includes an [AGENTS.md](AGENTS.md). Many agents read it by themselves. If yours does not, ask it: "Read AGENTS.md, then help me use this template."

## Technical Specifications

* **Language:** [C#](https://learn.microsoft.com/en-us/dotnet/csharp/) on .NET 10
* **Web Framework:** [ASP.NET Core](https://learn.microsoft.com/en-us/aspnet/core/) minimal APIs
* **Database:** [PostgreSQL](https://www.postgresql.org/) 17
* **ORM:** [Entity Framework Core](https://learn.microsoft.com/en-us/ef/core/) 10 with Npgsql, one schema per module
* **Architecture & Pattern:** modular monolith, Domain-Driven Design, CQRS with Cortex.Mediator
* **Validation:** [FluentValidation](https://docs.fluentvalidation.net/en/latest/)
* **Security & Auth:** JWT bearer access tokens and rotating refresh tokens
* **API Docs:** OpenAPI with [Scalar](https://scalar.com/)
* **Testing:** xUnit v3, Testcontainers

## Features

1. **Module boundaries:** a module sees only what another module publishes in its `Contracts` project, and tests fail when a project references something it should not.
2. **Domain model:** entities, aggregates and value objects keep their own rules, so other code cannot put them into an invalid state.
3. **CQRS:** every use case is one file with its command or query, validator and handler.
4. **Validation and logging:** behaviors around the mediator check the input and log the outcome of every command and query.
5. **Error handling:** expected failures are a `Result` with an `Error`, which becomes an RFC 7807 response.
6. **Sessions:** short-lived access tokens, one refresh token per device in an `HttpOnly` cookie, and all sessions end when a refresh token is reused.
7. **Protection against password guessing:** five failed logins lock the account for a while, and password endpoints have a limit per client address.
8. **User administration:** admins list users, change roles and delete accounts. The first admin is created at startup from the settings.
9. **Audit fields and soft delete:** the time and user of every change are saved automatically, and soft delete is one interface away.
10. **Pagination:** one request and response type for every list.
11. **Automated testing:** domain, architecture and integration tests, the last against a real PostgreSQL in Docker.

## Architecture

The application is deployed as one program, but its code is split into **modules** that each own one business area. Two ideas shape it:

- **Modular monolith:** modules cannot reach into each other's code or data. They only see what another module publishes in its `Contracts` project.
- **Domain-Driven Design:** business rules live in the domain classes themselves, so an object cannot be put into an invalid state from outside.

### Dependency Direction

An arrow means "references". `Domain` sits at the bottom and knows nothing about databases or HTTP.

```mermaid
flowchart TD
    Api[Anastasya.Api]

    subgraph Identity[Identity module]
        II[Infrastructure] --> IA[Application]
        IA --> ID[Domain]
        IA --> IC[Contracts]
    end

    subgraph Shared
        SI[Shared.Infrastructure] --> SA[Shared.Application]
        SA --> SD[Shared.Domain]
    end

    Other[Another module]

    Api --> II
    Api --> SI
    II --> SI
    IA --> SA
    ID --> SD
    Other -. only allowed way in .-> IC
```

### Layers of a Module

| Project | Responsibility | Must not contain |
| --- | --- | --- |
| `Domain` | Entities, value objects, business rules | Any library, database or HTTP code |
| `Application` | Use cases: load an aggregate, call its methods, save it | Business rules, EF Core, HTTP |
| `Infrastructure` | DbContext, external services, endpoints, module registration | Business rules |
| `Contracts` | Types other modules may use | References to any other project or library |

`Shared` has the same layers, but holds only technical building blocks. Code that belongs to one business area goes in a module.

### Request Flow

`POST /api/v1/auth/login`, from the outside in:

1. The **endpoint** (`Infrastructure/Endpoints`) turns the JSON body into a `LoginCommand` and sends it to the mediator.
2. The **behaviors** (`Shared.Application`) log the outcome and check the input. Invalid input stops here with a message per field.
3. The **handler** (`Application/Auth/Login.cs`) loads the `User`, calls `user.Login(...)`, and saves.
4. The **aggregate** (`Domain/Users/User.cs`) decides: wrong password, locked, or success.
5. The endpoint turns the `Result` into an HTTP response.

## Project Structure

```text
Anastasya-Feodorovna-Snezhnaya/
├── Anastasya.sln
├── Directory.Build.props                  # build settings for every project (warnings are errors)
├── Directory.Packages.props               # every NuGet version in one place
├── docker-compose.yml                     # local PostgreSQL
├── global.json                            # SDK version and test runner
├── AGENTS.md                              # guide for AI agents (CLAUDE.md points to it)
├── .config/dotnet-tools.json              # dotnet-ef, for migrations
│
├── src/
│   ├── Host/
│   │   └── Anastasya.Api/                 # startup, middleware, CORS, API docs, module registration
│   │
│   ├── Shared/
│   │   ├── Anastasya.Shared.Domain/
│   │   │   ├── Entities/                  # Entity, AggregateRoot, ValueObject, auditing and soft delete interfaces
│   │   │   └── Results/                   # Result, Error
│   │   ├── Anastasya.Shared.Application/
│   │   │   ├── Abstractions/              # ICurrentUser
│   │   │   ├── Behaviors/                 # validation and logging around every command and query
│   │   │   └── Paging/                    # PageRequest, PagedList
│   │   └── Anastasya.Shared.Infrastructure/
│   │       ├── Http/                      # Error to HTTP response, current user from the request
│   │       └── Persistence/               # ModuleDbContext, AuditInterceptor, database registration
│   │
│   └── Modules/
│       └── Identity/                      # users and authentication
│           ├── Anastasya.Modules.Identity.Domain/
│           │   └── Users/                 # User (aggregate), RefreshToken, Email, Role
│           ├── Anastasya.Modules.Identity.Application/
│           │   ├── Abstractions/          # IUserRepository, ITokenService
│           │   ├── Admin/                 # ListUsers, ChangeRole, DeleteUser
│           │   ├── Auth/                  # Register, Login, RefreshSession, Logout
│           │   └── Users/                 # GetProfile, UpdateProfile, ChangePassword
│           ├── Anastasya.Modules.Identity.Infrastructure/
│           │   ├── Authentication/        # JWT, password hashing, admin check
│           │   ├── Endpoints/             # routes, refresh token cookie
│           │   ├── Persistence/           # DbContext, repository, table mapping, migrations
│           │   ├── RateLimiting/          # limit on password attempts per client address
│           │   ├── Seeding/               # first admin
│           │   └── IdentityModule.cs      # the module's entry point
│           └── Anastasya.Modules.Identity.Contracts/       # empty until another module needs Identity
│
└── tests/
    ├── Anastasya.Architecture.Tests/              # project references and domain encapsulation
    ├── Anastasya.Shared.Tests/                    # building blocks
    ├── Anastasya.Modules.Identity.Domain.Tests/   # Identity business rules, no database
    └── Anastasya.Modules.Identity.IntegrationTests/  # the real API and PostgreSQL in Docker
```

The architecture tests check every project under `src/`, including new modules. A forbidden project reference, a library in `Domain` or `Contracts`, EF Core or ASP.NET Core in `Application`, or a public setter in `Domain` fails the test run.

## Getting Started

**Prerequisites:** .NET SDK 10 (pinned in `global.json`) and Docker, which runs PostgreSQL and the integration tests.

```bash
git clone https://github.com/HanashiroYuriku/Anastasya-Feodorovna-Snezhnaya.git
cd Anastasya-Feodorovna-Snezhnaya
dotnet tool restore
docker compose up -d --wait                   # PostgreSQL on localhost:5433
dotnet ef database update --project src/Modules/Identity/Anastasya.Modules.Identity.Infrastructure --startup-project src/Host/Anastasya.Api --context IdentityDbContext
dotnet run --project src/Host/Anastasya.Api
```

The API runs at `http://localhost:5080`. In development, interactive docs are at `http://localhost:5080/scalar`. The health of the API and database is at `http://localhost:5080/health`.

Registering only creates normal users. To get an admin, see [First Admin Account](#first-admin-account).

## Use as a Template

There is no `dotnet new` template yet, so a new project starts as a copy:

1. Copy the repository into a new folder without its `.git` folder, then run `git init`.
2. Replace `Anastasya` with your project name in file names, folder names and file contents, including `Anastasya.sln`.
3. Replace the lowercase `anastasya` in `docker-compose.yml`, `appsettings.json` and `appsettings.Development.json`: the database, its user, and the issuer and audience of the tokens.
4. Run `dotnet build` and `dotnet test`. Both must pass before you add anything.
5. Keep the Identity module as the pattern for your own modules, see [Adding a Module](#adding-a-module).

## Configuration

| File | Purpose | What to do with it |
| --- | --- | --- |
| [appsettings.json](src/Host/Anastasya.Api/appsettings.json) | Settings for every environment | Edit the defaults; keep secrets out of it |
| [appsettings.Development.json](src/Host/Anastasya.Api/appsettings.Development.json) | Values for local use only | Works as it is with `docker-compose.yml` |
| `.env` | Optional, read by `docker-compose.yml` | Create it to change `POSTGRES_DB`, `POSTGRES_USER`, `POSTGRES_PASSWORD` or `POSTGRES_PORT`, then change `ConnectionStrings:Database` to match |

| Setting | Required | Meaning |
| --- | --- | --- |
| `ConnectionStrings:Database` | yes | PostgreSQL connection |
| `Identity:Jwt:SigningKey` | yes | At least 32 characters. The API does not start without it |
| `Identity:Jwt:AccessTokenLifetime`, `RefreshTokenLifetime` | no | Default 15 minutes and 7 days |
| `Identity:RateLimit:PermitLimit`, `Window` | no | Default 10 requests per minute |
| `Identity:AdminSeed:Email`, `Password`, `FullName` | for the first admin | See below |
| `Cors:AllowedOrigins` | for browser frontends | Allowed frontend addresses |

In production, set the secrets as environment variables, with `__` between the levels, for example `Identity__Jwt__SigningKey`.

### First Admin Account

To get the first admin, set an email and password and start the API once the migrations are applied:

```bash
Identity__AdminSeed__Email=admin@example.com Identity__AdminSeed__Password=<password> dotnet run --project src/Host/Anastasya.Api
```

In PowerShell, set them first with `$env:Identity__AdminSeed__Email = "admin@example.com"` and `$env:Identity__AdminSeed__Password = "<password>"`.

Nothing happens if an admin already exists. If the email belongs to a normal user, that user is not promoted and a warning is logged. An invalid email or password stops the startup.

### Behind a Reverse Proxy

The rate limit uses the client address. Behind a proxy such as nginx, every request seems to come from the proxy, so all users would share one limit. Set `ASPNETCORE_FORWARDEDHEADERS_ENABLED=true` to use the address the proxy passes on. Do this only if the API cannot be reached without going through the proxy, because otherwise clients can fake their address.

The counters are kept in memory, so each running instance of the API counts separately.

## API

| Method | Path | Access | Purpose |
| --- | --- | --- | --- |
| POST | `/api/v1/auth/register` | public | Create an account |
| POST | `/api/v1/auth/login` | public | Returns `accessToken`, sets the refresh token cookie |
| POST | `/api/v1/auth/refresh` | cookie | New access token, replaces the cookie |
| POST | `/api/v1/auth/logout` | cookie | Ends this session |
| GET | `/api/v1/users/me` | logged in | Own profile |
| PUT | `/api/v1/users/me` | logged in | Change `fullName` |
| PUT | `/api/v1/users/me/password` | logged in | Change the password |
| GET | `/api/v1/users?page=1&pageSize=20` | admin | List users, newest first, at most 100 per page |
| PUT | `/api/v1/users/{id}/role` | admin | Set `role` to `User` or `Admin` |
| DELETE | `/api/v1/users/{id}` | admin | Delete a user |
| GET | `/health` | public | Includes the database |

In development, interactive docs are at `http://localhost:5080/scalar` and the OpenAPI file is at `/openapi/v1.json`. Neither is served in production.

Send the access token as `Authorization: Bearer <token>`. Notes for frontends:

- The refresh token is an `HttpOnly`, `Secure`, `SameSite=Strict` cookie, so requests need `credentials: "include"` and the frontend has to be on the same site as the API (`app.example.com` with `api.example.com`, or any `localhost` port).
- Never send two refresh requests at once. The second one reuses the token and logs the user out everywhere, so share one pending refresh between requests and browser tabs.
- An access token stays valid until it expires (15 minutes), even after logout. Admin endpoints are the exception: they check the role in the database, so removing an admin takes effect immediately.
- Register, login and password change share a limit of 10 requests per minute per client address. Beyond that the API answers `429` with a `Retry-After` header.

## Identity Rules

- Five failed logins in a row lock the account for 15 minutes.
- A user can be logged in on several devices, each with its own refresh token. Only token hashes are stored.
- A refresh token works once. Reusing one ends every session of that user.
- Changing the password ends every session.
- New users get the `User` role; only an admin can make someone else `Admin`.
- The last admin cannot be demoted or deleted, not even when two admins step down at the same moment.
- Deleting a user is a soft delete. Their sessions end and their email can be registered again.

## Development

| Command | Purpose |
| --- | --- |
| `dotnet build` | Build and run static analysis; any warning fails |
| `dotnet test` | Run all tests; the integration tests start their own database in Docker |
| `dotnet test --project tests/Anastasya.Architecture.Tests` | Run one test project |
| `dotnet format` | Format the code |
| `dotnet ef migrations add <Name> --project src/Modules/Identity/Anastasya.Modules.Identity.Infrastructure --startup-project src/Host/Anastasya.Api --context IdentityDbContext -o Persistence/Migrations` | Add a migration after changing an entity or its mapping. A test fails if you forget |
| `dotnet ef database update --project src/Modules/Identity/Anastasya.Modules.Identity.Infrastructure --startup-project src/Host/Anastasya.Api --context IdentityDbContext` | Apply the migrations |

### Conventions

- **Aggregates** derive from `AggregateRoot`, which carries the audit fields. An aggregate is loaded and saved as a whole, and the entities inside it change only through its methods. For example, only `User` can create a `RefreshToken`.
- **Entities** have private setters and change only through their methods.
- **Ids** are UUID v7 by default. For another type, derive from `Entity<TId>` or `AggregateRoot<TId>`: `int` and `long` are generated by the database, other types are passed to the constructor.
- **Value objects** are sealed records deriving from `ValueObject`, created through a method that returns a `Result`.
- **Expected failures** return `Result` / `Error`; endpoints turn them into RFC 7807 responses with `ToProblem()`. Exceptions are for bugs and infrastructure failures.
- **Use cases** are one file each: the command or query, its validator, and its handler. They return `Result` or `Result<T>`. Validators only make input errors friendlier; the rules themselves stay in the domain.
- **Audit fields** are stamped by `AuditInterceptor` on save. Never set them by hand.
- **Soft delete** is opt-in with `ISoftDeletable`. Call `Remove` as usual; to read deleted rows, use `IgnoreQueryFilters([ModuleDbContext.SoftDeleteFilter])`. Two limits: `ExecuteDelete` and `ExecuteUpdate` bypass the interceptor, and loaded child entities that are not `ISoftDeletable` can be deleted permanently along with their parent.
- **DbContexts** derive from `ModuleDbContext`, one schema per module. Do not join across modules. Table and column names are snake_case.
- **Changing a user** starts with one of the repository's `ForUpdate` methods, which lock the row until `SaveChangesAsync`. Without the lock, parallel logins could get past the failed login limit.

### Adding a Module

1. Create `src/Modules/<Name>/` with the four projects `Anastasya.Modules.<Name>.{Domain,Application,Infrastructure,Contracts}`, using the same references as Identity.
2. Add a `<Name>Module` class in `Infrastructure` with `Add<Name>Module` and `Map<Name>Module`, like `IdentityModule`.
3. Reference that `Infrastructure` project from `Anastasya.Api` and call both methods in `Program.cs`.
4. Add the projects to `Anastasya.sln`, create the first migration (see the command above), and run `dotnet test`.

### Pre-Push Checklist

Before committing and pushing, run the verification suite locally:

```bash
# 1. Format the code according to .editorconfig
dotnet format

# 2. Compile and run static analysis (any warning fails the build)
dotnet build

# 3. Check for packages with known vulnerabilities
dotnet list package --vulnerable --include-transitive

# 4. Run all tests (integration tests need Docker running)
dotnet test
```

## Known Limitations

* Email addresses are not verified, and there is no password reset.
* Modules cannot talk to each other yet: domain events are collected but not sent, and Identity's `Contracts` project is empty.
* An access token stays valid until it expires, even after logout. Admin endpoints are the exception.
* The rate limit is counted in memory, so each running instance counts separately.
* There is no CI workflow, no Dockerfile for the API and no `dotnet new` template yet.

## License

[MIT](LICENSE)

## Credits & Acknowledgements

* **Hanashiro Yuriku | Dionisius Geovanni Caesario**
* **Claude Code** - *AI Pair Programmer*
  Assisted in building the template under the author's direction, and prepared this README and the AGENTS.md guide.
* **Yuriku & Agents** - *Personal AI team, powered by Claude*
  Tokiha (Application Maintainer): checks this README against the shared format, and its entry in the shared project list.

**Disclaimer:** *The name Anastasya Feodorovna Snezhnaya is inspired by a character from Genshin Impact. This project is open-source, purely for personal/educational purposes, and is not affiliated with, endorsed, or sponsored by HoYoverse/Cognosphere.*
