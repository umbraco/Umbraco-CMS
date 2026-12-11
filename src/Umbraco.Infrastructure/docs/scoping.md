# Scoping

[← Umbraco.Infrastructure](../CLAUDE.md)

How scopes (unit of work) are used and where they go wrong. The contract side is in [Core: Scoping Pattern](../../Umbraco.Core/docs/patterns.md#scoping-pattern-unit-of-work).

## Scope Usage

**Scope Usage** (required for all database operations):
```csharp
using (ICoreScope scope = ScopeProvider.CreateCoreScope())
{
    // Database operations here
    scope.Complete(); // MUST call to commit
}
```
In `async` members use `await using` instead — see [Core: Scoping Pattern](../../Umbraco.Core/docs/patterns.md#scoping-pattern-unit-of-work).

## Scope Error Handling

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

## Scope Edge Cases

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

## TRACE_SCOPES Feature

**Debug-only scope tracing** (Umbraco.Infrastructure.csproj:34-36):
```xml
<PropertyGroup Condition="'$(Configuration)' == 'Debug'">
  <DefineConstants>$(DefineConstants);TRACE_SCOPES</DefineConstants>
</PropertyGroup>
```
- Enables detailed scope logging in Debug builds
- Helps debug nested scope issues
- Performance impact - only use in development
