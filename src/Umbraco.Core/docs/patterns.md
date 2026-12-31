# Core Patterns and Conventions

[← Umbraco.Core](../CLAUDE.md)

The patterns that Core contracts are built around: services, notifications, composers, the entity hierarchy, scopes, property editors and cache refreshers.

## Service Layer Pattern

Services follow a consistent structure:

```csharp
// Interface defines contract (in Umbraco.Core)
public interface IContentService
{
    IContent? GetById(Guid key);
    Task<Attempt<IContent?, ContentEditingOperationStatus>> CreateAsync(...);
}

// Implementation lives in Umbraco.Core/Services/ (see docs/architecture.md)
// Service operations return Attempt<T, TStatus> for typed results
```

**Key conventions**:
- Interfaces in Umbraco.Core; most service implementations live in Umbraco.Core/Services/ too, moving to Umbraco.Infrastructure only when a concrete dependency requires it (see [Architecture: Core Architectural Decisions](../../../docs/architecture.md#core-architectural-decisions))
- Use `Attempt<TResult, TStatus>` for operations that can fail with specific reasons
- OperationStatus enums provide detailed failure reasons
- Services are registered via DI in builder extensions

## Notification System (Event Handling)

Umbraco uses a notification pattern instead of traditional events:

```csharp
// 1. Define notification (implements INotification)
public class ContentSavedNotification : INotification
{
    public IEnumerable<IContent> SavedEntities { get; }
}

// 2. Create handler
public class MyNotificationHandler : INotificationHandler<ContentSavedNotification>
{
    public void Handle(ContentSavedNotification notification)
    {
        // React to content being saved
    }
}

// 3. Add to appropriate builder extensions
builder.AddNotificationHandler<ContentSavedNotification, MyNotificationHandler>();
```

**Notification types**:
- `*SavingNotification` - Before save (cancellable via `ICancelableNotification`)
- `*SavedNotification` - After save
- `*DeletingNotification` / `*DeletedNotification`
- `*MovingNotification` / `*MovedNotification`

**Key interface**: `IEventAggregator` - publishes notifications to handlers

### Durable handlers vs. distributed-cache-only publishers

A handler that only implements `INotificationHandler<T>` / `INotificationAsyncHandler<T>`
is **silently skipped** when the notification is dispatched through a publisher restricted to
distributed-cache handlers — i.e. `ScopedNotificationPublisher<IDistributedCacheNotificationHandler>`.
Umbraco Deploy installs exactly such a publisher on its restore/import scopes, and `EventAggregator`
filters handlers with `.Where(x => x is TNotificationHandler)`.

The filter applies to cancelable notifications (`*SavingNotification`, `*DeletingNotification`) too:
they are published immediately, before the operation, to the publisher's handler type only. So a
distributed-cache handler can still read data before the change and cancel the operation in these scopes.
The obsolete `publishCancelableNotificationOnScopeExit` constructor parameter defers them to scope exit
instead, where they can't cancel and their handlers read data after the change.

If a handler must run for **every** change — especially durable database writes that back the
in-memory cache — implement `IDistributedCacheNotificationHandler` (sync) or
`IDistributedCacheAsyncNotificationHandler<T>` (async) instead. These derive from the plain handler
interfaces, so the handler still fires on normal publishes *and* survives the distributed-cache-only
filter. No DI change is needed — filtering is by resolved instance type.

When you do this, ensure the handler is safe in the extra scopes it now runs in. Do not gate a write that
follows a local content commit on server role: the elected `Subscriber` role can be held by any instance,
including one serving the backoffice (see `DocumentUrlService.SkipDatabaseWrites()` for the split).

## Composer Pattern (DI Registration)

Composers register services and configure the application, this is to make the system easily extendible by package developers and implementors.
Internally we only use this for temporary service registration for use in short lived code, for example migrations:

```csharp
public class MyComposer : IComposer
{
    public void Compose(IUmbracoBuilder builder)
    {
        // Register services
        builder.Services.AddSingleton<IMyService, MyService>();

        // Add to collections
        builder.PropertyEditors().Add<MyPropertyEditor>();

        // Register notification handlers
        builder.AddNotificationHandler<ContentSavedNotification, MyHandler>();
    }
}
```

**Composer ordering**:
- `[ComposeBefore(typeof(OtherComposer))]`
- `[ComposeAfter(typeof(OtherComposer))]`
- `[Weight(100)]` - lower runs first

## Entity and Content Model Hierarchy

```
IEntity                     - Base: Id, Key, CreateDate, UpdateDate
  └─ IUmbracoEntity        - Adds: Name, CreatorId, ParentId, Path, Level, SortOrder
      └─ ITreeEntity       - Tree structure support
          └─ IContentBase  - Adds: Properties, ContentType, CultureInfos
              ├─ IContent  - Documents (publishable)
              ├─ IMedia    - Media items
              └─ IMember   - Members
```

**Key interfaces**:
- `IContentBase` - Common base for all content items (properties, cultures)
- `IContent` - Documents with publishing workflow
- `IContentType`, `IMediaType`, `IMemberType` - Define structure
- `IProperty` - Individual property on content
- `IPropertyType` - Property definition on content type

## Scoping Pattern (Unit of Work)

```csharp
public class MyService
{
    private readonly ICoreScopeProvider _scopeProvider;

    public void DoWork()
    {
        using ICoreScope scope = _scopeProvider.CreateCoreScope();

        // Do database work
        // Access repositories

        scope.Complete(); // Commit transaction
    }

    public async Task DoWorkAsync()
    {
        await using ICoreScope scope = _scopeProvider.CreateCoreScope();

        // Do database work
        // Access repositories

        scope.Complete(); // Commit transaction
    }
}
```

**Key points**:
- Scopes manage transactions and cache lifetime
- Must call `scope.Complete()` to commit
- In `async` members, dispose scopes with `await using`: the outermost scope then publishes its scoped notifications asynchronously. A plain `using` still compiles and works, but blocks the thread on every async notification handler
- Scopes can be nested (innermost controls transaction)
- `RepositoryCacheMode` controls caching behavior

The Infrastructure implementation of scopes, and its edge cases, is described in [Infrastructure: Scoping](../../Umbraco.Infrastructure/docs/scoping.md).

## Property Editors

Property editors define how data is edited and stored:

```csharp
public class MyPropertyEditor : IDataEditor
{
    public string Alias => "My.PropertyEditor";

    public IDataValueEditor GetValueEditor()
    {
        return new MyDataValueEditor();
    }

    public IConfigurationEditor GetConfigurationEditor()
    {
        return new MyConfigurationEditor();
    }
}
```

**Key interfaces**:
- `IDataEditor` - Property editor registration
- `IDataValueEditor` - Value editing and conversion
- `IPropertyIndexValueFactory` - Search indexing
- `IPropertyValueConverter` - Convert stored values to typed values

## Cache Refreshers (Distributed Cache)

For multi-server deployments, cache refreshers synchronize cache:

```csharp
public class MyEntityCacheRefresher : CacheRefresherBase<MyEntityCacheRefresher>
{
    public override Guid RefresherUniqueId => new Guid("...");
    public override string Name => "My Entity Cache Refresher";

    public override void RefreshAll()
    {
        // Clear all cache
    }

    public override void Refresh(int id)
    {
        // Clear cache for specific entity
    }
}
```

**Payloads are a wire contract between versions.** During a rolling upgrade, servers on an earlier release of the same major process the instructions a newer release writes, and the other way round ([rolling upgrades](../../../docs/rolling-upgrades.md)).

How `CacheInstructionService` handles an instruction it can't execute:

- **Refresher not registered on the receiving server:** the instruction is skipped, with one warning per refresher. That's correct, because a server without the refresher has none of the caches it looks after.
- **Payload that doesn't deserialize there:** the service uses the refresher's `IJsonCacheRefresher.GetRefreshAllPayload()` instead, so nothing goes stale. If the refresher returns `null`, the instruction is skipped and logged as an error.
- Payloads use `IJsonSerializer`, which is System.Text.Json with camelCase names and **enums as strings**. Unknown properties are ignored, but an unknown enum name (for example a new `TreeChangeTypes` flag) fails.
- Either way, the rest of the batch is still processed.

A refresh-all fallback is costly, a full content cache refresh for example, so it's a safety net, not a licence to change payloads. In a minor or patch:

- Only add optional payload properties.
- Never remove, rename or retype a property.
- Never send a new enum value in an existing property.
- Never change a `RefresherUniqueId` or switch an existing refresher's refresh method.
- A JSON refresher with a payload that can express "refresh everything" should override `GetRefreshAllPayload()`. `ContentCacheRefresher`, `MediaCacheRefresher` and `DomainCacheRefresher` do.

## Architecture Principles

1. **Separation of Concerns**: Core defines contracts, Infrastructure implements them
2. **Interface-First**: Always define interfaces before implementations
3. **Notification Pattern**: Use notifications instead of events for extensibility
4. **Attempt Pattern**: Return typed results with operation status
5. **Composer Pattern**: Use composers for DI registration and configuration
6. **Scoping**: Use scopes for unit of work and transaction management
7. **No Direct Database Access**: Core has no repositories implementations
8. **Culture Variance**: Full support for multi-language content
9. **Extensibility**: Everything is designed to be extended or replaced
