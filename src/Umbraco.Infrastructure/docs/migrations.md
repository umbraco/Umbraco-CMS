# Migrations

[← Umbraco.Infrastructure](../CLAUDE.md)

The custom migration framework: how migrations run, how to add one, and the edge cases that bite. Why the project uses its own framework is in [architecture.md](architecture.md#key-design-decisions).

## How Migrations Run

This project contains the migration framework but **migrations are NOT run via EF Core**. Migrations run at application startup via `MigrationPlanExecutor`.

To create a new migration:
1. Create class inheriting `AsyncMigrationBase` in `Migrations/Upgrade/`
2. Add to `UmbracoPlan` migration plan
3. Restart application - migration runs automatically

## When to Add a Migration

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
- All migrations use `AsyncMigrationBase`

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
