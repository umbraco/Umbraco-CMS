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

### Serialized formats are shared between versions

During a rolling upgrade ([rolling upgrades](../../../docs/rolling-upgrades.md)), earlier and newer releases of the same major read and write the same L2 entries and `cmsContentNu` rows.

- **L2** (`HybridCacheSerializer`) uses MessagePack's contractless resolver, so the format follows `ContentCacheNode`'s **member names**. Cache keys (`{key}`, `{key}+draft`) carry no version.
- **`cmsContentNu`**:
  - The MessagePack serializer follows the `[DataMember(Order = n)]` **positions** on `ContentCacheDataModel` and `PropertyData`.
  - The JSON serializer follows their `[JsonPropertyName]` short names.

In a minor or patch:

- Only append members, with a new `Order` after the last one and an unused short name.
- Never rename, remove, reorder or retype a member, or reuse an `Order` or short name.
- Never change what a cached value means (for example a property editor's cached value format) without keying the entries apart.

The `Umbraco.Web.PublishedCache.NuCache.Serializer` key-value marker is a rebuild trigger. If two versions expect different values, each rebuilds on every boot, so don't change it within a major.
