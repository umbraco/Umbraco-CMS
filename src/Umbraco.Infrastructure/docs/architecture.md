# Infrastructure Architecture

[← Umbraco.Infrastructure](../CLAUDE.md)

What the project is built on, how it is laid out, the patterns it uses, and the decisions behind them. Repository-wide architecture is in [/docs/architecture.md](../../../docs/architecture.md).

## Target Framework
- **.NET 11.0** (`net11.0`)
- **C# 12** with nullable reference types enabled
- **Library** (no executable)

## Application Type
**Infrastructure Layer** - Implements all interfaces defined in `Umbraco.Core`. This is where contracts meet concrete implementations.

## Key Technologies
- **Database Access**: NPoco (micro-ORM) with SQL Server & SQLite support
- **Caching**: In-memory + distributed cache via `IAppCache`
- **Background Jobs**: Recurring jobs via `IRecurringBackgroundJob` and `IDistributedBackgroundJob`
- **Email**: MailKit for SMTP email
- **Logging**: Serilog with structured logging
- **Migrations**: Custom migration framework for database schema + data
- **DI**: Microsoft.Extensions.DependencyInjection
- **Serialization**: System.Text.Json
- **Identity**: Microsoft.Extensions.Identity.Stores for user/member management
- **Authentication**: OpenIddict.Abstractions

## Project Structure
```
src/Umbraco.Infrastructure/
├── Persistence/                   # Database access (NPoco + EF Core)
│   ├── Repositories/              # Repository implementations (47 repos)
│   │   └── Implement/             # Concrete repository classes
│   ├── Dtos/                      # Database DTOs (80+ files)
│   ├── Mappers/                   # Entity ↔ DTO mappers (43 mappers)
│   ├── Factories/                 # Entity factories (28 factories)
│   ├── Querying/                  # Query builders and translators
│   ├── SqlSyntax/                 # SQL dialect handlers (SQL Server, SQLite)
│   ├── DatabaseModelDefinitions/  # Table/column definitions
│   ├── UmbracoDatabase.cs         # Main database wrapper (NPoco)
│   └── EFCore/                    # EF Core abstractions & provider registration
│       ├── DbContextRegistration.cs       # Bidirectional provider registration
│       ├── IDbContextServiceRegistrar.cs  # Provider service registration contract
│       ├── IDatabaseConfigurator.cs       # Provider configuration contract
│       ├── UmbracoDbContext.cs            # Base DbContext for EF Core ⭐ add DbSets here
│       ├── EfCoreMigrationExecutor.cs     # Migration execution
│       ├── Migrations/                    # Migration provider interfaces
│       ├── Scoping/                       # EF Core scope management
│       └── Extensions/                    # DI extension methods
│
├── Services/                      # Service implementations
│   └── Implement/                 # Concrete service classes (16 services)
│       ├── ContentService.cs      # Content CRUD operations
│       ├── MediaService.cs        # Media operations
│       ├── UserService.cs         # User management
│       └── [13 more services...]
│
├── Scoping/                       # Unit of Work implementation
│   ├── ScopeProvider.cs           # Transaction/scope management
│   ├── Scope.cs                   # Unit of work implementation
│   └── AmbientScopeContextStack.cs # Async-safe scope context
│
├── Migrations/                    # Database migration system
│   ├── Install/                   # Initial database schema
│   ├── Upgrade/                   # Version upgrade migrations (V17+)
│   ├── PostMigrations/            # Post-upgrade data fixes
│   ├── MigrationPlan.cs           # Migration orchestration
│   └── MigrationPlanExecutor.cs   # Migration execution
│
├── BackgroundJobs/                # Background job infrastructure
│   ├── Jobs/                      # Concrete job implementations
│   │   ├── ReportSiteJob.cs       # Telemetry reporting
│   │   ├── TempFileCleanupJob.cs  # Cleanup temp files
│   │   └── ServerRegistration/    # Multi-server coordination
│   └── RecurringBackgroundJobHostedService.cs # Job scheduler
│
├── Security/                      # Identity & authentication
│   ├── BackOfficeUserStore.cs     # User store (Identity)
│   ├── MemberUserStore.cs         # Member store (Identity)
│   ├── BackOfficeIdentity*.cs     # Identity configuration
│   └── Passwords/                 # Password hashing
│
├── PropertyEditors/               # Property editor implementations (75 files)
│   ├── ValueConverters/           # Convert stored → typed values
│   ├── Validators/                # Property validation
│   ├── Configuration/             # Editor configuration
│   └── DeliveryApi/               # Delivery API converters
│
├── Cache/                         # Cache implementation & invalidation
│   ├── DatabaseServerMessengerNotificationHandler.cs # Multi-server cache sync
│   └── PropertyEditors/           # Property editor caching
│
├── Serialization/                 # JSON serialization (20 files)
│   ├── SystemTextJsonSerializer.cs # Main serializer
│   └── Converters/                # Custom JSON converters
│
├── Mail/                          # Email (MailKit)
│   ├── EmailSender.cs             # SMTP email sender
│   └── EmailMessageExtensions.cs
│
├── Logging/                       # Serilog setup
│   ├── Serilog/                   # Serilog enrichers
│   └── MessageTemplates.cs        # Structured logging templates
│
├── Mapping/                       # Object mapping (IUmbracoMapper)
│   └── UmbracoMapper.cs           # AutoMapper-like functionality
│
├── Notifications/                 # Notification handlers
├── Packaging/                     # Package import/export
├── ModelsBuilder/                 # Strongly-typed models generation
├── Routing/                       # URL routing implementation
├── Runtime/                       # Application lifecycle
├── Search/                        # Search services
├── Sync/                          # Multi-server synchronization
├── Telemetry/                     # Analytics/telemetry
└── Templates/                     # Template parsing
```

## Dependencies
- **Umbraco.Core** - All interface contracts (only dependency)
- **NPoco** - Micro-ORM for database access
- **MailKit** - Email sending
- **HtmlAgilityPack** - HTML parsing
- **Serilog** - Structured logging
- **ncrontab** - Cron expression parsing for background jobs
- **OpenIddict.Abstractions** - OAuth/OIDC abstractions
- **Microsoft.Extensions.Identity.Stores** - Identity storage

## Design Patterns
1. **Repository Pattern** - All database access via repositories
   - Example: `UserRepository`, `DocumentRepository`, `MediaRepository`
   - Implements interfaces from Umbraco.Core

2. **Unit of Work** - Scoping pattern for transactions
   - `IScopeProvider` / `Scope` - transaction management
   - Must call `scope.Complete()` to commit

3. **Factory Pattern** - Entity factories convert DTOs → domain models
   - Example: `ContentFactory`, `MediaFactory`, `UserFactory`
   - Located in `Persistence/Factories/`

4. **Mapper Pattern** - Bidirectional DTO ↔ Entity mapping
   - Example: `ContentMapper`, `MediaMapper`, `UserMapper`
   - Located in `Persistence/Mappers/`

5. **Strategy Pattern** - SQL syntax providers for different databases
   - `SqlServerSyntaxProvider`, `SqliteSyntaxProvider`
   - Abstracted via `ISqlSyntaxProvider`

6. **Migration Pattern** - Version-based database migrations
   - `MigrationPlan` defines migration graph
   - `MigrationPlanExecutor` runs migrations in order

7. **Builder Pattern** - `ValueSetBuilder` for search indexing

8. **Provider Registration Pattern** - Bidirectional replay for EF Core providers
   - `DbContextRegistration` coordinates DbContext types and provider registrars
   - `IDbContextServiceRegistrar` for provider-specific service registration (e.g., distributed locking)
   - `IDatabaseConfigurator` for provider-specific DbContext configuration (e.g., UseSqlServer/UseSqlite)
   - Supports registration in any order: providers and DbContext types can register independently

## Key Design Decisions

**Why NPoco instead of EF Core?**
- Performance: NPoco is faster for Umbraco's read-heavy workload
- Control: Fine-grained control over SQL generation
- Flexibility: Easier to optimize complex queries
- History: Legacy decision, but still valid (EF Core support added in parallel)

**Why Custom Migration Framework?**
- Pre-dates EF Core Migrations
- Supports data migrations + schema migrations
- Graph-based dependencies (not linear like EF Core)
- Can target multiple database providers with same migration
- Located in `Migrations/` directory

**Why EntityRepositoryBase?**
- DRY: Common CRUD operations (Get, GetMany, Save, Delete)
- Consistency: All repos follow same patterns
- Caching: Integrated cache invalidation
- Scoping: Automatic transaction management

**Why Separate DTOs?**
- Database schema != domain model
- DTOs are flat, entities have relationships
- Allows independent evolution of schema vs domain
- Located in `Persistence/Dtos/`

## Project-Specific Design Decisions

**Why 1,006 files for "just" implementation?**
- 47 repositories × ~3 files each (repo, mapper, factory) = ~141 files
- 75 property editors × ~2 files each = ~150 files
- 80 DTOs for database tables = 80 files
- 7 version dirs (V17+) × ~5 migrations each = ~36 files
- Remaining: services, background jobs, search, email, logging, etc.

**Why NPoco + Custom Migrations?**
- Historical: Predates EF Core
- Performance: Faster than EF Core for Umbraco's workload
- Control: Fine-grained SQL control
- **Note**: EF Core abstractions (DbContext, migrations, provider registration) now live directly in `Umbraco.Infrastructure/Persistence/EFCore/`, with provider-specific implementations in `Umbraco.Cms.Persistence.EFCore.SqlServer` and `Umbraco.Cms.Persistence.EFCore.Sqlite`
- **Migrating a repository to EF Core?** See the [EF Core DTO Migration Guide](ef-core-dto-migration.md).

**Why Separate Factories and Mappers?**
- **Factories**: DTO → Entity (one direction, for reading from DB)
- **Mappers**: DTO ↔ Entity (bidirectional, includes column mapping metadata)
- Factories use Mappers under the hood

## Known Limitations

1. **NPoco Lazy Loading** - Must load relationships within scope
2. **Migration Rollback** - One-way only, no rollback support
3. **SQLite Locking** - Database-level locks cause contention
4. **Single Database** - No multi-database support (e.g., read replicas)
5. **Background Jobs** - Single-server only (distributed jobs require additional setup)

## Technical Debt

From TODO comments in .csproj and code:

1. **Warnings Suppressed** (Umbraco.Infrastructure.csproj:10-30):
   ```
   TODO: Fix and remove overrides:
   - CS0618: handle member obsolete appropriately
   - CA1416: validate platform compatibility
   - SA1117: params all on same line
   - SA1401: make fields private
   - SA1134: own line attributes
   - CA2017: match parameters number
   - CS0108: hidden inherited member
   - SA1649: filename match type name
   - CS1998: remove async or make method synchronous
   - CS0169: unused field
   - CS0114: hidden inherited member
   - IDE0060: remove unused parameter
   - SA1130: use lambda syntax
   - IDE1006: naming violation
   - CS1066: default value
   - CS0612: obsolete
   - CS1574: resolve cref
   ```

2. **CacheInstructionService.cs** - TODO comments (multiple locations)

3. **MemberUserStore.cs** - TODO: Handle external logins

4. **BackOfficeUserStore.cs** - TODO: Optimize user queries

5. **UserRepository.cs** - TODO: SQLite session validation lock (line 39)

6. **Repository Base Classes** - Some repos have large inheritance chains (tech debt)
