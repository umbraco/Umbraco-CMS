# Umbraco.Infrastructure

[← Repository root](../../CLAUDE.md)

Implementation layer for Umbraco CMS, providing concrete implementations of all Core interfaces. Handles database access (NPoco), caching, background jobs, migrations, email (MailKit), and logging (Serilog). Search indexing (Examine) now lives entirely in `Umbraco.Cms.Search.Provider.Examine` — this project has no Examine dependency.

**Project**: `Umbraco.Infrastructure`
**Type**: .NET Library
**Files**: 1,006 C# files implementing Core contracts

Contracts live in [Umbraco.Core](../Umbraco.Core/CLAUDE.md). Which services are implemented here and which in Core is decided in [Architecture: Core Architectural Decisions](../../docs/architecture.md#core-architectural-decisions).

---

## Avoiding the SQL Server 2100-parameter limit

SQL Server caps a single statement at 2100 parameters. A `WHERE IN` built from a collection whose size is driven by user data throws `SqlException` 8003 on large customer installs that nobody hit in dev.

- Batch with `ids.InGroupsOf(Constants.Sql.MaxParameterCount)` or `Database.FetchByGroups(...)` whenever the collection size is user-driven — all nodes of a type, a product of two scaling dimensions (documents × languages), or a configuration-tunable batch size.
- New public APIs that take a collection and feed it into a query batch internally, even if no current caller is large.
- Never throw on oversize input as a substitute for batching. If unsure, batch.

Helpers, safe patterns and the full decision rule: [docs/sql-parameter-limit.md](docs/sql-parameter-limit.md).

---

## Rules

- **Always complete scopes.** Every database operation runs inside a scope, and a scope that is not completed rolls back silently. See [docs/scoping.md](docs/scoping.md).
- **Services fire notifications and manage scopes; repositories do neither.** See [Layer Responsibilities](docs/repositories-and-services.md#layer-responsibilities).
- **Never build SQL by string concatenation.** Use the NPoco `Sql<ISqlContext>` builder. See [docs/security.md](docs/security.md#data-access-security).
- **Schema-seeding migrations assign the same fixed keys as a clean install.** See [Schema-seeding migrations](docs/migrations.md#schema-seeding-migrations-must-assign-the-same-fixed-keys-as-a-clean-install).
- **Migrations are one-way.** There is no rollback. See [Migration Edge Cases](docs/migrations.md#migration-edge-cases).

---

## Read Before Acting

| Before you... | Read |
|---|---|
| Build a `WHERE IN` from a collection whose size depends on data | [docs/sql-parameter-limit.md](docs/sql-parameter-limit.md) |
| Add or change a repository, DTO, mapper or factory | [docs/repositories-and-services.md](docs/repositories-and-services.md#when-to-add-a-new-repository) |
| Add a service, or decide whether it belongs here or in Core | [Architecture: Core Architectural Decisions](../../docs/architecture.md#core-architectural-decisions), then [When to Add a New Service](docs/repositories-and-services.md#when-to-add-a-new-service) |
| Write or change a migration | [docs/migrations.md](docs/migrations.md) |
| Migrate an NPoco repository to EF Core, or add an EF Core DTO | [docs/ef-core-dto-migration.md](docs/ef-core-dto-migration.md), then the `umb-ef-core-empty-migration` skill to generate the migrations |
| Write an EF Core LINQ query | [EF Core LINQ](docs/repositories-and-services.md#ef-core-linq) |
| Nest scopes, use scopes in async or parallel code, or debug scope issues | [docs/scoping.md](docs/scoping.md) |
| Touch identity stores, passwords, SQL generation or secrets | [docs/security.md](docs/security.md) |
| Add a background job, or work on email, search or logging | [docs/integrations-and-performance.md](docs/integrations-and-performance.md) |
| Change a public type, constructor, method or interface | [docs/breaking-changes.md](../../docs/breaking-changes.md) |
| Run or write Infrastructure tests, or open a PR | [docs/build-and-test.md](docs/build-and-test.md) |

---

## Docs

| Doc | Covers |
|---|---|
| [docs/architecture.md](docs/architecture.md) | Target framework, key technologies, project structure, dependencies, design patterns and decisions, known limitations, technical debt |
| [docs/repositories-and-services.md](docs/repositories-and-services.md) | Naming, layer responsibilities, critical code patterns, EF Core LINQ rules, error handling, repository edge cases, adding repositories and services, pitfalls |
| [docs/scoping.md](docs/scoping.md) | Scope usage, error handling, nested and async scopes, SQLite lock contention, `TRACE_SCOPES` |
| [docs/migrations.md](docs/migrations.md) | How migrations run, adding a migration, rollback, dependencies, data migrations, fixed keys for schema seeding |
| [docs/ef-core-dto-migration.md](docs/ef-core-dto-migration.md) | EF Core DTOs, configurations, `UmbracoDbContext` registration, provider customizers, no-op snapshot migrations, pitfalls |
| [docs/sql-parameter-limit.md](docs/sql-parameter-limit.md) | The 2100-parameter limit: constant, helpers, safe patterns, decision rule |
| [docs/security.md](docs/security.md) | Input validation, SQL injection, identity stores, passwords, secrets, dependency checks |
| [docs/integrations-and-performance.md](docs/integrations-and-performance.md) | Email, Serilog, background jobs, configuration, performance |
| [docs/build-and-test.md](docs/build-and-test.md) | Project commands, environment setup, test locations and filters, quality gates |

---

## Important Files

- **Project file**: `src/Umbraco.Infrastructure/Umbraco.Infrastructure.csproj`
- **Scope Provider**: `src/Umbraco.Infrastructure/Scoping/ScopeProvider.cs`
- **Database Factory**: `src/Umbraco.Infrastructure/Persistence/UmbracoDatabaseFactory.cs`
- **Migration Executor**: `src/Umbraco.Infrastructure/Migrations/MigrationPlanExecutor.cs`
- **Content Search Service**: `src/Umbraco.Infrastructure/Services/Implement/ContentSearchService.cs`
- **User Repository**: `src/Umbraco.Infrastructure/Persistence/Repositories/Implement/UserRepository.cs`

## Related

- [Umbraco.Core](../Umbraco.Core/CLAUDE.md) - interface contracts
- Official docs: https://docs.umbraco.com/umbraco-cms/reference/
