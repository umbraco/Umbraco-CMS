# Repositories and Services

[← Umbraco.Infrastructure](../CLAUDE.md)

Naming, code patterns, error handling, edge cases and step-by-step workflows for repositories, factories and the services implemented in this project. Scope behaviour is in [scoping.md](scoping.md); batching `WHERE IN` queries is in [sql-parameter-limit.md](sql-parameter-limit.md).

## Naming Patterns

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
- Only services with genuine Infrastructure dependencies live here (search, packaging, webhooks, log viewing); the `RepositoryService`-based domain services (`ContentService`, `MediaService`, …) live in `Umbraco.Core/Services/` — see [Architecture: Core Architectural Decisions](../../../docs/architecture.md#core-architectural-decisions)

## Layer Responsibilities

**Repository Layer** (Persistence/Repositories/Implement/):
- 47 repository implementations
- All inherit from `EntityRepositoryBase<TId, TEntity>`
- Repositories do NOT fire notifications (services do)

**Service Layer** (Services/Implement/):
- 16 service implementations
- Services fire notifications before/after operations
- Services manage scopes (not repositories)
- Example: `ContentSearchService`, `PackagingService`, `WebhookFiringService` — the Infrastructure-dependent services; the main domain services (`ContentService`, `MediaService`, …) live in `Umbraco.Core/Services/`

## Critical Patterns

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

## Error Handling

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

### Critical Logging Points
1. **Migration failures** - Logged in `MigrationPlanExecutor.cs`
2. **Database connection errors** - Logged in `UmbracoDatabaseFactory.cs`
3. **Repository exceptions** - Logged in `EntityRepositoryBase`
4. **Background job failures** - Logged in `RecurringBackgroundJobHostedService.cs`

## Repository Edge Cases

**Cache Invalidation**:
- Repository CRUD operations invalidate cache automatically
- Bulk operations may not invalidate correctly
- Repositories fire cache refreshers via `DistributedCache`

**NPoco Lazy Loading**:
- Relationships must be loaded within scope
- Accessing lazy-loaded properties outside scope throws
- Use `.FetchOneToMany()` to eager load

## When to Add a New Repository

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

## When to Add a New Service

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

## Code Smells to Watch For

1. **Forgetting `scope.Complete()`** - Transaction silently rolls back
2. **Nested scopes without awareness** - Only innermost scope controls commit
3. **Lazy loading outside scope** - NPoco relationships must load within scope
4. **Large migrations** - Split into multiple steps if > 1000 lines
5. **Repository logic in services** - Keep repos thin, logic in services
6. **Unbatched `WHERE IN` on user-sized collections** - See [Avoiding the SQL Server 2100-parameter limit](sql-parameter-limit.md)

## Common Pitfalls
1. **Forgetting `scope.Complete()`** - Transaction rolls back silently
2. **Repository logic in services** - Keep repos focused on data access
3. **Missing cache invalidation** - Repositories auto-invalidate, but custom queries may not
4. **Missing notifications** - Services must fire notifications
5. **Eager loading outside scope** - NPoco relationships must load within scope
6. **Large migrations** - Chunk data migrations for performance
