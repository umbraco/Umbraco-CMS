# Umbraco.Cms.Persistence.EFCore

[← Repository root](../../CLAUDE.md)

Entity Framework Core persistence layer for Umbraco CMS. This project provides EF Core integration including scoping, distributed locking, and migration infrastructure. It is a class library (NuGet package) that depends on Umbraco.Core and Umbraco.Infrastructure.

This project bridges EF Core with Umbraco's existing persistence infrastructure. It provides:

1. **UmbracoDbContext** - Base DbContext with automatic table prefix (`umbraco`) and provider-based configuration
2. **EF Core Scoping** - Integration with Umbraco's Unit of Work pattern (scopes)
3. **Distributed Locking** - SQL Server and SQLite locking mechanisms for EF Core contexts
4. **Migration Infrastructure** - Provider-agnostic migration execution

How EF Core and NPoco relate across the codebase is in [Persistence Layer - NPoco and EF Core](../../docs/architecture.md#persistence-layer---npoco-and-ef-core).

## Related Guides

| Project | Guide |
|---------|-------|
| SQL Server EF Core provider and migrations | [Umbraco.Cms.Persistence.EFCore.SqlServer](../Umbraco.Cms.Persistence.EFCore.SqlServer/CLAUDE.md) |
| SQLite EF Core provider and migrations | [Umbraco.Cms.Persistence.EFCore.Sqlite](../Umbraco.Cms.Persistence.EFCore.Sqlite/CLAUDE.md) |
| NPoco scoping that this integrates with | [Umbraco.Infrastructure](../Umbraco.Infrastructure/CLAUDE.md) |
| NPoco SQL Server provider | [Umbraco.Cms.Persistence.SqlServer](../Umbraco.Cms.Persistence.SqlServer/CLAUDE.md) |
| NPoco SQLite provider | [Umbraco.Cms.Persistence.Sqlite](../Umbraco.Cms.Persistence.Sqlite/CLAUDE.md) |

## Folder Structure

```
Umbraco.Cms.Persistence.EFCore/
├── Composition/
│   └── UmbracoEFCoreComposer.cs      # DI registration, OpenIddict setup
├── Extensions/
│   ├── DbContextExtensions.cs         # ExecuteScalarAsync, MigrateDatabaseAsync
│   └── UmbracoEFCoreServiceCollectionExtensions.cs  # AddUmbracoDbContext<T>
├── Locking/
│   ├── SqlServerEFCoreDistributedLockingMechanism.cs
│   └── SqliteEFCoreDistributedLockingMechanism.cs
├── Migrations/
│   ├── IMigrationProvider.cs          # Provider-specific migration execution
│   └── IMigrationProviderSetup.cs     # DbContext options setup per provider
├── Scoping/
│   ├── AmbientEFCoreScopeStack.cs     # AsyncLocal scope stack
│   ├── EFCoreScope.cs                 # Main scope implementation
│   ├── EFCoreDetachableScope.cs       # Detachable scope for Deploy
│   ├── EFCoreScopeProvider.cs         # Scope factory
│   ├── EFCoreScopeAccessor.cs         # Ambient scope accessor
│   └── I*.cs                          # Interfaces
├── Constants-ProviderNames.cs         # SQLite/SQLServer provider constants
├── EfCoreMigrationExecutor.cs         # Migration orchestrator
├── StringExtensions.cs                # Provider name comparison
└── UmbracoDbContext.cs                # Base DbContext
```

### Key Interfaces

| Interface | Purpose |
|-----------|---------|
| `IEfCoreScope<TDbContext>` | Scope contract with `ExecuteWithContextAsync` |
| `IEFCoreScopeProvider<TDbContext>` | Creates/manages scopes |
| `IEFCoreScopeAccessor<TDbContext>` | Access ambient scope |
| `IMigrationProvider` | Provider-specific migration execution |
| `IMigrationProviderSetup` | DbContext options setup per provider |
| `IDatabaseConfigurator` | Provider setup for any DbContext through `UseUmbracoDatabaseProvider`, without migrations |

## Key Design Decisions

1. **Generic DbContext Support** - All scoping/locking is generic (`<TDbContext>`) allowing custom contexts
2. **Parallel NPoco Coexistence** - Designed to work alongside existing NPoco persistence layer
3. **Provider Abstraction** - `IMigrationProvider` and `IMigrationProviderSetup` enable database-agnostic migrations
4. **OpenIddict Integration** - UmbracoDbContext automatically registers OpenIddict entity sets

## Database Providers

Provider-specific implementations live in separate projects: [Umbraco.Cms.Persistence.EFCore.SqlServer](../Umbraco.Cms.Persistence.EFCore.SqlServer/CLAUDE.md) (SQL Server provider and migrations) and [Umbraco.Cms.Persistence.EFCore.Sqlite](../Umbraco.Cms.Persistence.EFCore.Sqlite/CLAUDE.md) (SQLite provider and migrations).

Provider names (from `Constants.ProviderNames`):

```csharp
Constants.ProviderNames.SQLServer = "Microsoft.Data.SqlClient"
Constants.ProviderNames.SQLLite = "Microsoft.Data.Sqlite"
```

## Adding a Custom DbContext

Use `AddUmbracoDbContext<T>` to register with full scope integration:

```csharp
services.AddUmbracoDbContext<MyCustomDbContext>((provider, options, connectionString, providerName) =>
{
    options.UseOpenIddict(); // Optional
});
```

Registers: `IDbContextFactory<T>`, scope providers, accessors, and distributed locking

**Table naming**: All tables auto-prefixed with `umbraco` (see `UmbracoDbContext.cs:85-88`).

## Scoping

### Using EF Core Scopes

```csharp
using IEfCoreScope<UmbracoDbContext> scope = _scopeProvider.CreateScope();

await scope.ExecuteWithContextAsync<MyEntity>(async dbContext =>
{
    return await dbContext.MyEntities.FirstOrDefaultAsync(x => x.Id == id);
});

scope.Complete(); // Required to commit
```

### Scope Hierarchy

```
EFCoreScopeProvider<T>
    ├── Creates EFCoreScope<T> (normal scope)
    └── Creates EFCoreDetachableScope<T> (for Deploy scenarios)

EFCoreScope<T>
    ├── Manages DbContext lifecycle
    ├── Handles transactions (BeginTransaction/Commit/Rollback)
    ├── Integrates with parent NPoco IScope when nested
    └── Manages distributed locks via Locks property
```

### Ambient Scope Stack

Uses `AsyncLocal<ConcurrentStack<T>>` for thread-safe tracking. Scopes must be disposed in LIFO order (child before parent).

### Transaction Integration

When an EF Core scope is created inside an NPoco scope:
1. The EF Core scope reuses the parent's `DbTransaction`
2. Transaction commit/rollback is delegated to the parent scope
3. DbContext connects to the same connection as the parent

See `EFCoreScope.cs:158-180` for transaction initialization logic.

## Distributed Locking

**SQL Server**: Table-level locks with `REPEATABLEREAD` hint. Timeout via `SET LOCK_TIMEOUT`. Requires `ReadCommitted` or higher.

**SQLite**: Database-level locking (SQLite limitation). Read locks use snapshot isolation (WAL mode). Write locks are exclusive. Handles `SQLITE_BUSY/LOCKED` errors.

**Lock requirements**: Requires active scope, transaction, and minimum `ReadCommitted` isolation.

`SqlServerEFCoreDistributedLockingMechanism` uses `Lazy<IEFCoreScopeAccessor<T>>` to break a circular dependency.

The NPoco equivalents are described in the [SQL Server](../Umbraco.Cms.Persistence.SqlServer/CLAUDE.md#distributed-locking) and [SQLite](../Umbraco.Cms.Persistence.Sqlite/CLAUDE.md#distributed-locking) provider guides.

## EF Core Migrations

### How Migrations Execute

1. `UmbracoEFCoreComposer` registers `EfCoreMigrationExecutor`
2. Notification handler triggers on database creation
3. `EfCoreMigrationExecutor` finds correct `IMigrationProvider` by provider name
4. Provider executes via `dbContext.Database.Migrate()`

### Adding New Migrations

Create equivalent migrations in both the SqlServer and Sqlite provider projects using the commands below.

**Important**: Run from repository root with valid connection string in `src/Umbraco.Web.UI/appsettings.json`.

```bash
# Add migration (SQL Server)
dotnet ef migrations add %MigrationName% -s src/Umbraco.Web.UI -p src/Umbraco.Cms.Persistence.EFCore.SqlServer -c UmbracoDbContext

# Add migration (SQLite)
dotnet ef migrations add %MigrationName% -s src/Umbraco.Web.UI -p src/Umbraco.Cms.Persistence.EFCore.Sqlite -c UmbracoDbContext

# Remove last migration (SQL Server)
dotnet ef migrations remove -s src/Umbraco.Web.UI -p src/Umbraco.Cms.Persistence.EFCore.SqlServer

# Remove last migration (SQLite)
dotnet ef migrations remove -s src/Umbraco.Web.UI -p src/Umbraco.Cms.Persistence.EFCore.Sqlite

# Generate migration script
dotnet ef migrations script -s src/Umbraco.Web.UI -p src/Umbraco.Cms.Persistence.EFCore.SqlServer
```

Each provider guide lists its migration history and the named-migration switch to update: [SQL Server](../Umbraco.Cms.Persistence.EFCore.SqlServer/CLAUDE.md#migrations), [SQLite](../Umbraco.Cms.Persistence.EFCore.Sqlite/CLAUDE.md#migrations).

## Gotchas and Technical Debt

**StaticServiceProvider usage**: Fallback for design-time EF tooling (migrations) and startup edge cases when DI unavailable.

**OpenIddict integration**: `UmbracoEFCoreComposer` configures OpenIddict via `options.UseOpenIddict()` (see `Composition/UmbracoEFCoreComposer.cs:22-36`).

**Vulnerable dependency override**: Top-level dependency on `Microsoft.Extensions.Caching.Memory` overrides vulnerable EF Core transitive dependency (`.csproj:18-19`).

**InternalsVisibleTo**: `Umbraco.Tests.Integration` has access to internal types.

**Warning suppressions** (`.csproj:9-14`): `IDE0270` (null checks), `CS0108` (hiding members), `CS1998` (async/await).

**Detachable scope** (`EFCoreDetachableScope.cs:93-94`): TODO for Deploy integration, limited test coverage.
