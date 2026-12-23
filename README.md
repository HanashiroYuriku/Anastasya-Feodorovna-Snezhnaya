# Anastasya Feodorovna Snezhnaya

A .NET 10 template for a modular monolith built with Domain-Driven Design. Code uses the short name `Anastasya`.

> Status: skeleton. The Identity module (users and authentication) has no features yet.

## Structure

```text
src/
  Host/Anastasya.Api              startup, middleware, module registration
  Shared/Anastasya.Shared.*       building blocks used by every module
  Modules/<Name>/
    Anastasya.Modules.<Name>.Domain          entities and business rules, no libraries
    Anastasya.Modules.<Name>.Application     use cases
    Anastasya.Modules.<Name>.Infrastructure  database, external services, endpoints
    Anastasya.Modules.<Name>.Contracts       the only project other modules may reference
tests/
  Anastasya.Architecture.Tests    checks the reference rules for every project in src/
```

Dependency direction: `Api -> Infrastructure -> Application -> Domain -> Shared.Domain`.

## Getting started

Requires the .NET 10 SDK and Docker.

```bash
docker compose up -d                          # PostgreSQL on localhost:5432 (not used by the API yet)
dotnet run --project src/Host/Anastasya.Api   # http://localhost:5080/health
dotnet test
```

Override the database defaults with a `.env` file: `POSTGRES_DB`, `POSTGRES_USER`, `POSTGRES_PASSWORD`, `POSTGRES_PORT`.
