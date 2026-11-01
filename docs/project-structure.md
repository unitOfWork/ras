```text
ras/
├── src/
│   ├── Ras.Domain/                       # per aggregate: Models/ (entities, errors, Enums.cs), Repositories/
│   │   ├── Tenants/
│   │   │   └── Models/                   # Tenant
│   │   ├── Users/
│   │   │   ├── Models/                   # User, UserAppRole, UserErrors, Enums.cs (SystemRole, UserStatus), UserDetails (users list query)
│   │   │   └── Repositories/             # IUserReadOnlyRepository (GetPageAsync: users + their credentials' email, keyset-paged, AsNoTracking), IUserRepository : IUserReadOnlyRepository (GetByIdAsync: tenant-scoped; GetByCredentialsIdAsync: not, login/refresh only)
│   │   ├── AppRoles/
│   │   │   ├── Models/                   # AppRole, AppRoleDoor, AppRoleErrors
│   │   │   └── Repositories/             # IAppRoleReadOnlyRepository (queries, AsNoTracking), IAppRoleRepository : IAppRoleReadOnlyRepository
│   │   ├── Doors/
│   │   │   ├── Models/                   # Door, DoorErrors
│   │   │   └── Repositories/             # IDoorReadOnlyRepository (queries, AsNoTracking), IDoorRepository : IDoorReadOnlyRepository
│   │   ├── Events/
│   │   │   ├── Models/                   # AccessEvent, Enums.cs (EventOutcome), AccessEventDetails + EventHistoryFilter (event history query)
│   │   │   └── Repositories/             # IAccessEventReadOnlyRepository (GetEventHistoryPageAsync, AsNoTracking), IAccessEventRepository : IAccessEventReadOnlyRepository (Add)
│   │   └── Common/                       # base Entity, Result, Error
│   │
│   ├── Ras.Application/                  # use cases, grouped by feature (vertical slices)
│   │   ├── Features/
│   │   │   ├── Identity/
│   │   │   │   ├── Commands/
│   │   │   │   │   ├── Login/            # LoginCommand, LoginHandler, LoginValidator
│   │   │   │   │   └── Refresh/          # RefreshCommand, RefreshHandler, RefreshValidator
│   │   │   │   ├── Models/               # IdentityErrors
│   │   │   │   └── Ports/                # ICredentialsService (login, tokens, and creating a user's login)
│   │   │   ├── Doors/
│   │   │   │   ├── Commands/
│   │   │   │   │   ├── OpenDoor/         # OpenDoorCommand, OpenDoorHandler, OpenDoorValidator
│   │   │   │   │   ├── CreateDoor/       # admin only: unique live name per tenant, a lock on one door at most
│   │   │   │   │   ├── UpdateDoor/       # PUT /doors/{id}: name and lock in one command (null lock = keep it)
│   │   │   │   │   └── DeleteDoor/       # soft delete: hidden everywhere, history kept
│   │   │   │   ├── Queries/
│   │   │   │   │   ├── GetDoors/         # admin only: the tenant's live doors
│   │   │   │   │   └── GetMyDoors/       # GetMyDoorsQuery, GetMyDoorsHandler
│   │   │   │   ├── Models/               # LockErrors, OpenDoorResponse, MyDoorDto, DoorDto
│   │   │   │   ├── Mappings/             # DoorsMappingProfile (AccessEvent → OpenDoorResponse, Door → MyDoorDto, DoorDto)
│   │   │   │   └── Ports/                # ports only this feature uses: ILockGateway
│   │   │   ├── AppRoles/                 # admin only
│   │   │   │   ├── Commands/
│   │   │   │   │   ├── CreateAppRole/    # with its doors; any missing door → 404, nothing saved
│   │   │   │   │   ├── AttachDoor/       # already attached = no-op
│   │   │   │   │   └── DetachDoor/       # not attached = no-op
│   │   │   │   ├── Queries/
│   │   │   │   │   └── GetAppRoles/      # the tenant's roles with their door ids
│   │   │   │   ├── Models/               # AppRoleDto
│   │   │   │   └── Mappings/             # AppRolesMappingProfile (AppRole → AppRoleDto)
│   │   │   ├── Users/                    # admin only
│   │   │   │   ├── Commands/
│   │   │   │   │   ├── CreateUser/       # user + credentials in one SaveChanges
│   │   │   │   │   ├── AttachRole/       # already attached = no-op
│   │   │   │   │   ├── DetachRole/       # immediate, even for tokens issued before
│   │   │   │   │   └── DeactivateUser/   # not yourself (409); immediate, like DetachRole
│   │   │   │   ├── Queries/
│   │   │   │   │   ├── GetUsers/         # admin only: the tenant's users by name, deactivated included; keyset-paged (UsersCursor)
│   │   │   │   │   └── GetMyProfile/     # the caller's own profile (GET /users/me)
│   │   │   │   ├── Models/               # UserDto, MyProfileDto
│   │   │   │   └── Mappings/             # UsersMappingProfile (UserDetails → UserDto, User → MyProfileDto)
│   │   │   └── Events/                   # admin only
│   │   │       ├── Queries/
│   │   │       │   └── GetEventHistory/  # query, handler, validator, EventHistoryCursor (keyset cursor, base64url)
│   │   │       ├── Models/               # EventHistoryDto
│   │   │       └── Mappings/             # EventsMappingProfile (AccessEventDetails → EventHistoryDto)
│   │   ├── Common/                       # shared by every feature
│   │   │   ├── Behaviors/                # MediatR pipeline: SystemRoleBehavior (AuthorizationErrors), then ValidationBehavior; BehaviorExtensions: ToFailure (builds a failed Result<T>), ToCamelCase (validation error keys)
│   │   │   ├── Exceptions/               # ConflictException: a race lost at save time → 409
│   │   │   ├── Models/                   # PagedResult<T> (Items + NextCursor, every paged list)
│   │   │   ├── Ports/                    # IUnitOfWork, IIdentityProvider (repositories are in the Domain)
│   │   │   └── Security/                 # IRequiresSystemRole: marks a request with the system role it needs
│   │
│   ├── Ras.Infrastructure/               # adapters
│   │   ├── Persistence/                  # DbContext (unique/xmin violations → ConflictException), Errors (ConcurrencyErrors, UniqueIndexErrors), EF Core configurations, Data (Migrations; Seeders: DemoSeeder; Partitioning: monthly partitions), repository implementations
│   │   ├── LockVendor/                   # the vendor's lock API: SimulatedLockGateway (ILockGateway), LockOptions
│   │   └── Identity/                     # ASP.NET Core Identity
│   │       ├── Credentials/              # the login store: UserCredentials (+ configuration), CredentialsService (ICredentialsService)
│   │       ├── Claims/                   # the token's claims: RasClaims (claim names), RasClaimsPrincipalFactory writes them, ClaimsIdentityProvider (IIdentityProvider) reads them
│   │       └── DataProtection/           # where the keys protecting the tokens are stored
│   │
│   └── Ras.Api/                          # Minimal API endpoints, auth, ProblemDetails, OpenAPI + Scalar
│       ├── Endpoints/
│       ├── Middleware/                   # exception handler; ProblemDetailsMapping (Error → status code, traceId on every ProblemDetails)
│       ├── OpenApi/                      # AddRasOpenApi / MapRasApiReference, DocumentTransformer
│       ├── ApiServiceExtensions.cs       # AddApi (services) and UseApi (pipeline, endpoints)
│       └── Program.cs
│
├── tests/
│   ├── Ras.UnitTests/                    # domain rules and tricky logic only: event history cursor, pipeline behaviors, lock timeout, exception handler, two login/refresh rules
│   └── Ras.IntegrationTests/             # WebApplicationFactory + Testcontainers (PostgreSQL)
│       ├── Common/                       # RasApiFactory: one container per run, LoginAsync, CreateClientAs, QueryDbAsync
│       └── Features/                     # one class per feature (AppRolesTests, DoorsTests, EventsTests, IdentityTests, UsersTests), mirroring Ras.Application/Features
│
├── deploy/
│   ├── Dockerfile
│   └── docker-compose.yml                # PostgreSQL, migrate, API; one command to run
│
├── .github/
│   └── workflows/
│       └── ci.yml                        # build, lint, test on every push/PR; build Docker image
│
├── docs/
│   ├── architecture.md                   # architecture and project decisions
│   ├── project-structure.md              # this file
│   ├── architecture-decisions.pdf        # one-page summary of the decisions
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
└── README.md
```
