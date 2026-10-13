# RAS – Remote Access System

A back-end for remotely opening doors and viewing access history, built with scalability and production readiness in mind.

## Analysis

- **Context diagram:** initial understanding of the problem: [docs/context-diagram.jpg](docs/context-diagram.jpg)
- **Backlog:** epics and user stories with acceptance criteria on the [project board](https://github.com/users/amraze/projects/5/views/1)

## Design

### Architecture & decisions
The main architecture choices and the reasons behind them (monolith vs microservices, multi-tenancy, roles, authentication, error handling, concurrency, testing, delivery) are described in [docs/architecture.md](docs/architecture.md)

### Database
Multi-tenant schema with role-based door access and an append-only event history, ready for time-based partitioning.
Source: [docs/db-schema-diagram.dbml](docs/db-schema-diagram.dbml)

<img src="docs/db-schema-diagram.png" alt="Database schema diagram" width="500">

### Project structure
Clean Architecture, with vertical slices in the Application layer and ports & adapters for external dependencies (e.g. the lock).

| Project | Responsibility |
|---|---|
| `Ras.Domain` | Entities and business rules |
| `Ras.Application` | Use cases, grouped by feature |
| `Ras.Infrastructure` | EF Core, JWT, simulated lock |
| `Ras.Api` | Minimal API host |
| `Ras.UnitTests` | Domain and handler tests |
| `Ras.IntegrationTests` | API tests against a real PostgreSQL |

See [docs/project-structure.md](docs/project-structure.md) for the full folder structure.