```text
ras/
├── src/
│   ├── Ras.Domain/                       # entities, value objects, domain rules, domain exceptions
│   │   ├── Tenants/
│   │   ├── Users/                        # User, SystemRole, UserStatus
│   │   ├── AppRoles/
│   │   ├── Doors/
│   │   ├── Events/                       # AccessEvent, EventOutcome
│   │   └── Common/                       # base Entity, Result, Error
│   │
│   ├── Ras.Application/                  # use cases, grouped by feature (vertical slices)
│   │   ├── Auth/
│   │   │   └── Login/                    # command, handler, validator
│   │   ├── Doors/
│   │   │   ├── OpenDoor/
│   │   │   ├── CreateDoor/
│   │   │   ├── UpdateDoor/
│   │   │   ├── DeleteDoor/
│   │   │   └── GetMyDoors/
│   │   ├── AppRoles/
│   │   ├── Users/
│   │   ├── Events/
│   │   │   └── GetEventHistory/
│   │   └── Common/
│   │       ├── Abstractions/             # ports: ILockGateway, ICurrentUser, ITokenService, repositories, IUnitOfWork
│   │       └── Behaviors/                # MediatR pipeline behaviors (validation)
│   │
│   ├── Ras.Infrastructure/               # adapters
│   │   ├── Persistence/                  # DbContext, EF Core configurations, migrations
│   │   ├── Locks/                        # SimulatedLockGateway
│   │   └── Auth/                         # JwtTokenService, password hashing
│   │
│   └── Ras.Api/                          # Minimal API endpoints, auth, ProblemDetails, OpenAPI
│       ├── Endpoints/
│       ├── Middleware/                   # exception handler → ProblemDetails
│       └── Program.cs
│
├── tests/
│   ├── Ras.UnitTests/                    # domain + handlers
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
│   ├── db-schema-diagram.dbml
│   └── db-schema-diagram.png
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
