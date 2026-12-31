# Cache Seeding

[← Umbraco.PublishedCache.HybridCache](../CLAUDE.md)

Seed settings are listed in [Configuration](../CLAUDE.md#configuration).

## Seed Key Providers

| Provider | Purpose | Config Setting |
|----------|---------|----------------|
| `ContentTypeSeedKeyProvider` | Seeds specific content types | N/A |
| `DocumentBreadthFirstKeyProvider` | Seeds top-level content first | `DocumentBreadthFirstSeedCount` |
| `MediaBreadthFirstKeyProvider` | Seeds top-level media first | `MediaBreadthFirstSeedCount` |

## DocumentBreadthFirstKeyProvider (lines 28-82)

Breadth-first traversal that:
1. Gets root content keys
2. Filters to only published content (any culture)
3. Traverses children breadth-first until seed count reached
4. Only includes content with published ancestor path

## SeedingNotificationHandler (lines 27-38)

Runs on `UmbracoApplicationStartingNotification`:
- Skips during Install or Upgrade (when maintenance page shown)
- Calls `DocumentCacheService.SeedAsync()` then `MediaCacheService.SeedAsync()`

## Seed Process (DocumentCacheService.SeedAsync lines 205-264)

1. Collect seed keys from all `IDocumentSeedKeyProvider` instances
2. Process in batches of `DocumentSeedBatchSize`
3. Check if key already in cache via `ExistsAsync()`
4. Batch fetch uncached keys from database
5. Set in cache with seed entry options
