# Umbraco.PublishedCache.HybridCache

[← Repository root](../../CLAUDE.md)

Published content caching layer for Umbraco CMS using Microsoft's HybridCache (in-memory + optional distributed cache). Provides high-performance content delivery with cache seeding, serialization, and notification-based invalidation.

**Project Type**: Class Library (NuGet package)
**Target Framework**: net10.0
**Package ID**: Umbraco.Cms.PublishedCache.HybridCache
**Namespace**: Umbraco.Cms.Infrastructure.HybridCache
**Dependencies**: Umbraco.Core, Umbraco.Infrastructure, Microsoft.Extensions.Caching.Hybrid, MessagePack, K4os.Compression.LZ4

---

## Read Before Acting

| Before you... | Read or use |
|---|---|
| Change how content is read from or written to the cache | [docs/architecture.md](docs/architecture.md) |
| Change seeding, seed key providers or seed settings | [docs/seeding.md](docs/seeding.md) |
| Change what invalidates the cache, or touch content type, media type or data type refreshers | [docs/invalidation.md](docs/invalidation.md) |
| Change the `cmsContentNu` queries, the rebuild, or the nested data serializers | [docs/database-persistence.md](docs/database-persistence.md) |
| Change the converted-content (L0) cache, or investigate memory growth | [docs/in-memory-cache.md](docs/in-memory-cache.md) |
| Write an integration test that touches caching or cache refreshers | [tests/Umbraco.Tests.Integration/CLAUDE.md](../../tests/Umbraco.Tests.Integration/CLAUDE.md) |
| Change a public type, constructor, method or interface | [/docs/breaking-changes.md](../../docs/breaking-changes.md) |

---

## Rules

### Members Are Mapped, Not Cached

`IPublishedMemberCache` is the odd one out: it does not use HybridCache or `cmsContentNu` at all.
`MemberCache.Get(IMember)` goes to `MemberCacheService.Get`, which calls
`IPublishedContentFactory.ToPublishedMember` to map the supplied `IMember` entity on the fly. `IPublishedMember`
exposes the underlying `IMember`, which cannot be reconstructed from a cache row, so the entity is required
regardless — there is nothing a cached row could save. Nothing reads member rows, and the rebuild does not write
them.

Consequence for anything touching the rebuild: its arms are documents, media and elements - never members. A site upgraded
from a version that did write member rows keeps them until its next *full* rebuild, which clears the whole table.

### Draft vs Published Caching

- **Draft cache key**: `"{key}+draft"`
- **Published cache key**: `"{key}"`
- Each stored separately to avoid cross-contamination
- Draft entries never use seed durations

### Published Ancestor Path Check (DocumentCacheService.cs lines 131-135)

Before returning cached content, verifies ancestor path is published via `_publishStatusQueryService.HasPublishedAncestorPath()`. Returns null if parent unpublished.

### Serializer Type Snapshot Is Cleared on Every Server

The nested data serializer factory keeps a snapshot of content type and media type definitions that must be cleared whenever a type changes, on every server. Which handler clears it where is in [Serializer content type snapshot](docs/invalidation.md#serializer-content-type-snapshot).

### Experimental API Warning

HybridCache API is experimental (suppressed with `#pragma warning disable EXTEXP0018`).

---

## Configuration

### Cache Settings (CacheSettings)

Key configuration options:
- `DocumentBreadthFirstSeedCount` - Number of documents to seed
- `MediaBreadthFirstSeedCount` - Number of media items to seed
- `DocumentSeedBatchSize` - Batch size for seeding
- `Entry.Document.SeedCacheDuration` - Duration for seeded entries
- `Entry.Document.LocalCacheDuration` - L1 cache duration
- `Entry.Document.RemoteCacheDuration` - L2 cache duration

### Configuration Keys

```json
{
  "Umbraco": {
    "CMS": {
      "Cache": {
        "DocumentBreadthFirstSeedCount": 100,
        "MediaBreadthFirstSeedCount": 50,
        "DocumentSeedBatchSize": 100,
        "Entry": {
          "Document": {
            "SeedCacheDuration": "04:00:00",
            "LocalCacheDuration": "00:05:00",
            "RemoteCacheDuration": "01:00:00"
          }
        }
      }
    }
  }
}
```

The L0 cache maximums (`MaximumLocalCacheItems`) are described in [In-Memory Content Cache](docs/in-memory-cache.md).

---

## Known Technical Debt

1. **Warnings Disabled** (`.csproj:10-12`): `TreatWarningsAsErrors=false`
2. **Property Value Null Handling** (`PropertyData.cs:25, 37`): Cannot be null, needs fallback decision
3. **Routing Cache TODO** (`ContentCacheDataModel.cs:26`): Remove when routing cache implemented
4. **SQL Template Limitations** (`DatabaseCacheRepository.cs:612, 688, 737`): Can't use templates with certain joins
5. **Serializer Refactor** (`DatabaseCacheRepository.cs:481`): Standardize to ContentTypeId only
6. **String Interning** (`MsgPackContentNestedDataSerializer.cs:29`): Intern alias strings during deserialization
7. **V18 Interface Cleanup** (`IDatabaseCacheRepository.cs:24, 48`): Remove default implementations

## InternalsVisibleTo

Test projects with access to internal types:
- `Umbraco.Tests`
- `Umbraco.Tests.Common`
- `Umbraco.Tests.UnitTests`
- `Umbraco.Tests.Integration`
- `DynamicProxyGenAssembly2` (for mocking)

---

## Docs

| Doc | Covers |
|---|---|
| [docs/architecture.md](docs/architecture.md) | Purpose, folder structure, cache tiers, registration, `DocumentCacheService`, `ContentCacheNode`, serializer, cache flow, key interfaces |
| [docs/seeding.md](docs/seeding.md) | Seed key providers, breadth-first seeding, startup seeding, the seed process |
| [docs/invalidation.md](docs/invalidation.md) | Notifications handled, serializer type snapshot, content refresh, cache tags |
| [docs/database-persistence.md](docs/database-persistence.md) | `DatabaseCacheRepository`, SQL templates, nested data serializer options |
| [docs/in-memory-cache.md](docs/in-memory-cache.md) | The L0 converted-content cache, bounded mode package, memory observability |
