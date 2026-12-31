# Cache Invalidation

[← Umbraco.PublishedCache.HybridCache](../CLAUDE.md)

Cache refreshers themselves are defined in Core: see [Umbraco.Core](../../Umbraco.Core/CLAUDE.md).

## CacheRefreshingNotificationHandler (120 lines)

Handles 8 notification types:

| Notification | Action |
|--------------|--------|
| `ContentRefreshNotification` | `RefreshContentAsync()` |
| `ContentDeletedNotification` | `DeleteItemAsync()` for each |
| `MediaRefreshNotification` | `RefreshMediaAsync()` |
| `MediaDeletedNotification` | `DeleteItemAsync()` for each |
| `ContentTypeRefreshedNotification` | Clear type cache, `Rebuild()` |
| `ContentTypeDeletedNotification` | Clear type cache |
| `MediaTypeRefreshedNotification` | Clear type cache, `Rebuild()` |
| `MediaTypeDeletedNotification` | Clear type cache |

## Serializer content type snapshot

`MsgPackContentNestedDataSerializerFactory` reads the content type and media type definitions once and keeps them,
with the serializers and compression lookups derived from them, in a snapshot that `ClearTypeCache()` replaces.
It must be cleared whenever a type changes, on every server:

| Notification | Handler | Runs on |
|--------------|---------|---------|
| `ContentTypeRefreshedNotification`, `MediaTypeRefreshedNotification`, and the deleted variants | `CacheRefreshingNotificationHandler` (clears before any rebuild) | the server that saved the type |
| `ContentTypeChangedNotification`, `MediaTypeChangedNotification` | `DeferredCacheRebuildNotificationHandler` (post-commit) | the server that saved the type |
| `RebuildMemoryCacheByContentTypeAsync` (called by the content type and data type cache refreshers and by the deferred rebuild) | `DocumentCacheService`, `MediaCacheService`, `ElementCacheService` (clear before the entries are evicted, so their reload sees the new definitions) | every server |
| `ContentTypeCacheRefresherNotification`, `DataTypeCacheRefresherNotification` (property types carry their data type's editor alias and storage type) | `SerializerTypeCacheRefresherNotificationHandler` | every server |

## RefreshContentAsync (DocumentCacheService.cs lines 300-324)

1. Creates draft cache node from `IContent`
2. Persists to `cmsContentNu` table
3. If publishing: creates published node and persists
4. If unpublishing: clears published cache entry

## Cache Tags (line 331)

All content uses tag `Constants.Cache.Tags.Content` for bulk invalidation:
```csharp
await _hybridCache.RemoveByTagAsync(Constants.Cache.Tags.Content, cancellationToken);
```
