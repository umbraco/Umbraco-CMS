# Architecture

[← Umbraco.Cms.Api.Delivery](../CLAUDE.md)

## Key Technologies

- **ASP.NET Core** - Web framework
- **OpenIddict** - Member authentication (OAuth 2.0)
- **Asp.Versioning** - API versioning (V1, V2)
- **Output Caching** - Configurable response caching
- **Umbraco Search abstractions** (via `IApiContentQueryProvider`) - Content querying; the actual query execution runs against `ISearcher` via this project's own `DeliveryApiContentQueryProvider` (`Services/`), against whichever search provider is composed underneath
- `Umbraco.Cms.Search.Core` - Search engine (indexing pipeline, `ISearcher`/`IIndexer`) that Delivery API querying and indexing run on

## Dependencies

- `Umbraco.Cms.Api.Common` - Shared API infrastructure (OpenAPI, auth)
- `Umbraco.Web.Common` - Web functionality

## Project Structure (86 files)

```
Umbraco.Cms.Api.Delivery/
├── Controllers/
│   ├── Content/               # Content endpoints (by ID, route, query)
│   ├── Media/                 # Media endpoints (by ID, path, query)
│   └── Security/              # Member auth (authorize, token, signout)
├── Querying/
│   ├── Filters/               # ContentType, Name, CreateDate, UpdateDate
│   ├── Selectors/             # Ancestors, Children, Descendants
│   └── Sorts/                 # Name, CreateDate, UpdateDate, Level, SortOrder
├── Indexing/                  # Provider-agnostic index field handlers (IContentIndexHandler)
├── Services/                  # Business logic and query building
├── Caching/                   # Output cache policies
├── Rendering/                 # Output expansion strategies
├── Configuration/             # OpenAPI configuration
└── Filters/                   # Action filters (access, validation)
```

## Design Patterns

1. **Strategy Pattern** - Query handlers (`ISelectorHandler`, `IFilterHandler`, `ISortHandler`)
2. **Provider Pattern** - `IApiContentQueryProvider` translates selector/filter/sort options into search-abstraction queries; implemented by this project's own `DeliveryApiContentQueryProvider` (`Services/`)
3. **Template Method** - `ContentApiControllerBase` for shared controller logic
4. **Options Pattern** - `DeliveryApiSettings` for all configuration

## Path Decoding Workaround

ASP.NET Core doesn't decode forward slashes in route parameters:

```csharp
// Controllers/DeliveryApiControllerBase.cs:21-31
// OpenAPI clients URL-encode paths, but ASP.NET Core doesn't decode "/"
// See https://github.com/dotnet/aspnetcore/issues/11544
if (path.Contains("%2F", StringComparison.OrdinalIgnoreCase))
{
    path = WebUtility.UrlDecode(path);
}
```

## JSON Configuration

Delivery API has its own JSON options (distinct from Management API):

```csharp
// DependencyInjection/UmbracoBuilderExtensions.cs:82-88
.AddJsonOptions(Constants.JsonOptionsNames.DeliveryApi, options =>
{
    options.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
    options.JsonSerializerOptions.TypeInfoResolver = new DeliveryApiJsonTypeResolver();
    options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
});
```

## Obsolete Reference Warnings

Suppressed in csproj:9-13:
- `ASP0019` - IHeaderDictionary.Append usage
- `CS0618/CS0612` - Obsolete member references
