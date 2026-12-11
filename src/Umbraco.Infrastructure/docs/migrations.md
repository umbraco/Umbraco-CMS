# Migrations

[← Umbraco.Infrastructure](../CLAUDE.md)

The custom migration framework: how migrations run, how to add one, and the edge cases that bite. Why the project uses its own framework is in [architecture.md](architecture.md#key-design-decisions).

## How Migrations Run

This project contains the migration framework but **migrations are NOT run via EF Core**. Migrations run at application startup via `MigrationPlanExecutor`.

To create a new migration:
1. Create class inheriting `MigrationBase` in `Migrations/Upgrade/`
2. Add to `UmbracoPlan` migration plan
3. Restart application - migration runs automatically

## When to Add a Migration

**Decision Points**:
1. Is this a schema change (tables, columns, indexes)?
2. Is this a data migration (update existing data)?
3. Which version does this target?

**Workflow**:
1. **Create Migration Class** in `Migrations/Upgrade/V{Version}/`
   - Inherit from `MigrationBase` (schema) or `AsyncMigrationBase` (data)
   - Implement `Migrate()` method
2. **Add to UmbracoPlan** in `Migrations/Upgrade/UmbracoPlan.cs`
   - Specify dependencies (runs after which migrations?)
3. **Test Migration**:
   - Integration test with database
   - Test upgrade from previous version
4. **Document Breaking Changes** (if any)

## Migration Edge Cases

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
- Use `AsyncMigrationBase` for long-running operations

### Schema-seeding migrations must assign the same fixed keys as a clean install

- A migration that adds built-in schema entities (media/content/member types, property types,
  property groups, data types, etc.) must set each entity's `Key` explicitly to the **same Guid**
  used for that entity in `Migrations/Install/DatabaseDataCreator.cs`.
- If you don't set `Key`, `EntityBase.Key` lazily generates a **random `Guid.NewGuid()`** — so every
  upgraded site (and every environment) ends up with a **different** key, none of which match a clean
  install. Umbraco Deploy / uSync key their schema artifacts by `Key`, so this shows up as spurious
  "the key changed" schema diffs across environments (see issue #23337).
- Keep the Guids in **one place** (a shared `Constants` value referenced by both `DatabaseDataCreator`
  and the migration) so they cannot drift.

**Minor and patch migrations MUST be forward-compatible**:
- With `Umbraco:CMS:Runtime:MigrationBehavior` set to `RollingUpgrade` (or including `IgnoreUnknown`), an earlier version of the same major keeps running against a database a newer version has already migrated, for example during a deployment slot swap.
- So within a major, a migration may add to the schema and data (new tables, nullable or defaulted columns, new rows), but must not rename, remove or reshape anything an earlier version of that major reads. Breaking that makes the earlier version fail at runtime when it queries the changed table or data, not at boot.
- Changes that aren't forward-compatible (renames, removals, data format changes such as rewriting stored configuration) belong in a major version, which isn't deployed as a rolling upgrade.
