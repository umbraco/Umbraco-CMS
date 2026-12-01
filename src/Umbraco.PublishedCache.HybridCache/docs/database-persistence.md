# Database Persistence

[← Umbraco.PublishedCache.HybridCache](../CLAUDE.md)

## DatabaseCacheRepository (891 lines)

NPoco-based repository for `cmsContentNu` table.

**Key Methods**:
- `GetContentSourceAsync(Guid key, bool preview)` - Single content fetch
- `GetContentSourcesAsync(IEnumerable<Guid> keys)` - Batch fetch
- `RefreshContentAsync(ContentCacheNode, PublishedState)` - Insert/update cache
- `Rebuild()` - Full cache rebuild by content type

The rebuild covers documents and media only: see [Members Are Mapped, Not Cached](../CLAUDE.md#members-are-mapped-not-cached).

**SQL Templates** (lines 575-748):
Uses `SqlContext.Templates` for cached SQL generation with optimized joins across:
- `umbracoNode`, `umbracoContent`, `cmsDocument`, `umbracoContentVersion`
- `cmsDocumentVersion`, `cmsContentNu`

## Serialization Options (NuCacheSettings.NuCacheSerializerType)

| Type | Serializer |
|------|------------|
| `JSON` | JsonContentNestedDataSerializer |
| `MessagePack` | MsgPackContentNestedDataSerializer |
