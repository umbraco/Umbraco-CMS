# Architecture

[← Umbraco.PublishedCache.HybridCache](../CLAUDE.md)

## Project Purpose

This project implements the published content cache using Microsoft's HybridCache pattern:

1. **Multi-Level Caching** - L1 (in-memory) + L2 (optional distributed cache like Redis)
2. **Cache Seeding** - Pre-populates cache on startup with frequently accessed content
3. **MessagePack Serialization** - Fast binary serialization with LZ4 compression
4. **Notification-Based Invalidation** - Automatic cache updates on content changes
5. **Draft/Published Separation** - Separate cache entries for draft and published content

## Folder Structure

```
Umbraco.PublishedCache.HybridCache/
├── DependencyInjection/
│   └── UmbracoBuilderExtensions.cs        # AddUmbracoHybridCache() registration (90 lines)
├── Extensions/
│   └── HybridCacheExtensions.cs           # ExistsAsync extension method
├── Factories/
│   ├── CacheNodeFactory.cs                # Creates ContentCacheNode from IContent
│   ├── ICacheNodeFactory.cs
│   ├── IPublishedContentFactory.cs
│   └── PublishedContentFactory.cs         # Creates IPublishedContent from cache
├── NotificationHandlers/
│   ├── CacheRefreshingNotificationHandler.cs   # Content/media change handler (120 lines)
│   ├── HybridCacheStartupNotificationHandler.cs
│   ├── SeedingNotificationHandler.cs      # Startup seeding (39 lines)
│   └── SerializerTypeCacheRefresherNotificationHandler.cs  # Clears the serializer factory's type snapshot on every server
├── Persistence/
│   ├── ContentSourceDto.cs                # DTO for database queries
│   ├── DatabaseCacheRepository.cs         # NPoco database access (891 lines)
│   └── IDatabaseCacheRepository.cs
├── SeedKeyProviders/
│   ├── BreadthFirstKeyProvider.cs         # Base breadth-first traversal
│   ├── Document/
│   │   ├── ContentTypeSeedKeyProvider.cs  # Seeds by content type
│   │   └── DocumentBreadthFirstKeyProvider.cs  # Seeds top-level content (83 lines)
│   └── Media/
│       └── MediaBreadthFirstKeyProvider.cs
├── Serialization/
│   ├── ContentCacheDataModel.cs           # Serializable cache model
│   ├── HybridCacheSerializer.cs           # MessagePack serializer (40 lines)
│   ├── IContentCacheDataSerializer.cs     # Nested data serializer interface
│   ├── JsonContentNestedDataSerializer.cs # JSON serializer option
│   ├── MsgPackContentNestedDataSerializer.cs  # MessagePack serializer option
│   └── LazyCompressedString.cs            # Lazy LZ4 compression
├── Services/
│   ├── DocumentCacheService.cs            # Content caching service (372 lines)
│   ├── MediaCacheService.cs               # Media caching service
│   ├── MemberCacheService.cs              # Maps members (not cached, see below)
│   └── DomainCacheService.cs              # Domain caching service
├── CacheManager.cs                        # ICacheManager facade (27 lines)
├── ContentCacheNode.cs                    # Cache entry model (24 lines)
├── ContentData.cs                         # Content data container
├── ContentNode.cs                         # Content node representation
├── DatabaseCacheRebuilder.cs              # Full cache rebuild
├── DocumentCache.cs                       # IPublishedContentCache impl (58 lines)
├── MediaCache.cs                          # IPublishedMediaCache impl
├── MemberCache.cs                         # IPublishedMemberCache impl
├── DomainCache.cs                         # IDomainCache impl
└── PublishedContent.cs                    # IPublishedContent impl
```

Members are mapped, not cached: see [Members Are Mapped, Not Cached](../CLAUDE.md#members-are-mapped-not-cached).

## Cache Architecture

```
Request → DocumentCache (IPublishedContentCache)
              ↓
         DocumentCacheService
              ↓
    ┌─────────────────────────┐
    │     HybridCache         │
    │  ┌───────┐  ┌────────┐  │
    │  │  L1   │  │   L2   │  │
    │  │Memory │→ │ Redis  │  │
    │  └───────┘  └────────┘  │
    └─────────────────────────┘
              ↓ (cache miss)
    DatabaseCacheRepository
              ↓
    cmsContentNu table
```

### Cache Flow

```
GetByIdAsync(id) → GetByKeyAsync(key) → GetNodeAsync(key, preview)
    → HybridCache.GetOrCreateAsync()
        → DatabaseCacheRepository.GetContentSourceAsync() [on miss]
    → PublishedContentFactory.ToIPublishedContent()
    → CreateModel(IPublishedModelFactory)
```

## Key Components

### HybridCache Configuration (UmbracoBuilderExtensions.cs)

**Registration** (lines 30-36):
```csharp
builder.Services.AddHybridCache(options =>
{
    // Default 100MB max payload (configurable)
    options.MaximumPayloadBytes = 1024 * 1024 * 100;
}).AddSerializer<ContentCacheNode, HybridCacheSerializer>();
```

**Key Services Registered** (lines 38-52):
- `IPublishedContentCache` → `DocumentCache`
- `IPublishedMediaCache` → `MediaCache`
- `IPublishedMemberCache` → `MemberCache`
- `IDomainCache` → `DomainCache`
- `IDocumentCacheService` → `DocumentCacheService`
- `IMediaCacheService` → `MediaCacheService`
- `ICacheManager` → `CacheManager`

### DocumentCacheService (Services/DocumentCacheService.cs)

Core caching logic for content.

**GetNodeAsync** (lines 110-155):
1. Check in-memory `_publishedContentCache` dictionary
2. Call `HybridCache.GetOrCreateAsync()` with database fallback
3. Verify published ancestor path exists
4. Convert `ContentCacheNode` to `IPublishedContent`

**Cache Key Format** (line 326):
```csharp
private static string GetCacheKey(Guid key, bool preview)
    => preview ? $"{key}+draft" : $"{key}";
```

**Cache Entry Options** (lines 275-287):
- Seed entries use `SeedCacheDuration` from `CacheSettings`
- Regular entries use `LocalCacheDuration` and `RemoteCacheDuration`
- Preview/draft entries always use regular (non-seed) durations

### ContentCacheNode (ContentCacheNode.cs)

Immutable cache entry model (marked `[ImmutableObject(true)]` for HybridCache performance):
- `Id`, `Key`, `SortOrder`, `CreateDate`, `CreatorId`
- `ContentTypeId`, `IsDraft`
- `ContentData? Data` - Property values, culture data, URL segments

### HybridCacheSerializer (Serialization/HybridCacheSerializer.cs)

MessagePack serialization with LZ4 compression:
```csharp
_options = defaultOptions
    .WithCompression(MessagePackCompression.Lz4BlockArray)
    .WithSecurity(MessagePackSecurity.UntrustedData);
```

## Key Interfaces

| Interface | Implementation | Purpose |
|-----------|----------------|---------|
| `IPublishedContentCache` | DocumentCache | Content retrieval |
| `IPublishedMediaCache` | MediaCache | Media retrieval |
| `IDocumentCacheService` | DocumentCacheService | Cache operations |
| `IDatabaseCacheRepository` | DatabaseCacheRepository | Database access |
| `ICacheNodeFactory` | CacheNodeFactory | Cache node creation |

## Related Projects

| Project | Relationship |
|---------|--------------|
| `Umbraco.Core` | Interfaces (IPublishedContentCache, etc.) |
| `Umbraco.Infrastructure` | Services, repositories, NPoco |
| Microsoft.Extensions.Caching.Hybrid | HybridCache implementation |
