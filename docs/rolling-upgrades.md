# Rolling-Upgrade Compatibility

[← Repository root](../CLAUDE.md)

Binary compatibility ([Avoiding Breaking Changes](breaking-changes.md)) protects code that compiles against Umbraco. Rolling upgrades also need **runtime** compatibility with shared state. With `Umbraco:CMS:Runtime:MigrationBehavior` set to `RollingUpgrade`, an earlier release of the same major keeps running against the database, cache instructions, L2 cache, cookies and browser sessions of a newer one, for example during a deployment slot swap or a rollback by swapping back.

## Expand, never contract

This applies to any change that ships in a minor or patch (anything except the `X.0.0` of a new major):

- **Old reads new**: an earlier release must work with whatever this change writes to shared state.
- **New reads old**: this change must work with rows and messages the earlier release keeps writing in the old shape after the migration ran. New columns stay at their defaults, and new tables aren't maintained.
- **Round trips are harmless**: an earlier release saving data this change wrote mustn't break it.
- Removing, renaming and reshaping waits for the next major. Leave a `// TODO (V{next-major}): ...` at the compatibility code.

Flag a change for discussion if it does any of these:

- Drops or renames a table or column, or tightens nullability, types or constraints.
- Rewrites stored data into a new format.
- Writes new enum values that earlier releases parse.
- Changes an existing cache refresher's payload, ID or refresh method.
- Changes `ContentCacheNode`, `ContentCacheDataModel` or `PropertyData` other than by appending members.
- Changes a rebuild marker in `umbracoKeyValue`.
- Changes a distributed job's period.
- Changes lock order.
- Changes Data Protection purposes, cookies, claims or the backoffice OpenIddict application.
- Breaks the Management API for an already-loaded backoffice client.

## Distributed background jobs

- Only instances with the `Single` or `SchedulingPublisher` role run distributed jobs.
- `DistributedJobService.EnsureJobsAsync` runs the first time an instance holds that role. It adds the jobs that version registers and updates their periods. It **keeps** rows for jobs it doesn't register, because another release sharing the database may register them.
- `TryTakeRunnableAsync` only claims jobs registered on that instance. So an earlier release holding the role leaves a newer release's new job alone instead of blocking it, and adding a job in a minor is safe.
- **A changed period still flips** between the two releases' values on each restart, so don't change a job's period within a major.
- Rows for jobs that are removed or renamed are never deleted automatically. If that matters, delete them with a migration in the next major.

## Area details

- Migrations: [Infrastructure: migrations](../src/Umbraco.Infrastructure/docs/migrations.md)
- Cache refresher payloads: [Core: cache refreshers](../src/Umbraco.Core/docs/patterns.md#cache-refreshers-distributed-cache)
- Serialized cache formats: [HybridCache: database persistence](../src/Umbraco.PublishedCache.HybridCache/docs/database-persistence.md#serialized-formats-are-shared-between-versions)
- Management API and the backoffice OpenIddict application: [Management API: runtime compatibility](../src/Umbraco.Cms.Api.Management/docs/versioning.md#runtime-compatibility-across-releases)
- Reviewing a PR for these: the `umb-review` skill
