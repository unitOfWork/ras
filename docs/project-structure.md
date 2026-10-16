```text
ras/
├── src/
│   ├── Ras.Domain/                       # per aggregate: Models/ (entities, errors, Enums.cs), Repositories/, Policies/
│   │   ├── Tenants/
│   │   │   └── Models/                   # Tenant
│   │   ├── Users/
│   │   │   ├── Models/                   # User, UserAppRole, UserErrors, Enums.cs (SystemRole, UserStatus)
│   │   │   └── Repositories/             # IUserRepository (GetByCredentialsIdAsync: not tenant-scoped, login/refresh only)
│   │   ├── AppRoles/
│   │   │   ├── Models/                   # AppRole, AppRoleDoor, AppRoleErrors
│   │   │   └── Repositories/             # IAppRoleRepository
│   │   ├── Doors/
│   │   │   ├── Models/                   # Door, DoorErrors
│   │   │   ├── Policies/                 # DoorAccessPolicy
│   │   │   └── Repositories/             # IDoorRepository
│   │   ├── Events/
│   │   │   ├── Models/                   # AccessEvent, Enums.cs (EventOutcome)
│   │   │   └── Repositories/             # IAccessEventRepository
│   │   └── Common/                       # base Entity, Result, Error
│   │
│   ├── Ras.Application/                  # use cases, grouped by feature (vertical slices, AirLake layout)
│   │   ├── Features/
│   │   │   ├── Identity/
│   │   │   │   ├── Commands/
│   │   │   │   │   └── Login/            # LoginCommand, LoginHandler, LoginValidator
│   │   │   │   ├── Models/               # IdentityErrors
│   │   │   │   └── Ports/                # ICredentialsService
│   │   │   ├── Doors/
│   │   │   │   ├── Commands/
│   │   │   │   │   ├── OpenDoor/
│   │   │   │   │   ├── CreateDoor/
│   │   │   │   │   ├── UpdateDoor/
│   │   │   │   │   └── DeleteDoor/
│   │   │   │   ├── Queries/
│   │   │   │   │   └── GetMyDoors/
│   │   │   │   ├── Mappings/             # AutoMapper profiles of this feature (entity → DTO)
│   │   │   │   └── Ports/                # ports only this feature uses: ILockGateway
│   │   │   ├── AppRoles/
│   │   │   ├── Users/
│   │   │   └── Events/
│   │   │       └── Queries/
│   │   │           └── GetEventHistory/
│   │   ├── Common/                       # shared by every feature
│   │   │   ├── Ports/                    # IUnitOfWork, ICurrentUser (repositories are in the Domain)
│   │   │   └── Validation/               # ValidationBehavior (MediatR pipeline), ValidationKeys
│   │   └── Security/                     # RasClaims: custom claim names in the token
│   │
│   ├── Ras.Infrastructure/               # adapters
│   │   ├── Persistence/                  # DbContext, EF Core configurations, migrations, Partitioning (monthly partitions), Seeding (demo data), repository implementations
│   │   ├── Locks/                        # SimulatedLockGateway
│   │   └── Identity/                     # ASP.NET Core Identity: UserCredentials, CredentialsService, RasClaimsPrincipalFactory
│   │
│   └── Ras.Api/                          # Minimal API endpoints, auth, ProblemDetails, OpenAPI
│       ├── Endpoints/
│       ├── Middleware/                   # exception handler → ProblemDetails
│       └── Program.cs
│
├── tests/
│   ├── Ras.UnitTests/                    # domain rules, Result, error mapping, exception handler, validation behavior, partition SQL
│   └── Ras.IntegrationTests/             # WebApplicationFactory + Testcontainers (PostgreSQL)
│
├── deploy/
│   ├── Dockerfile
│   └── docker-compose.yml                # API + PostgreSQL, one command to run
│
├── .github/
│   └── workflows/
│       └── ci.yml                        # build, lint, test on every push/PR; build Docker image
│
├── docs/
│   ├── architecture.md                   # architecture and project decisions
│   ├── project-structure.md              # this file
│   ├── context-diagram.jpg
│   └── db-schema-diagram.md              # domain schema (Mermaid)
│
├── .dockerignore                         # ignored files with running docker build
├── .editorconfig                         # shared code style
├── .gitattributes                        # LF line endings on checkout
├── .gitignore
├── Directory.Build.props                 # nullable, warnings as errors, analyzers
├── Directory.Packages.props              # central package versions
├── dotnet-tools.json                     # local tools (dotnet-ef), restored with `dotnet tool restore`
├── global.json                           # pins the .NET 10 SDK
├── Ras.slnx                              # solution file
└── README.md
```
