# Umbraco.Cms.Persistence.EFCore.Sqlite

[← Repository root](../../CLAUDE.md)

SQLite-specific EF Core provider for Umbraco CMS. Contains SQLite migrations and provider setup for the EF Core persistence layer. It is a class library (NuGet package) that depends on Umbraco.Cms.Persistence.EFCore.

This is a thin provider project that implements SQLite-specific functionality for the EF Core persistence layer:

1. **Migration Provider** - Executes SQLite-specific migrations
2. **Migration Provider Setup** - Configures DbContext to use SQLite (incl. transient-error retry)
3. **Migrations** - SQLite-specific migration files for OpenIddict tables
4. **Retrying Execution Strategy** - Retries transient SQLite lock errors on EF Core operations

## Related Guides

| Project | Guide |
|---------|-------|
| Parent: interfaces, base DbContext, scoping, migration commands | [Umbraco.Cms.Persistence.EFCore](../Umbraco.Cms.Persistence.EFCore/CLAUDE.md) |
| Sibling: SQL Server equivalent | [Umbraco.Cms.Persistence.EFCore.SqlServer](../Umbraco.Cms.Persistence.EFCore.SqlServer/CLAUDE.md) |
| NPoco SQLite provider (syntax, type mapping, locking) | [Umbraco.Cms.Persistence.Sqlite](../Umbraco.Cms.Persistence.Sqlite/CLAUDE.md) |

For EF Core migration commands, see [EF Core Migrations](../Umbraco.Cms.Persistence.EFCore/CLAUDE.md#ef-core-migrations) in the parent guide (substitute `-p src/Umbraco.Cms.Persistence.EFCore.Sqlite`).

## Folder Structure

```
Umbraco.Cms.Persistence.EFCore.Sqlite/
├── Migrations/
│   ├── 20230622183638_InitialCreate.cs          # No-op (NPoco creates tables)
│   ├── 20230807123456_AddOpenIddict.cs          # OpenIddict tables
│   ├── 20240403141051_UpdateOpenIddictToV5.cs   # OpenIddict v5 schema
│   ├── 20251006140958_UpdateOpenIddictToV7.cs   # OpenIddict v7 (no-op for SQLite)
│   ├── 20261216120001_AddOpenIddictTokenCreationDateIndex.cs   # Token CreationDate index for pruning
│   └── UmbracoDbContextModelSnapshot.cs         # Current model state
├── EFCoreSqliteComposer.cs                       # DI registration
├── SqliteMigrationProvider.cs                    # IMigrationProvider impl
├── SqliteMigrationProviderSetup.cs               # IMigrationProviderSetup impl
└── SqliteRetryingExecutionStrategy.cs            # IExecutionStrategy for transient lock errors
```

### Relationship with Parent Project

This project extends `Umbraco.Cms.Persistence.EFCore`:

- Implements `IMigrationProvider` interface defined in parent
- Implements `IMigrationProviderSetup` interface defined in parent
- Uses `UmbracoDbContext` from parent project
- Provider name: `Microsoft.Data.Sqlite` (from `Constants.ProviderNames.SQLLite`)

## Key Components

### EFCoreSqliteComposer (line 10-14)

Registers `IMigrationProvider` and `IMigrationProviderSetup` for SQLite.

### SqliteMigrationProvider

- `MigrateAsync(EFCoreMigration)` - Runs specific named migration
- `MigrateAllAsync()` - Runs all pending migrations
- **Critical**: Cannot run `MigrateAllAsync` when transaction is active (line 26-29)

### SqliteMigrationProviderSetup (line 11-14)

Configures `DbContextOptionsBuilder` with `UseSqlite`, the migrations assembly, and the
`SqliteRetryingExecutionStrategy` (see below). Invoked from
`UmbracoDbContext.ConfigureOptions` for every `UmbracoDbContext` instance, so all EF Core
access to the Umbraco database (including OpenIddict's token store) inherits the retry.

### SqliteRetryingExecutionStrategy

Custom `Microsoft.EntityFrameworkCore.Storage.ExecutionStrategy` that retries on transient
SQLite errors (`SQLITE_BUSY`, `SQLITE_LOCKED`) using `SqliteExceptionExtensions.IsBusyOrLocked`
from the parent project. Defaults inherit `ExecutionStrategy.DefaultMaxRetryCount` (6) and
`ExecutionStrategy.DefaultMaxDelay` (30s), giving a ~56-second retry budget — see the class's
XML doc for the rationale and the unattended-upgrade escape hatch for very long migrations.
Added to resolve issue #22939 (OpenIddict token reads failing during long migrations).

## Migrations

### Migration History

| Migration | Date | Purpose |
|-----------|------|---------|
| `InitialCreate` | 2023-06-22 | No-op - NPoco creates base tables |
| `AddOpenIddict` | 2023-08-07 | Creates OpenIddict tables (Applications, Tokens, Authorizations, Scopes) |
| `UpdateOpenIddictToV5` | 2024-04-03 | Schema updates for OpenIddict v5 |
| `UpdateOpenIddictToV7` | 2025-10-06 | No-op for SQLite (no schema changes needed) |
| `AddOpenIddictTokenCreationDateIndex` | 2026-12-16 | Adds an index on Token.CreationDate for the prune query |

### OpenIddict Tables Created

All tables prefixed with `umbraco`:
- `umbracoOpenIddictApplications` - OAuth client applications
- `umbracoOpenIddictAuthorizations` - User authorizations
- `umbracoOpenIddictScopes` - OAuth scopes
- `umbracoOpenIddictTokens` - Access/refresh tokens

### SQLite-Specific Notes

- **TEXT column type** - SQLite uses TEXT for all strings (no varchar)
- **InitialCreate is no-op** - NPoco creates base tables, EF Core manages OpenIddict only
- **v7 migration is no-op** - SQLite didn't require schema changes that SQL Server needed

### Adding New Migrations

1. Configure SQLite connection string in `src/Umbraco.Web.UI/appsettings.json`
2. Run migration command from repository root (see [EF Core Migrations](../Umbraco.Cms.Persistence.EFCore/CLAUDE.md#ef-core-migrations))
3. **Critical**: Also add equivalent migration to [Umbraco.Cms.Persistence.EFCore.SqlServer](../Umbraco.Cms.Persistence.EFCore.SqlServer/CLAUDE.md#adding-new-migrations)
4. Update `SqliteMigrationProvider.GetMigrationType()` switch (line 34-42) if adding named migrations

### Named Migration Mapping

`SqliteMigrationProvider.GetMigrationType()` (line 34-42) maps `EFCoreMigration` enum to migration types. When adding named migrations, update both the parent project's enum and this switch.

### Auto-Generated Files

`UmbracoDbContextModelSnapshot.cs` is regenerated by EF Core - do not edit manually.
