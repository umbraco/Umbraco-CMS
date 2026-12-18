# Indexes

[← Umbraco.Examine.Lucene](../CLAUDE.md)

The Umbraco index classes, how index storage is chosen, the per-index configuration, the diagnostics shown in the backoffice and the field names the indexes write.

## UmbracoExamineIndex (UmbracoExamineIndex.cs)

Base class for all Umbraco indexes. Key features:

**Runtime State Check** (lines 84-95):
```csharp
protected bool CanInitialize()
{
    var canInit = _runtimeState.Level == RuntimeLevel.Run;
    // Logs warning once if runtime not ready
}
```
Prevents indexing during install/upgrade.

**Special Field Transformations** (lines 130-152):
- `__Path` field - Enables descendant queries via path matching
- `__Icon` field - Preserves icon for display

**Raw Field Storage** (lines 101-118):
Fields prefixed with `__Raw_` are stored as `StoredField` (not analyzed), used for returning exact values.

## UmbracoContentIndex (UmbracoContentIndex.cs)

Handles content and media indexing with validation and cascade deletes.

**Cascade Delete** (lines 128-157):
When content deleted, automatically finds and removes all descendants:
```csharp
var descendantPath = $@"\-1\,*{nodeId}\,*";
var rawQuery = $"{UmbracoExamineFieldNames.IndexPathFieldName}:{descendantPath}";
```

**Validation Groups** (lines 66-116):
- `Valid` - Index normally
- `Failed` - Skip (invalid data)
- `Filtered` - Delete from index (moved to recycle bin)

## DeliveryApiContentIndex (DeliveryApiContentIndex.cs)

Specialized index for Delivery API with culture support.

**Key Differences** (lines 20-34):
- `ApplySpecialValueTransformations = false` - No path/icon transformations
- `PublishedValuesOnly = false` - Handles via populator
- `EnableDefaultEventHandler = false` - Custom event handling

**Composite IDs** (lines 118-128):
Index IDs can be composite: `"1234|da-DK"` (content ID + culture) or simple: `"1234"`.

## Directory Factories

### Configuration Options (IndexCreatorSettings.LuceneDirectoryFactory)

- `Default` - FileSystemDirectoryFactory (standard filesystem storage)
- `TempFileSystemDirectoryFactory` - UmbracoTempEnvFileSystemDirectoryFactory (store in `%TEMP%/ExamineIndexes`)
- `SyncedTempFileSystemDirectoryFactory` - SyncedFileSystemDirectoryFactory (temp with sync to persistent)

### UmbracoTempEnvFileSystemDirectoryFactory (lines 20-34)

Creates unique temp path using site name + application identifier hash:
```csharp
var hashString = hostingEnvironment.SiteName + "::" + applicationIdentifier.GetApplicationUniqueIdentifier();
var cachePath = Path.Combine(Path.GetTempPath(), "ExamineIndexes", appDomainHash);
```

**Purpose**: Prevents index collisions when same app moves between workers in load-balanced scenarios.

### ConfigurationEnabledDirectoryFactory (lines 34-62)

Selector that creates appropriate factory based on `IndexCreatorSettings.LuceneDirectoryFactory` config value.

---

## Index Configuration

### ConfigureIndexOptions (DependencyInjection/ConfigureIndexOptions.cs)

Configures per-index options via `IConfigureNamedOptions<LuceneDirectoryIndexOptions>`.

**Per-Index Settings** (lines 39-61):

| Index | Analyzer | Validator |
|-------|----------|-----------|
| InternalIndex | CultureInvariantWhitespaceAnalyzer | ContentValueSetValidator |
| ExternalIndex | StandardAnalyzer | PublishedContentValueSetValidator |
| MembersIndex | CultureInvariantWhitespaceAnalyzer | MemberValueSetValidator |
| DeliveryApiContentIndex | StandardAnalyzer | None (populator handles) |

**Global Settings** (lines 63-70):
- `UnlockIndex = true` - Always unlock on startup
- Snapshot deletion policy when using SyncedTempFileSystemDirectoryFactory

---

## Index Diagnostics

### LuceneIndexDiagnostics (LuceneIndexDiagnostics.cs)

Provides health checks and metadata for backoffice examine dashboard.

**Health Check** (lines 41-45):
```csharp
public Attempt<string?> IsHealthy()
{
    var isHealthy = Index.IsHealthy(out Exception? indexError);
    return isHealthy ? Attempt<string?>.Succeed() : Attempt.Fail(indexError?.Message);
}
```

**Metadata** (lines 51-92):
- CommitCount, DefaultAnalyzer, LuceneDirectory type
- LuceneIndexFolder (relative path)
- DirectoryFactory and IndexDeletionPolicy types

### UmbracoExamineIndexDiagnostics (UmbracoExamineIndexDiagnostics.cs)

Extends base with Umbraco-specific metadata (lines 23-48):
- EnableDefaultEventHandler
- PublishedValuesOnly
- Validator settings (IncludeItemTypes, ExcludeItemTypes, etc.)

## Index Field Names

Key fields from `UmbracoExamineFieldNames` (defined in Umbraco.Core):
- `__Path` - Content path for descendant queries
- `__Icon` - Content icon
- `__Raw_*` - Raw stored values (not analyzed)
- `__Key` - Content GUID
- `__NodeTypeAlias` - Content type alias
- `__IndexType` - `content`, `media`, or `member`

