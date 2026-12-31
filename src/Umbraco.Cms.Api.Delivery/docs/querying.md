# Querying

[← Umbraco.Cms.Api.Delivery](../CLAUDE.md)

## Query System Architecture

Content querying flows through handlers registered in DI:

1. **Selectors** (`fetch` parameter): `ancestors:id`, `children:id`, `descendants:id`
2. **Filters** (`filter[]` parameter): `contentType:alias`, `name:value`, `createDate>2024-01-01`
3. **Sorts** (`sort[]` parameter): `name:asc`, `createDate:desc`, `level:asc`

```csharp
// Services/ApiContentQueryService.cs:91-96
ISelectorHandler? selectorHandler = _selectorHandlers.FirstOrDefault(h => h.CanHandle(fetch));
return selectorHandler?.BuildSelectorOption(fetch);
```

## Empty Query Results

Query service returns empty results (not errors) for invalid options:

```csharp
// Services/ApiContentQueryService.cs:54-78
// Invalid selector/filter/sort returns fail status with empty result
return Attempt.FailWithStatus(ApiContentQueryOperationStatus.SelectorOptionNotFound, emptyResult);
```

## Start Item Fallback

When no `fetch` parameter provided, uses start item or all content:

```csharp
// Services/ApiContentQueryService.cs:99-112
if (_requestStartItemProviderAccessor.TryGetValue(out IRequestStartItemProvider? requestStartItemProvider))
{
    IPublishedContent? startItem = requestStartItemProvider.GetStartItem();
    // Use descendants of start item
}
return _apiContentQueryProvider.AllContentSelectorOption(); // Fallback to all
```

## Search

**Umbraco Search abstractions** (via a project reference to `Umbraco.Cms.Search.Core`):
- `IContentIndexHandler` implementations in `Indexing/` describe fields; `ISystemContentIndexHandler` marks the built-in ones (`Indexing/Selectors`, `Indexing/Filters`, `Indexing/Sorts`) so `DeliveryApiContentIndexer` (`Indexing/`) skips them, as they're already covered by the index's system fields
- Selector/Filter/Sort handlers build provider-agnostic query options, executed by `DeliveryApiContentQueryProvider` (`Services/`) against `ISearcher`, against whichever search provider is composed underneath

Index and search internals: [Umbraco.Cms.Search.Core](../../Umbraco.Cms.Search.Core/CLAUDE.md).
