# Architecture & Project Decisions

## Overview
- RAS is a .NET 10 API that uses PostgreSQL. 

- Users log in with email and password and get a bearer token (ASP.NET Core Identity), and can remotely open the doors their roles allow.
- Admins manage doors, roles and users, and audit the event history. 
- Web and mobile clients consume the same REST API.
## Architecture
| Decision | Why |
|---|---|
| **Modular monolith, not microservices** | One bounded context and a small feature set. The layers' boundaries should allow splitting into services later if it's justified. |
| **Clean Architecture** (Domain ← Application ← Infrastructure / Api) | Business rules stay independent of frameworks and the database, and are easy to unit test. |
| **Vertical slices in Application** | VSA : it helps each feature stand out alone. Each use case keeps its command, handler and validator together, so features are easy to find and change, but also for code maintainability. |
| **Ports & adapters** design | `ILockGateway` hides the lock hardware. A `SimulatedLockGateway` is used today; a real integration only needs a new adapter. One attempt per open with a timeout (an unanswered lock → 503 `Lock.Unreachable`), never an automatic retry: the first command may have opened the door and only the answer was lost. |
| **.NET 10** | Current LTS release: long-term support for a production service. |

## Domain & data
- **Multi-tenant**: every tenant-owned row has a `tenant_id`, and every query is scoped to the caller's tenant.
- **Two kinds of roles**: a fixed *system role* (Admin / Employee) controls what a user can do in the system; *app roles*, defined per company, control which doors a user can open (RBAC). `user_app_roles` is used to define the role of the user, while  `app_role_doors` defines which doors a role can open.
- **Explicit access**: admins get no implicit door access. If they want to get a role they should add it themselves (admins manage systems.)
- **Events are append-only**, with three outcomes: `granted`, `denied` (no permission) and `failed` (allowed, but had an external issue, maybe battery issues, physical issues.). 
- **PostgreSQL**: designed to partition `events` by month on `occurred_at`; `timestamptz` everywhere (instead of partitioning by tenant, imagine having 1000 tenants, that's 1000 partitions.)
- **EF Core** for data access and migrations; read-only queries use `AsNoTracking` and projections.
- **Repositories**: one specific repository per aggregate plus a unit of work, defined in the Domain, next to their aggregate, with domain types only, so Application has no dependency on EF Core or PostgreSQL. No generic repository and no `IQueryable` leaking out of Infrastructure.
  Queries go through a read-only repository (e.g. `IDoorReadOnlyRepository`, `AsNoTracking`, nothing can be saved through it); the write repository extends it (`IDoorRepository : IDoorReadOnlyRepository`) and both are registered against `DoorRepository`.
  The event history is read through `IAccessEventReadOnlyRepository.GetEventHistoryPageAsync`: one `AsNoTracking` query that joins events to users and doors (deleted doors included) and projects in SQL into `AccessEventDetails`, a Domain record (the event plus its door's and user's names), so the repository keeps returning Domain types; the handler maps it to `EventHistoryDto`.
  The users list works the same way: `IUserReadOnlyRepository.GetPageAsync` joins users to their credentials for the email and projects into `UserDetails`, which the handler maps to `UserDto`. It is keyset-paged like the event history, on `(last_name, first_name, id)`; its cursor holds JSON, since a name can contain any separator.
  Users are listed through a reader too: the email lives in the credentials table.
- **Migrations** are not applied by the API: locally with `dotnet ef database update`, in Docker by a one-shot `migrate` service running an EF migration bundle before the API starts, and in production as a CD step. This avoids several instances migrating at once.
- **Partitioning**: `events` is range-partitioned by month through a migration extension (foreign keys kept, UTC boundaries, idempotent `CREATE TABLE IF NOT EXISTS`), with a DEFAULT partition as a safety net. A background worker keeps upcoming months created ahead of time.
- **UUIDs** as identifiers: not guessable, safe to generate across instances. Version 7 (time-ordered), so new rows go at the end of the index instead of being scattered across it.
- **Tenant isolation in errors**: a door or role from another tenant is reported as `NotFound`, never `Forbidden`, so its existence is never confirmed.
- **Access rule** in one place, `Door.CanBeOpenedBy(user, roles)` (the door owns it: it reads the user and roles but changes nothing on them), checked in this order: user is active → door is in the user's tenant → door can be opened (not deleted, lock installed) → one of the user's app roles grants the door. Only a missing permission (`AccessNotGranted`) is recorded as a `denied` event; a lock that doesn't respond is recorded as `failed`. Inactive users, unknown or deleted doors and doors without a lock are rejected without an event, since they aren't real attempts on an openable door. Once the lock has been called, the `granted` or `failed` event is saved even if the client has gone away, so an opened door is never missing from the history.
- **Soft-deleted doors** can't be updated, attached to a role or opened; their event history is kept. A query filter hides them everywhere, so updating or deleting a deleted door returns 404.
- **Door names and locks**: a name is unique among the tenant's live doors (a deleted door frees its name; 409 `Door.NameTaken` otherwise); a lock is installed on at most one door across all tenants, deleted doors included (409 `Door.LockInUse`). Door management is admin only.
- **One update per door (Open/Closed)**: a door's editable fields (name, lock) change through one `PUT /doors/{id}`, one `UpdateDoorCommand` and one `Door.Update`, instead of an endpoint, command, handler and domain method per field. The rest of the slice (route, repository, `GetByIdAsync` + one save) is closed for modification: a new field extends the request, the validator and `Door.Update`, with no new endpoint or repository method. A null `lockId` keeps the current lock (a lock is never removed), and a door's own name and lock don't count as taken, so a client can send the door back unchanged.
- **Time is passed in**: the domain never reads the clock (`DateTime.Now`); timestamps are parameters, so rules are deterministic in tests.

## Security
- **ASP.NET Core Identity for credentials**: password hashing, lockout (5 attempts, 5 min) and a security stamp. Two tables, 1:1 by id: `users` (who the person is) and `user_credentials` (how they log in).
- **Identity bearer tokens**: access 15 min, refresh 7 days, opaque and encrypted with Data Protection; the keys are stored in PostgreSQL so every instance shares them.
- **The token's claims in one place** (`Infrastructure/Identity`): `RasClaimsPrincipalFactory` writes `tenant_id` and `system_role` into the token and `ClaimsIdentityProvider` reads them back as the `IIdentityProvider` port, both built around `RasClaims`. It is an adapter like the others (the incoming request is part of the outside world) and Infrastructure already references ASP.NET Core, so it adds no dependency. Another host, such as a background worker, registers its own `IIdentityProvider`.
- **Login checks the password first, then the status**: the same 401 for an unknown email, a wrong password or a locked account; 403 only for a deactivated user with the right password.
- **Refresh tokens are stateless**: revocation is per user via the security stamp (deactivation, password change); there is no per-token rotation, which would need a token store.
- **Secure by default**: a fallback policy requires an authenticated user on every endpoint; only login, refresh, the OpenAPI document and Scalar opt out with `AllowAnonymous`.
- **Authorization is checked per use case**: system role for management and history, app roles for doors. A request that needs a system role implements `IRequiresSystemRole`; a pipeline behavior returns 403 before the handler runs, and before validation, so an unauthorized caller learns nothing from validation messages.

## Web & mobile clients
Both clients consume the same REST API, so there is one back-end to build, test and secure.
- **Bearer tokens** instead of cookies or server sessions: they work the same in a browser and a native app.
- **API versioning** (`/api/v1/...`): mobile users don't always update their app, so older versions must keep working while the API evolves. The prefix is one route group in `UseApi`; feature groups (`/identity`, `/doors`) are mapped under it.
- **Paginated, compact responses** (no overfetching is required here). The event history is keyset-paged: newest first on `(occurred_at, id)`, and an opaque `nextCursor` (base64url of the last item's `occurred_at` and `id`) asks for the rows strictly older, compared as a row value in SQL. Unlike an offset, new events arriving between two requests don't shift the pages, and deep pages cost the same as the first. `nextCursor` is null on the last page (the query reads one row more than the limit to know).
- **CORS** configured for the web client's origins.
- **Consistent ProblemDetails errors** and an **OpenAPI** contract, so both clients handle errors the same way and can generate typed API clients.

## Cross-cutting concerns
- **MediatR** (v14, commercial license) for command/query dispatch and pipeline behaviors.
- **FluentValidation** in a validation pipeline behavior: input is validated before reaching the handler. Invalid input is returned as a failed `Result` carrying a `ValidationError` (field → messages), never thrown, and becomes a 400 `ValidationProblem`.
- **AutoMapper** (v16, commercial license; the last MIT release, v14, has a high-severity DoS advisory) for mapping entities to response DTOs: entity → DTO only; entities are always created through domain factories.
- **Error handling**: a `Result` type for expected business outcomes (access denied, not found, validation); domain exceptions for broken domain invariants. Both map to **ProblemDetails** responses. 
  - Rule: if a user's request can cause the problem, return a failed `Result`; if only a bug can cause it, throw `DomainException` (→ 500).
  - A global exception handler turns any unhandled exception into a 500 ProblemDetails with a `traceId`: the exception message only in Development, never a stack trace. A request aborted by the client is logged at Information and gets no response. Framework 404/405 also become ProblemDetails (`UseStatusCodePages`).
  - Each `Error` has an `ErrorType` that sets the HTTP status: `Validation` → 400, `Unauthorized` → 401, `NotFound` → 404, `Conflict` → 409, `Forbidden` → 403, `Unavailable` → 503.
- **Concurrency**: handlers check first (name taken, lock in use…) for a clean 409. The safety net for races is the database: unique indexes for two requests that pass the check together, and PostgreSQL's `xmin` as concurrency token for two changes to the same row. `AppDbContext.SaveChangesAsync` translates both into a `ConflictException`, which the exception handler answers like a failed `Result`: **409** with the matching error (`Door.NameTaken`, …, or `Concurrency.Conflict`), logged at Information. Identity's own concurrency failures are left to Identity. No ETag: the window covered is within a request, not between a client's read and its write.

## Quality & delivery
- **Testing**: unit tests only for domain rules and tricky logic (event history cursor, pipeline behaviors, lock timeout, exception handler, and the few handler rules no integration test reaches); everything else is covered end to end; integration tests through the API with `WebApplicationFactory` and **Testcontainers** against a real PostgreSQL, covering EF mappings, queries and migrations. One container (`postgres:18-alpine`) serves the whole run as an xUnit assembly fixture, migrated and seeded with the demo data once; tests don't depend on each other's data.
- **Code quality**: `.editorconfig`, nullable reference types, warnings as errors, central package management.
- **Docker Compose** runs the API and database with one command. Docker: multi-stage image, non-root user; Compose waits for a healthy database.
- **API docs**: OpenAPI document, browsed with Scalar at `/scalar`; both exposed in Development only. The document declares the Bearer scheme and requires it on every endpoint except the `AllowAnonymous` ones, so Scalar sends the token only where it is needed.
- **GitHub Actions** builds, lints and tests every push and pull request, and builds the Docker image, ready for continuous delivery.

## Assumptions
##### Authentication :
- An email belongs to one company (globally unique), which keeps login simple.
- Tenants are created by seed data; tenant sign-up is out of scope.

##### Events history :
- Physical tag events are out of scope.
- Event history is visible to admins system role only; a dedicated "Auditor" system role could be added later.

##### Users :
- Emails are unique across companies, so creating a user with an email registered in another company returns 409: it tells an admin the address exists somewhere, accepted as the price of a login that needs no company.

##### Remote access :
- Employees may remotely open any door their app roles allow, without approval.