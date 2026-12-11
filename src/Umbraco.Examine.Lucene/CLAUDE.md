# Umbraco.Examine.Lucene

[← Repository root](../../CLAUDE.md)

Full-text search provider for Umbraco CMS using Examine and Lucene.NET. Provides content, media, member, and Delivery API indexing with configurable directory factories and index diagnostics.

**Project Type**: Class Library (NuGet package)
**Target Framework**: net10.0
**Package ID**: Umbraco.Cms.Examine.Lucene
**Namespace**: Umbraco.Cms.Infrastructure.Examine
**Dependencies**: Umbraco.Infrastructure, Examine (Lucene.NET wrapper)

This project provides Lucene-based full-text search capabilities for Umbraco:

1. **Index Types** - Content, Media, Member, and Delivery API indexes
2. **Directory Factories** - Configurable index storage (filesystem, temp, synced)
3. **Index Diagnostics** - Health checks and metadata for backoffice
4. **Backoffice Search** - Unified search across content tree with permissions

---

## Docs

| Doc | Covers |
|---|---|
| [docs/indexes.md](docs/indexes.md) | `UmbracoExamineIndex`, `UmbracoContentIndex`, `DeliveryApiContentIndex`, directory factories, `ConfigureIndexOptions`, index diagnostics, index field names |
| [docs/backoffice-search.md](docs/backoffice-search.md) | `BackOfficeExamineSearcher`: boosting, wildcards, entity type routing, Lucene query escaping, user start node filtering |

## Read Before Acting

| Before you... | Read |
|---|---|
| Change how an index is configured, stored or validated | [docs/indexes.md](docs/indexes.md) |
| Change backoffice search queries or permissions filtering | [docs/backoffice-search.md](docs/backoffice-search.md) |
| Change which fields an index writes | [Index Field Names](docs/indexes.md#index-field-names) |

---

## Folder Structure

```
Umbraco.Examine.Lucene/
├── DependencyInjection/
│   ├── ConfigureIndexOptions.cs       # Per-index configuration (77 lines)
│   └── UmbracoBuilderExtensions.cs    # AddExamineIndexes() registration (64 lines)
├── Extensions/
│   └── ExamineExtensions.cs           # Lucene query parsing, health check
├── AddExamineComposer.cs              # Auto-registration via IComposer
├── BackOfficeExamineSearcher.cs       # Unified backoffice search (532 lines)
├── ConfigurationEnabledDirectoryFactory.cs  # Directory factory selector
├── DeliveryApiContentIndex.cs         # Headless API index with culture support
├── LuceneIndexDiagnostics.cs          # Base diagnostics implementation
├── LuceneIndexDiagnosticsFactory.cs   # Diagnostics factory
├── LuceneRAMDirectoryFactory.cs       # In-memory directory for testing
├── NoPrefixSimpleFsLockFactory.cs     # Lock factory without prefix
├── UmbracoApplicationRoot.cs          # Application root path provider
├── UmbracoContentIndex.cs             # Content/media index (158 lines)
├── UmbracoExamineIndex.cs             # Base index class (153 lines)
├── UmbracoExamineIndexDiagnostics.cs  # Extended diagnostics
├── UmbracoLockFactory.cs              # Lock factory wrapper
├── UmbracoMemberIndex.cs              # Member index
└── UmbracoTempEnvFileSystemDirectoryFactory.cs  # Temp directory factory
```

## Index Hierarchy

```
LuceneIndex (Examine)
    └── UmbracoExamineIndex (base for all Umbraco indexes)
            ├── UmbracoContentIndex (content + media)
            ├── UmbracoMemberIndex (members)
            └── DeliveryApiContentIndex (headless API)
```

---

## Built-in Indexes (Constants.UmbracoIndexes)

| Index Name | Type | Purpose |
|------------|------|---------|
| `InternalIndex` | UmbracoContentIndex | Backoffice search (all content) |
| `ExternalIndex` | UmbracoContentIndex | Frontend published content |
| `MembersIndex` | UmbracoMemberIndex | Member search |
| `DeliveryApiContentIndex` | DeliveryApiContentIndex | Headless API content |

**Note:** See [ConfigureIndexOptions](docs/indexes.md#configureindexoptions-dependencyinjectionconfigureindexoptionscs) for per-index analyzer and validator configuration.

---

## Project-Specific Notes

### Auto-Registration

`AddExamineComposer` (lines 10-14) automatically registers all Examine services:
```csharp
builder
    .AddExamine()
    .AddExamineIndexes();
```

### Service Registrations (UmbracoBuilderExtensions.cs)

Key services registered (lines 18-62): `IBackOfficeExamineSearcher`, `IIndexDiagnosticsFactory`, `IApplicationRoot`, `ILockFactory`, plus all 4 indexes with `ConfigurationEnabledDirectoryFactory`.

### Known Technical Debt

1. **Warning Suppression** (`.csproj:10-14`): `CS0618` - Uses obsolete members in Examine/Lucene.NET

2. **TODO: Raw Query Support** (`BackOfficeExamineSearcher.cs:71-76`):
   ```csharp
   // TODO: WE should try to allow passing in a lucene raw query, however we will still need to do some manual string
   // manipulation for things like start paths, member types, etc...
   ```

3. **TODO: Query Parsing** (`ExamineExtensions.cs:21-22`):
   ```csharp
   // TODO: I'd assume there would be a more strict way to parse the query but not that i can find yet
   ```

---

## Quick Reference

**Index Names** (Constants.UmbracoIndexes):
- `InternalIndexName` = "InternalIndex"
- `ExternalIndexName` = "ExternalIndex"
- `MembersIndexName` = "MembersIndex"
- `DeliveryApiContentIndexName` = "DeliveryApiContentIndex"

**Key Interfaces**:
- `IUmbracoIndex` - Marker for Umbraco indexes
- `IUmbracoContentIndex` - Content index marker
- `IBackOfficeExamineSearcher` - Backoffice search service
- `IIndexDiagnostics` - Health/metadata for dashboard

**Dependencies**:
- `Umbraco.Infrastructure` - Core services, index populators
- `Umbraco.Core` - Field names, constants, interfaces
- `Examine` (NuGet) - Lucene.NET abstraction
