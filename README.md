# RAS – Remote Access System

[![CI](https://github.com/amraze/salto-cloudworks-test-case/actions/workflows/ci.yml/badge.svg?branch=master)](https://github.com/amraze/salto-cloudworks-test-case/actions/workflows/ci.yml)

A back-end for remotely opening doors and viewing access history, built with scalability and production readiness in mind.

## Run

### With Docker
Requires Docker with Compose v2: [Docker Desktop](https://www.docker.com/products/docker-desktop/) on Windows/macOS, or Docker Engine with the Compose plugin on Linux.

From the repo root:

```bash
docker compose -f deploy/docker-compose.yml up --build
```

- **API reference (Scalar):** http://localhost:8080/scalar
- **Health:** http://localhost:8080/health/live and http://localhost:8080/health/ready (database reachable)

Notes:
- The API runs in `Development` just so Scalar and the OpenAPI document are accessible.
- A one-shot `migrate` service applies the EF Core migrations (an EF migrations bundle) before the API starts; running `up` again only applies migrations that haven't run yet.
- PostgreSQL is reachable only from the API container (simulating real life env + not to get clashing with local databases).
- The database credentials are for local development only (normally we use key vault to inject in runtime creds).
- *(Optional)* To change the API port, credentials or environment, copy [deploy/.env.example](deploy/.env.example) to `deploy/.env` (git-ignored) and change the values.

### Demo data
The Docker setup seeds a demo tenant ("Salto Demo Office"). All demo users share the password `Demo123!` (local only).

| User | Role | Can open |
|---|---|---|
| admin@salto-demo.com | Admin | no doors (least privilege) |
| manager@salto-demo.com | Employee, Management | Main entrance, Storage room, Server room (offline lock) |
| employee@salto-demo.com | Employee, Staff | Main entrance |
| former@salto-demo.com | Employee, Staff, **deactivated** | none |

### Build & test locally
Requires the .NET SDK pinned in [global.json](global.json). Tests run on Microsoft.Testing.Platform (opted in via `global.json`). The integration tests also need Docker running: they start a throwaway PostgreSQL container (Testcontainers).

```bash
dotnet restore Ras.slnx
dotnet format Ras.slnx --verify-no-changes --no-restore
dotnet build Ras.slnx -c Release --no-restore
dotnet test Ras.slnx -c Release --no-build
```

Line endings: [.editorconfig](.editorconfig) requires LF, and [.gitattributes](.gitattributes) makes git check files out with LF even when `core.autocrlf=true`.

### CI
[.github/workflows/ci.yml](.github/workflows/ci.yml) runs on every push and pull request to `master`:
- **build:** restore, format check, Release build (warnings as errors, code style enforced) and tests.
- **docker:** once `build` passes, builds [deploy/Dockerfile](deploy/Dockerfile) to check the API image and the `migrate` image (EF migrations bundle) still build (nothing is pushed).

A new push to the same branch or pull request cancels the run already in progress for it. Each job times out after 15 minutes.

## Analysis

- **Context diagram:** initial understanding of the problem: [docs/context-diagram.jpg](docs/context-diagram.jpg)
- **Backlog:** epics and user stories with acceptance criteria on the [project board](https://github.com/users/amraze/projects/5/views/1)

## Design

### Architecture & decisions
The main architecture choices and the reasons behind them (monolith vs microservices, multi-tenancy, roles, authentication, error handling, concurrency, testing, delivery) are described in [docs/architecture.md](docs/architecture.md)

### Database
Multi-tenant schema with role-based door access and an append-only event history, ready for time-based partitioning.
Diagram: [docs/db-schema-diagram.md](docs/db-schema-diagram.md)

### Project structure
Clean Architecture, with vertical slices in the Application layer and ports & adapters for external dependencies (e.g. the lock).

| Project | Responsibility |
|---|---|
| `Ras.Domain` | Entities and business rules |
| `Ras.Application` | Use cases, grouped by feature |
| `Ras.Infrastructure` | EF Core, ASP.NET Core Identity, simulated lock |
| `Ras.Api` | Minimal API host |
| `Ras.UnitTests` | Domain rules and tricky logic |
| `Ras.IntegrationTests` | API tests against a real PostgreSQL |

See [docs/project-structure.md](docs/project-structure.md) for the full folder structure.
