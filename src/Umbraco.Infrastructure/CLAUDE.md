# Umbraco CMS - Infrastructure

Implementation layer for Umbraco CMS, providing concrete implementations of all Core interfaces. Handles database access (NPoco), caching, background jobs, migrations, email (MailKit), and logging (Serilog). Search indexing (Examine) now lives entirely in `Umbraco.Cms.Search.Provider.Examine` — this project has no Examine dependency.

**Project**: `Umbraco.Infrastructure`
**Type**: .NET Library
**Files**: 1,006 C# files implementing Core contracts

---

## 1. Architecture

### Target Framework
- **.NET 11.0** (`net11.0`)
- **C# 12** with nullable reference types enabled
- **Library** (no executable)

### Application Type
**Infrastructure Layer** - Implements all interfaces defined in `Umbraco.Core`. This is where contracts meet concrete implementations.

### Key Technologies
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

### Project Structure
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
│   # ⭐ Migrating a NPoco repository to EF Core? See Section 12 below.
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

### Dependencies
- **Umbraco.Core** - All interface contracts (only dependency)
- **NPoco** - Micro-ORM for database access
- **MailKit** - Email sending
- **HtmlAgilityPack** - HTML parsing
- **Serilog** - Structured logging
- **ncrontab** - Cron expression parsing for background jobs
- **OpenIddict.Abstractions** - OAuth/OIDC abstractions
- **Microsoft.Extensions.Identity.Stores** - Identity storage

### Design Patterns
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

---

## 2. Commands

### Build & Test
```bash
# Build
dotnet build src/Umbraco.Infrastructure

# Test (tests in ../../tests/)
dotnet test --filter "FullyQualifiedName~Infrastructure"

# Pack
dotnet pack src/Umbraco.Infrastructure -c Release
```

### Code Quality
```bash
# Format code
dotnet format src/Umbraco.Infrastructure

# Build with all warnings (note: many suppressed, see .csproj:31)
dotnet build src/Umbraco.Infrastructure /p:TreatWarningsAsErrors=true
```

### Database Migrations (Developer Context)
This project contains the migration framework but **migrations are NOT run via EF Core**. Migrations run at application startup via `MigrationPlanExecutor`.

To create a new migration:
1. Create class inheriting `AsyncMigrationBase` in `Migrations/Upgrade/`
2. Add to `UmbracoPlan` migration plan
3. Restart application - migration runs automatically

### Package Management
```bash
# Check for vulnerable packages
dotnet list src/Umbraco.Infrastructure package --vulnerable

# Check outdated packages (versions in Directory.Packages.props)
dotnet list src/Umbraco.Infrastructure package --outdated
```

### Environment Setup
1. **Prerequisites**: .NET 11 SDK, SQL Server or SQLite
2. **IDE**: Visual Studio 2022, Rider, or VS Code
3. **Database**: Automatically created on first run (see Install/DatabaseSchemaCreator.cs)

---

## 3. Style Guide

### Project-Specific Patterns

**Repository Naming** (from UserRepository.cs:30):
```csharp
internal sealed class UserRepository : EntityRepositoryBase<Guid, IUser>, IUserRepository
```
- Pattern: `{Entity}Repository : EntityRepositoryBase<TId, TEntity>, I{Entity}Repository`
- Always `internal sealed` (not exposed outside assembly)
- Inherit from `EntityRepositoryBase` for common CRUD

**Factory Naming** (consistent across Factories/ directory):
```csharp
internal class ContentFactory : IEntityFactory<IContent, ContentDto>
```
- Pattern: `{Entity}Factory : IEntityFactory<TEntity, TDto>`
- Converts DTO → Domain entity
- Always `internal` (implementation detail)

**Service Naming** (`Services/Implement/`):
```csharp
internal sealed class ContentSearchService : ContentSearchServiceBase<IContent>, IContentSearchService
```
- Pattern: `{Domain}Service : I{Domain}Service` (base class varies by concern)
- Only services with genuine Infrastructure dependencies live here (search, packaging, webhooks, log viewing); the `RepositoryService`-based domain services (`ContentService`, `MediaService`, …) live in `Umbraco.Core/Services/` — see root CLAUDE.md §5

### Key Code Patterns

**Scope Usage** (required for all database operations):
```csharp
using (ICoreScope scope = ScopeProvider.CreateCoreScope())
{
    // Database operations here
    scope.Complete(); // MUST call to commit
}
```
In `async` members use `await using` instead — see `/src/Umbraco.Core/CLAUDE.md` → "5. Scoping Pattern (Unit of Work)".

**NPoco Query Building** (from repositories):
```csharp
Sql<ISqlContext> sql = Sql()
    .Select<ContentDto>()
    .From<ContentDto>()
    .Where<ContentDto>(x => x.NodeId == id);
```

**EF Core LINQ — always use fluent (method) syntax, never query syntax:**
```csharp
// CORRECT — fluent syntax
var results = await db.Nodes
    .Join(db.Content, node => node.NodeId, content => content.NodeId, (node, content) => new { node, content })
    .Where(joined => joined.node.NodeObjectType == objectTypeKey)
    .ToListAsync();

// WRONG — query syntax is banned in this codebase
var results = await (
    from node in db.Nodes
    join content in db.Content on node.NodeId equals content.NodeId
    where node.NodeObjectType == objectTypeKey
    select new { node, content }).ToListAsync();
```

LEFT JOINs use `GroupJoin` + `SelectMany` with `DefaultIfEmpty()`:
```csharp
.GroupJoin(inner, outer => outer.Id, inner => inner.OuterId, (outer, innerGroup) => new { outer, innerGroup })
.SelectMany(joined => joined.innerGroup.DefaultIfEmpty(), (joined, inner) => new { joined.outer, inner })
```

**EF Core LINQ — avoid `Contains` on arrays; use `List<T>` to prevent C# 14 span overload resolution issues:**
```csharp
// CORRECT — List<T> has no implicit span conversion; EF Core translates to SQL IN
List<int> ids = batch.ToList();
await db.FooEntities.Where(entity => ids.Contains(entity.Id)).ToListAsync();

// CORRECT — string path matching uses EF.Functions.Like, not string.Contains
await db.Nodes.Where(node => EF.Functions.Like(node.Path, $"%{segment}%")).ToListAsync();

// WRONG — int[]/Guid[] are implicitly ReadOnlySpan<T>; C# 14 may pick the span overload,
// which EF Core cannot translate to SQL and will throw at runtime
int[] ids = batch.ToArray();
await db.FooEntities.Where(entity => ids.Contains(entity.Id)).ToListAsync();
```

**EF Core LINQ — use descriptive lambda parameter names, not single letters:**
```csharp
// CORRECT
db.Nodes.Where(node => node.NodeObjectType == key)
db.Content.Join(db.ContentTypes, content => content.ContentTypeId, contentType => contentType.NodeId, ...)

// WRONG
db.Nodes.Where(n => n.NodeObjectType == key)
db.Content.Join(db.ContentTypes, c => c.ContentTypeId, ct => ct.NodeId, ...)
```

---

## 4. Test Bench

### Test Location
- **Unit Tests**: `tests/Umbraco.Tests.UnitTests/Umbraco.Infrastructure/`
- **Integration Tests**: `tests/Umbraco.Tests.Integration/Umbraco.Infrastructure/`
- **Benchmarks**: `tests/Umbraco.Tests.Benchmarks/`

### Running Tests
```bash
# All Infrastructure tests
dotnet test --filter "FullyQualifiedName~Infrastructure"

# Specific area (e.g., Persistence)
dotnet test --filter "FullyQualifiedName~Infrastructure.Persistence"

# Integration tests only
dotnet test --filter "Category=Integration&FullyQualifiedName~Infrastructure"
```

### Testing Focus
1. **Repository tests** - CRUD operations, query translation
2. **Scope tests** - Transaction behavior, nested scopes
3. **Migration tests** - Schema creation, upgrade paths
4. **Service tests** - Business logic, notification firing
5. **Mapper tests** - DTO ↔ Entity conversion accuracy

### InternalsVisibleTo
Tests have access to internal types (see .csproj:73-93):
- `Umbraco.Tests`, `Umbraco.Tests.UnitTests`, `Umbraco.Tests.Integration`, `Umbraco.Tests.Common`, `Umbraco.Tests.Benchmarks`
- `DynamicProxyGenAssembly2` (for Moq)

---

## 5. Error Handling

### Attempt Pattern (from Services)
Services return `Attempt<TResult, TStatus>` from Core:
```csharp
Attempt<IContent?, ContentEditingOperationStatus> result =
    await _contentService.CreateAsync(model, userKey);

if (!result.Success)
{
    // result.Status contains typed error (e.g., ContentEditingOperationStatus.NotFound)
}
```

### Database Error Handling
**NPoco Exception Wrapping**:
- `NPocoSqlException` wraps database errors
- Check `InnerException` for underlying DB error
- SQL syntax errors logged via `ILogger<T>`

### Scope Error Handling
**Critical**: If scope not completed, transaction rolls back:
```csharp
using (ICoreScope scope = ScopeProvider.CreateCoreScope())
{
    try
    {
        // Operations
        scope.Complete(); // MUST be called
    }
    catch
    {
        // Transaction automatically rolled back if not completed
        throw;
    }
}
```

### Critical Logging Points
1. **Migration failures** - Logged in `MigrationPlanExecutor.cs`
2. **Database connection errors** - Logged in `UmbracoDatabaseFactory.cs`
3. **Repository exceptions** - Logged in `EntityRepositoryBase`
4. **Background job failures** - Logged in `RecurringBackgroundJobHostedService.cs`

---

## 6. Clean Code

### Key Design Decisions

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

### Architectural Decisions

**Repository Layer** (Persistence/Repositories/Implement/):
- 47 repository implementations
- All inherit from `EntityRepositoryBase<TId, TEntity>`
- Repositories do NOT fire notifications (services do)

**Service Layer** (Services/Implement/):
- 16 service implementations
- Services fire notifications before/after operations
- Services manage scopes (not repositories)
- Example: `ContentSearchService`, `PackagingService`, `WebhookFiringService` — the Infrastructure-dependent services; the main domain services (`ContentService`, `MediaService`, …) live in `Umbraco.Core/Services/`

### Code Smells to Watch For

1. **Forgetting `scope.Complete()`** - Transaction silently rolls back
2. **Nested scopes without awareness** - Only innermost scope controls commit
3. **Lazy loading outside scope** - NPoco relationships must load within scope
4. **Large migrations** - Split into multiple steps if > 1000 lines
5. **Repository logic in services** - Keep repos thin, logic in services
6. **Unbatched `WHERE IN` on user-sized collections** - See "Avoiding the SQL Server 2100-parameter limit" below

### Avoiding the SQL Server 2100-parameter limit

SQL Server caps a single statement at 2100 parameters. When an `IN` clause is built from a collection sized by user data, that cap can be hit — and the symptom is a runtime `SqlException` (error 8003) on customer installs that nobody hit in dev.

**The constant and helpers**:
- `Constants.Sql.MaxParameterCount = 2000` (in `Umbraco.Core`, `Constants-Sql.cs`) — the ceiling we target (2100 minus headroom for joined predicates already in the SQL).
- `IEnumerable<T>.InGroupsOf(groupSize)` (in `Umbraco.Core`, `Extensions/EnumerableExtensions.cs`) — extension method to batch a collection.
- `Database.FetchByGroups<TResult, TSource>(source, groupSize, sqlFactory)` (in `Umbraco.Infrastructure`, `Persistence/NPocoDatabaseExtensions.cs`) — NPoco helper that batches a fetch.

**The safe patterns** (use one of these any time the collection size is user-driven):

```csharp
// Pattern 1: batch a DeleteMany / Execute / Fetch by looping.
foreach (IEnumerable<int> group in ids.InGroupsOf(Constants.Sql.MaxParameterCount))
{
    Database.DeleteMany<FooDto>().Where(x => group.Contains(x.Id)).Execute();
}

// Pattern 2: batched fetch with NPoco helper.
List<FooDto> dtos = Database.FetchByGroups<FooDto, int>(
    ids,
    Constants.Sql.MaxParameterCount,
    batch => Sql().Select<FooDto>().From<FooDto>().WhereIn<FooDto>(x => x.Id, batch));

// Pattern 3: reserve headroom for other parameters in the same statement.
foreach (IEnumerable<int> group in entityIds.InGroupsOf(Constants.Sql.MaxParameterCount - userGroupIds.Length))
{
    // statement uses entityIds + userGroupIds, so subtract the other predicate's parameter count from the budget
}
```

**Decision rule when writing or reviewing a `WHERE IN`-style query**:

Look at what drives the size of the collection feeding the `IN`. Ask: *could this realistically exceed 2000 on a large install?* Risky drivers — batch any query backed by these:
- All content / media / member nodes (or descendants of a deep tree).
- A product of two scaling dimensions, e.g. `documents × languages`, `properties × versions`, `relations × endpoints`.
- Configuration-tunable batch sizes (`CacheSettings.DocumentSeedBatchSize`, `NuCacheSettings.SqlPageSize`, etc.). The default may be safe but the customer can raise it.
- Anything that scans property data, version history, relations, or audit logs across many nodes.

Safe drivers — don't bother batching:
- Languages / content types / member groups / user groups — bounded by install configuration, typically <100.
- "Per single content item" collections — properties on one document, versions of one document, tokens for one external login.
- IDs supplied directly by a user action through the UI (picker selections, bulk actions on a page of results).

If you're not sure, batch — the cost is one loop and an `IEnumerable<T>` allocation per batch; the cost of being wrong is a SqlException on a customer's biggest site.

**For new public APIs** that take an `IEnumerable<int>`/`IEnumerable<Guid>` and feed it into a query, batch internally even if no current caller is large — package authors and future callers will not know about the 2000-limit ceiling.

**Don't** rely on `if (ids.Length > MaxParameterCount) throw` as a substitute for batching. Throwing only moves the problem; the caller has no obvious way to recover and will most likely just fail in production.

---

## 7. Security

### Input Validation
**At Service Layer**:
- Services validate before calling repositories
- FluentValidation NOT used (manual validation)
- Example: `ContentService` validates content type exists before creating content

### Data Access Security
**SQL Injection Prevention**:
- NPoco uses parameterized queries automatically
- Never concatenate SQL strings
- All queries via `Sql<ISqlContext>` builder:
  ```csharp
  Sql().Select<ContentDto>().Where<ContentDto>(x => x.NodeId == id) // Safe
  Database.Query<ContentDto>($"SELECT * FROM Content WHERE id = {id}") // NEVER do this
  ```

### Authentication & Authorization
**Identity Stores** (Security/):
- `BackOfficeUserStore.cs` - User store for ASP.NET Core Identity
- `MemberUserStore.cs` - Member store for ASP.NET Core Identity
- Password hashing via `IPasswordHasher<T>` (PBKDF2)

**Password Security** (Security/Passwords/):
- PBKDF2 with 10,000 iterations (configurable)
- Salted hashes stored in database
- Legacy hash formats supported for migration

### Secrets Management
**No secrets in this library** - Configuration from parent application (Umbraco.Web.UI):
- Connection strings from `appsettings.json`
- SMTP credentials from `appsettings.json`
- Email sender uses `IOptions<EmailSenderSettings>`

### Dependency Security
```bash
# Check vulnerable dependencies
dotnet list src/Umbraco.Infrastructure package --vulnerable
```

### Security Anti-Patterns to Avoid
1. **Raw SQL queries** - Always use NPoco `Sql<ISqlContext>` builder
2. **Storing plain text passwords** - Use Identity's password hasher
3. **Exposing internal types** - Keep repos/services `internal`
4. **Logging sensitive data** - Never log passwords, connection strings, API keys

---

## 8. Teamwork and Workflow

**⚠️ SKIPPED** - This is a sub-project. See root `/CLAUDE.md` for repository-wide teamwork protocols.

---

## 9. Edge Cases

### Scope Edge Cases

**Nested Scopes** - Only innermost scope commits:
```csharp
using (var outer = ScopeProvider.CreateCoreScope())
{
    using (var inner = ScopeProvider.CreateCoreScope())
    {
        // Work
        inner.Complete(); // This does nothing!
    }
    outer.Complete(); // This commits
}
```

**Async Scopes** - Scopes are NOT thread-safe:
- Don't pass scopes across threads
- Don't use scopes in Parallel.ForEach
- Create new scope on each async operation

**SQLite Lock Contention**:
- SQLite has database-level locking
- Multiple concurrent writes = lock errors
- Use `[SuppressMessage]` for known SQLite lock issues
- See `UserRepository.cs:39` - `_sqliteValidateSessionLock`

### Migration Edge Cases

**Migration Rollback** - NOT SUPPORTED:
- Migrations are one-way only
- Test migrations thoroughly before release
- Use database backups for rollback

**Migration Dependencies** - Graph-based:
- Migrations can have multiple dependencies
- Dependencies resolved via `MigrationPlan`
- Circular dependencies throw `InvalidOperationException`

**Data Migrations** - Can be slow:
- Migrations run at startup (blocking)
- Large data migrations (> 100k rows) should be chunked
- All migrations use `AsyncMigrationBase`

**Schema-seeding migrations MUST assign the same fixed keys as a clean install**:
- A migration that adds built-in schema entities (media/content/member types, property types,
  property groups, data types, etc.) must set each entity's `Key` explicitly to the **same Guid**
  used for that entity in `Migrations/Install/DatabaseDataCreator.cs`.
- If you don't set `Key`, `EntityBase.Key` lazily generates a **random `Guid.NewGuid()`** — so every
  upgraded site (and every environment) ends up with a **different** key, none of which match a clean
  install. Umbraco Deploy / uSync key their schema artifacts by `Key`, so this shows up as spurious
  "the key changed" schema diffs across environments (see issue #23337).
- Keep the Guids in **one place** (a shared `Constants` value referenced by both `DatabaseDataCreator`
  and the migration) so they cannot drift.

**Migrations merged UP into an already-released version line must be re-applied at the plan's end**:
- The upgrader only ever walks the migration chain **forward** from the state stored in the database.
  A migration merged up from a lower version (e.g. a 17.6 migration merged into v18) lands in the
  `UmbracoPlan` in namespace order — i.e. **before** the higher line's own migrations.
- Sites already released on the higher line have a stored state **past** that insertion point, so they
  will **never** run it (e.g. sites on 18.0.x skip a 17.6-positioned migration when upgrading to 18.1).
- **Fix**: re-apply the migration at the **end** of the plan under a new version section with a new GUID.
  Migrations are already required to be idempotent (guard with `IndexExists`, existence checks, etc.),
  so upgrade paths that hit it twice are unaffected.
- Implement the re-run as an **empty subclass of the original migration** placed in the **new version's**
  namespace (e.g. `V_18_1_0.AddContentTypeIdIndexForContent : V_17_6_0.AddContentTypeIdIndexForContent`).
  Do **not** re-list the original type directly: `UmbracoPlan.GetVersionForState` (used by
  `RuntimeState.CurrentMigrationVersion`) derives the database version from the **final** migration
  type's `V_{major}_{minor}_{patch}` namespace, so the last step must live in the new version's namespace
  to report the correct version. See PR #23328 (original) and #23466 (re-application).

**Minor and patch migrations MUST be forward-compatible**:
- With `Umbraco:CMS:Runtime:MigrationBehavior` set to `RollingUpgrade` (or including `IgnoreUnknown`), an earlier version of the same major keeps running against a database a newer version has already migrated, for example during a deployment slot swap.
- So within a major, a migration may add to the schema and data (new tables, nullable or defaulted columns, new rows), but must not rename, remove or reshape anything an earlier version of that major reads. Breaking that makes the earlier version fail at runtime when it queries the changed table or data, not at boot.
- Changes that aren't forward-compatible (renames, removals, data format changes such as rewriting stored configuration) belong in a major version, which isn't deployed as a rolling upgrade.

### Repository Edge Cases

**Cache Invalidation**:
- Repository CRUD operations invalidate cache automatically
- Bulk operations may not invalidate correctly
- Repositories fire cache refreshers via `DistributedCache`

**NPoco Lazy Loading**:
- Relationships must be loaded within scope
- Accessing lazy-loaded properties outside scope throws
- Use `.FetchOneToMany()` to eager load

### Background Job Edge Cases

**Multi-Server Coordination**:
- Background jobs use server registration to coordinate
- Only "main" server runs jobs (determined by DB lock)
- If main server dies, another takes over within 5 minutes

---

## 10. Agentic Workflow

### When to Add a New Repository

**Decision Points**:
1. Does the entity have a Core interface in `Umbraco.Core/Persistence/Repositories`?
2. Is this entity persisted to the database?
3. Does it require custom queries beyond basic CRUD?

**Workflow**:
1. **Create DTO** in `Persistence/Dtos/` (matches database table)
2. **Create Mapper** in `Persistence/Mappers/` (DTO ↔ Entity)
3. **Create Factory** in `Persistence/Factories/` (DTO → Entity)
4. **Create Repository** in `Persistence/Repositories/Implement/`
   - Inherit from `EntityRepositoryBase<TId, TEntity>`
   - Implement interface from Core
5. **Register in Composer** (DependencyInjection/)
6. **Write Tests** (unit + integration)

### When to Add a New Service

**Decision Points**:
1. Does the service have a Core interface in `Umbraco.Core/Services`?
2. Does it coordinate multiple repositories?
3. Does it need to fire notifications?

**Workflow**:
1. **Implement Interface** from Core in `Services/Implement/`
   - Inherit from `RepositoryService`
   - Inject repositories via constructor
2. **Add Notification Firing**:
   - Fire `*SavingNotification` before operation (cancellable)
   - Fire `*SavedNotification` after operation
3. **Manage Scopes** - Services create scopes, not repositories
4. **Register in Composer**
5. **Write Tests**

### When to Add a Migration

**Decision Points**:
1. Is this a schema change (tables, columns, indexes)?
2. Is this a data migration (update existing data)?
3. Which version does this target?

**Workflow**:
1. **Create Migration Class** in `Migrations/Upgrade/V_{Version}/`
   - Inherit from `AsyncMigrationBase`
   - Implement `MigrateAsync()` method
2. **Add to UmbracoPlan** in `Migrations/Upgrade/UmbracoPlan.cs`
   - Specify dependencies (runs after which migrations?)
3. **Test Migration**:
   - Integration test with database
   - Test upgrade from previous version
4. **Document Breaking Changes** (if any)

### Quality Gates Before PR
1. All tests pass
2. Code formatted (`dotnet format`)
3. No new warnings (check suppressed warnings list in .csproj:31)
4. Database migrations tested (upgrade from previous version)
5. Scope usage correct (all scopes completed)

### Common Pitfalls
1. **Forgetting `scope.Complete()`** - Transaction rolls back silently
2. **Repository logic in services** - Keep repos focused on data access
3. **Missing cache invalidation** - Repositories auto-invalidate, but custom queries may not
4. **Missing notifications** - Services must fire notifications
5. **Eager loading outside scope** - NPoco relationships must load within scope
6. **Large migrations** - Chunk data migrations for performance

---

## 11. Project-Specific Notes

### Key Design Decisions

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
- **Migrating a repository to EF Core?** See **Section 12** at the bottom of this file for the complete DTO migration guide.

**Why Separate Factories and Mappers?**
- **Factories**: DTO → Entity (one direction, for reading from DB)
- **Mappers**: DTO ↔ Entity (bidirectional, includes column mapping metadata)
- Factories use Mappers under the hood

### External Integrations

**Email (MailKit)**:
- SMTP email via `MailKit` library (version in `Directory.Packages.props`)
- Configured via `IOptions<EmailSenderSettings>`
- Supports TLS, SSL, authentication

**Logging (Serilog)**:
- Structured logging throughout
- Enrichers: Process ID, Thread ID
- Sinks: File, Async
- Configuration in `appsettings.json` of parent app

**Background Jobs (Recurring)**:
- Cron-based scheduling via `ncrontab`
- `IRecurringBackgroundJob` interface
- Jobs: Telemetry, temp file cleanup, server registration
- Located in `BackgroundJobs/Jobs/`

### Known Limitations

1. **NPoco Lazy Loading** - Must load relationships within scope
2. **Migration Rollback** - One-way only, no rollback support
3. **SQLite Locking** - Database-level locks cause contention
4. **Single Database** - No multi-database support (e.g., read replicas)
5. **Background Jobs** - Single-server only (distributed jobs require additional setup)

### Performance Considerations

**Caching**:
- Repository results cached automatically
- Cache invalidation via `DistributedCache`
- Multi-server cache sync via database messenger

**Database Connection Pooling**:
- ADO.NET connection pooling enabled by default
- Configured in connection string

**N+1 Query Problem**:
- NPoco supports eager loading via `.FetchOneToMany()`
- Always profile queries in development

**Background Jobs**:
- Run on background threads (don't block web requests)
- Use `IRecurringBackgroundJob` for scheduled tasks
- Use `IDistributedBackgroundJob` for multi-server coordination

### Technical Debt (from TODO comments in .csproj and code)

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

### TRACE_SCOPES Feature
**Debug-only scope tracing** (Umbraco.Infrastructure.csproj:34-36):
```xml
<PropertyGroup Condition="'$(Configuration)' == 'Debug'">
  <DefineConstants>$(DefineConstants);TRACE_SCOPES</DefineConstants>
</PropertyGroup>
```
- Enables detailed scope logging in Debug builds
- Helps debug nested scope issues
- Performance impact - only use in development

---

## 12. EF Core DTO Migration Guide

When migrating a NPoco repository to EF Core, the DTO layer must be created first. This section covers DTOs, configurations, DbContext registration, provider customizers, and migration generation. Repository implementation is out of scope (handled by developers case-by-case).

### Quick Reference Table

| Artifact | Location |
|----------|----------|
| EF Core DTO | `Persistence/Dtos/EFCore/{Name}Dto.cs` |
| DTO Configuration | `Persistence/Dtos/EFCore/Configurations/{Name}DtoConfiguration.cs` |
| DbContext DbSets | `Persistence/EFCore/UmbracoDbContext.cs` |
| SQL Server Customizer | `Umbraco.Cms.Persistence.EFCore.SqlServer/DtoCustomization/` |
| SQLite Customizer | `Umbraco.Cms.Persistence.EFCore.Sqlite/` (collation, current-UTC defaults; see Step 4) |
| EF Core Migrations | Both provider projects' `Migrations/` folders |

### Step 1: Create the EF Core DTO

Create in `Persistence/Dtos/EFCore/{Name}Dto.cs`.

**Rules**:
- Namespace: `Umbraco.Cms.Infrastructure.Persistence.Dtos.EFCore`
- Must have `[EntityTypeConfiguration(typeof({Name}DtoConfiguration))]` attribute
- Define `TableName` constant referencing `Constants.DatabaseSchema.Tables.*`
- Define `PrimaryKeyColumnName` constant referencing `Constants.DatabaseSchema.Columns.*`
- Define additional column name constants as needed (used in configurations and customizers)
- Properties must map 1-1 with the NPoco DTO (same columns, same types)
- No NPoco attributes (`[Column]`, `[TableName]`, etc.) — clean properties only
- Add navigation properties for relationships (e.g., `List<ChildDto>`)
- Preserve any property logic from the NPoco DTO (e.g., null coalescing on `NodeDto.UserId`)

**Example** (`KeyValueDto.cs` — simple entity):
```csharp
using Microsoft.EntityFrameworkCore;
using Umbraco.Cms.Core;
using Umbraco.Cms.Infrastructure.Persistence.Dtos.EFCore.Configurations;

namespace Umbraco.Cms.Infrastructure.Persistence.Dtos.EFCore;

[EntityTypeConfiguration(typeof(KeyValueDtoConfiguration))]
public class KeyValueDto
{
    public const string TableName = Constants.DatabaseSchema.Tables.KeyValue;
    public const string PrimaryKeyColumnName = Constants.DatabaseSchema.Columns.PrimaryKeyNameKey;

    public required string Key { get; set; }
    public string? Value { get; set; }
    public DateTime UpdateDate { get; set; }
}
```

**Example** (`WebhookDto.cs` — entity with navigation properties):
```csharp
[EntityTypeConfiguration(typeof(WebhookDtoConfiguration))]
public sealed class WebhookDto
{
    public const string TableName = Constants.DatabaseSchema.Tables.Webhook;
    public const string PrimaryKeyColumnName = Constants.DatabaseSchema.Columns.PrimaryKeyNameId;

    public int Id { get; set; }
    public Guid Key { get; set; }
    public string? Name { get; set; }
    public string Url { get; set; } = string.Empty;
    public bool Enabled { get; set; }

    // Navigation properties for child/junction tables
    public List<Webhook2EventsDto> Webhook2Events { get; set; } = new();
    public List<Webhook2HeadersDto> Webhook2Headers { get; set; } = new();
}
```

**Example** (`Webhook2EventsDto.cs` — junction/child table with back-reference):
```csharp
[EntityTypeConfiguration(typeof(Webhook2EventsDtoConfiguration))]
public class Webhook2EventsDto
{
    public const string TableName = Constants.DatabaseSchema.Tables.Webhook2Events;
    internal const string WebhookIdColumnName = "webhookId";
    internal const string EventColumnName = "event";

    public int WebhookId { get; set; }
    public string Event { get; set; } = string.Empty;
    public WebhookDto? Webhook { get; set; } // back-reference for EF navigation
}
```

### Step 2: Create the Configuration

Create in `Persistence/Dtos/EFCore/Configurations/{Name}DtoConfiguration.cs`.

**Rules**:
- Namespace: `Umbraco.Cms.Infrastructure.Persistence.Dtos.EFCore.Configurations`
- One `IEntityTypeConfiguration<TDto>` per DTO
- `builder.ToTable(Dto.TableName)` and `builder.HasKey(...)` always required
- Every property mapped with `.HasColumnName()` matching the actual database column name
- Use `.HasMaxLength()`, `.IsRequired()`, `.ValueGeneratedOnAdd()` / `.ValueGeneratedNever()` as appropriate
- Index naming convention: `IX_{TableName}_{description}` via `.HasDatabaseName()`
- Indexes defined **WITHOUT** `.IncludeProperties()` — that is SQL Server-specific, goes in a customizer
- Composite keys: `builder.HasKey(x => new { x.Col1, x.Col2 }).HasName("PK_...")`
- Foreign keys: `.HasOne().WithMany().HasForeignKey().OnDelete()`
- Must replicate ALL indexes from the NPoco DTO attributes

**Example** (`KeyValueDtoConfiguration.cs` — simple):
```csharp
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Umbraco.Cms.Infrastructure.Persistence.Dtos.EFCore.Configurations;

public class KeyValueDtoConfiguration : IEntityTypeConfiguration<KeyValueDto>
{
    public void Configure(EntityTypeBuilder<KeyValueDto> builder)
    {
        builder.ToTable(KeyValueDto.TableName);
        builder.HasKey(x => x.Key);

        builder.Property(x => x.Key)
            .HasColumnName(KeyValueDto.PrimaryKeyColumnName)
            .HasMaxLength(256)
            .ValueGeneratedNever();

        builder.Property(x => x.Value)
            .HasColumnName("value");

        builder.Property(x => x.UpdateDate)
            .HasColumnName("updated");
    }
}
```

**Example** (`NodeDtoConfiguration.cs` — with indexes and comment for SQL Server customizer):
```csharp
// IX_umbracoNode_UniqueId
// Note: SQL Server included columns are added by SqlServerNodeDtoModelCustomizer.
builder.HasIndex(x => x.UniqueId)
    .IsUnique()
    .HasDatabaseName($"IX_{NodeDto.TableName}_UniqueId");

// Composite index
builder.HasIndex(x => new { x.ParentId, x.NodeObjectType })
    .HasDatabaseName($"IX_{NodeDto.TableName}_parentId_nodeObjectType");
```

**Example** (`WebhookDtoConfiguration.cs` — with foreign keys):
```csharp
builder
    .HasMany(x => x.Webhook2Events)
    .WithOne(x => x.Webhook)
    .HasForeignKey(x => x.WebhookId)
    .OnDelete(DeleteBehavior.Cascade);
```

### Step 3: Register in UmbracoDbContext

File: `Persistence/EFCore/UmbracoDbContext.cs`

**Rules**:
- **Only add DbSets for primary entity DTOs** that repositories query directly
- **Do NOT add DbSets for junction/reference tables** (e.g., `Webhook2EventsDto`, `Webhook2HeadersDto`) — these are discovered via navigation properties or accessed via `db.Set<T>()`
  - **Exception**: a junction table a repository bulk-deletes directly (`ExecuteDeleteAsync`) does get a DbSet, because that call needs one. The document repository does this for several of its junction tables.
- Pattern: `public required DbSet<FooDto> Foos { get; set; }`

**Example**:
```csharp
// YES — primary entity queried directly by repository
public required DbSet<WebhookDto> Webhooks { get; set; }
public required DbSet<KeyValueDto> KeyValue { get; set; }

// NO — junction table, discovered via WebhookDto.Webhook2Events navigation property
// Do NOT add: DbSet<Webhook2EventsDto>
```

### Step 4: Create Provider Customizers (if needed)

Only needed when the NPoco DTO has SQL Server-specific index features (included columns via `[IncludeColumns]`) or a current-UTC column default (see below).

**SQL Server**: Create `DtoCustomization/SqlServer{Name}DtoModelCustomizer.cs` in `Umbraco.Cms.Persistence.EFCore.SqlServer`.

**Rules**:
- Implement `IEFCoreModelCustomizer<TDto>` (defined in `Umbraco.Infrastructure/Persistence/EFCore/`)
- Re-declare the same index from the shared Configuration but add `.IncludeProperties()`
- Register in the provider's `UmbracoBuilderExtensions.cs` via `builder.AddEFCoreModelCustomizer<T>()`

**Example** (`SqlServerDocumentVersionDtoModelCustomizer.cs`):
```csharp
using Umbraco.Cms.Infrastructure.Persistence.Dtos.EFCore;
using Umbraco.Cms.Infrastructure.Persistence.EFCore;

namespace Umbraco.Cms.Persistence.EFCore.SqlServer.DtoCustomization;

public class SqlServerDocumentVersionDtoModelCustomizer : IEFCoreModelCustomizer<DocumentVersionDto>
{
    public void Customize(EntityTypeBuilder<DocumentVersionDto> builder)
    {
        builder
            .HasIndex(x => new { x.Id, x.Published })
            .HasDatabaseName($"IX_{DocumentVersionDto.TableName}_id_published")
            .IncludeProperties(x => new { x.TemplateId });
    }
}
```

**Registration** (in `Umbraco.Cms.Persistence.EFCore.SqlServer/UmbracoBuilderExtensions.cs`):
```csharp
private static void AddCustomizers(IUmbracoBuilder builder) =>
    builder.AddEFCoreModelCustomizer<SqlServerNodeDtoModelCustomizer>()
        .AddEFCoreModelCustomizer<SqlServerDocumentVersionDtoModelCustomizer>();
```

**SQLite collation**: SQLite string collation is handled automatically — no action required when adding new DTOs. `SqliteCollationModelCustomizer` (in `Umbraco.Cms.Persistence.EFCore.Sqlite`) applies `COLLATE NOCASE` to all string properties globally. This matches NPoco's `SqliteSyntaxProvider`, which creates ALL string columns as `TEXT COLLATE NOCASE` (case-insensitive), aligning with SQL Server's default `CI_AS` collation. EF Core's SQLite provider would otherwise default to plain `TEXT` (case-sensitive). See `Umbraco.Cms.Persistence.EFCore.Sqlite/CLAUDE.md` for details.

**Current-UTC column defaults** (`[Constraint(Default = SystemMethods.CurrentUTCDateTime)]` on the NPoco DTO): the shared Configuration declares `.HasDefaultValueSql("GETUTCDATE()")` and a SQLite customizer in `Umbraco.Cms.Persistence.EFCore.Sqlite` overrides that property with `.HasDefaultValueSql("CURRENT_TIMESTAMP")` (pattern: `SqliteContentVersionDtoModelCustomizer`, registered in that project's `UmbracoBuilderExtensions`). Never leave SQL Server SQL in a shared Configuration without the SQLite override.

**`bool` columns with a `true` default** (`[Constraint(Default = 1)]` on the NPoco DTO): `.HasDefaultValue(true)` on a non-nullable `bool` is safe. Since EF Core 8 the relational value generation convention sets the property's sentinel to `true` whenever the default value annotation is `true`, so `false` is always written explicitly instead of being left to the column default. That convention reads `HasDefaultValue` only: a `bool` configured with `.HasDefaultValueSql(...)` gets no sentinel, and a `false` value would then be omitted from the `INSERT` and overwritten by the database default. Use `HasDefaultValue` for literal bool defaults and add `.HasSentinel(...)` only when the default has to be SQL.

**SQL Server unique index filters**: also handled automatically. EF Core's SQL Server provider adds an `IS NOT NULL` filter by convention to unique indexes over nullable columns, which NPoco's `SqlServerSyntaxProvider` never creates. `SqlServerUniqueIndexFilterModelCustomizer` (in `Umbraco.Cms.Persistence.EFCore.SqlServer`) clears every filter that convention produced on Umbraco's own entity types, so a shared Configuration declares the unique index as-is and needs no `.HasFilter(null)`. A filter a Configuration sets explicitly with `.HasFilter(...)` is kept.

### Step 5: Generate EF Core Migrations

Migrations must be generated in **BOTH** provider projects. These migrations are **NO-OPs** (empty `Up`/`Down` methods) because NPoco creates the actual tables. They exist only to update the EF Core model snapshot.

**Prerequisite**: Complete Steps 1–3 before running migration commands. EF Core generates the snapshot from the live model — if the DTO is not yet registered via `DbSet<>` in `UmbracoDbContext` (Step 3), it will not appear in the snapshot and you won't know why.

**Commands** (run from repository root):
```bash
# SQL Server
dotnet ef migrations add %Name% -s src/Umbraco.Web.UI -p src/Umbraco.Cms.Persistence.EFCore.SqlServer -c UmbracoDbContext

# SQLite
dotnet ef migrations add %Name% -s src/Umbraco.Web.UI -p src/Umbraco.Cms.Persistence.EFCore.Sqlite -c UmbracoDbContext
```

**After generation**:
1. Open the generated migration files in both provider projects
2. **Delete all content** from the `Up()` and `Down()` methods (leave them empty)
3. Keep the `UmbracoDbContextModelSnapshot.cs` changes — these track the model state
4. Verify the snapshot: search `UmbracoDbContextModelSnapshot.cs` for the table name (e.g., `umbracoKeyValue`). If absent, EF Core did not discover the DTO — check the `[EntityTypeConfiguration]` attribute (Step 1) and the `DbSet<>` registration (Step 3)

**To remove the last migration** (if something went wrong):
```bash
dotnet ef migrations remove -s src/Umbraco.Web.UI -p src/Umbraco.Cms.Persistence.EFCore.SqlServer
dotnet ef migrations remove -s src/Umbraco.Web.UI -p src/Umbraco.Cms.Persistence.EFCore.Sqlite
```

**Prerequisites**: `src/Umbraco.Web.UI/appsettings.json` must have a valid connection string with the matching provider.

### Common Pitfalls

1. **Forgetting `[EntityTypeConfiguration]`** — EF Core won't discover the configuration, causing missing table errors
2. **Adding DbSets for junction tables** — causes duplicate tracking; only add for primary entities
3. **Using `.IncludeProperties()` in shared Configuration** — SQLite doesn't support included columns; put these in SQL Server customizer only
4. **Forgetting to clear `Up()`/`Down()`** — migration would try to create tables that NPoco already created
5. **Mismatched column names** — `.HasColumnName()` must exactly match the actual database column name, not the C# property name
6. **Missing indexes** — compare the NPoco DTO's `[Index]` attributes and replicate all of them in the Configuration
7. **Generating migration for only one provider** — always generate for BOTH SQL Server and SQLite
8. **Forgetting to register customizer** — if you create a SQL Server customizer, add it to `UmbracoBuilderExtensions.AddCustomizers()`
9. **SQLite collation** — NPoco creates all SQLite string columns as `TEXT COLLATE NOCASE` (case-insensitive), but EF Core's SQLite provider defaults to plain `TEXT` (case-sensitive). This is already handled automatically by `SqliteCollationModelCustomizer` — no per-DTO action needed. See `Umbraco.Cms.Persistence.EFCore.Sqlite/CLAUDE.md`

---

## Quick Reference

### Essential Commands
```bash
# Build
dotnet build src/Umbraco.Infrastructure

# Test Infrastructure
dotnet test --filter "FullyQualifiedName~Infrastructure"

# Format code
dotnet format src/Umbraco.Infrastructure

# Pack for NuGet
dotnet pack src/Umbraco.Infrastructure -c Release
```

### Key Dependencies
- **Umbraco.Core** - Interface contracts (only project dependency)
- **NPoco** - Database access
- **MailKit** - Email sending
- **Serilog** - Logging

### Important Files
- **Project file**: `src/Umbraco.Infrastructure/Umbraco.Infrastructure.csproj`
- **Scope Provider**: `src/Umbraco.Infrastructure/Scoping/ScopeProvider.cs`
- **Database Factory**: `src/Umbraco.Infrastructure/Persistence/UmbracoDatabaseFactory.cs`
- **Migration Executor**: `src/Umbraco.Infrastructure/Migrations/MigrationPlanExecutor.cs`
- **Content Search Service**: `src/Umbraco.Infrastructure/Services/Implement/ContentSearchService.cs`
- **User Repository**: `src/Umbraco.Infrastructure/Persistence/Repositories/Implement/UserRepository.cs`

### Critical Patterns
```csharp
// 1. Always use scopes for database operations
using (ICoreScope scope = ScopeProvider.CreateCoreScope())
{
    // Work
    scope.Complete(); // MUST call to commit
}

// 2. NPoco query building
Sql<ISqlContext> sql = Sql()
    .Select<ContentDto>()
    .From<ContentDto>()
    .Where<ContentDto>(x => x.NodeId == id);

// 3. Repository pattern
IContent? content = _contentRepository.Get(id);

// 4. Service pattern with notifications
var saving = new ContentSavingNotification(content, eventMessages);
if (_eventAggregator.PublishCancelable(saving))
    return Attempt.Fail(...); // Cancelled

_contentRepository.Save(content);

var saved = new ContentSavedNotification(content, eventMessages);
_eventAggregator.Publish(saved);
```

### Configuration
No appsettings in this library - all configuration from parent application (Umbraco.Web.UI):
- Connection strings
- Email settings
- Serilog configuration
- Background job schedules

### Getting Help
- **Core Docs**: `../Umbraco.Core/CLAUDE.md` (interface contracts)
- **Root Docs**: `/CLAUDE.md` (repository overview)
- **Official Docs**: https://docs.umbraco.com/umbraco-cms/reference/
