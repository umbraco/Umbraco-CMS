# API Versioning (V1 vs V2)

[← Umbraco.Cms.Api.Delivery](../CLAUDE.md)

**V1** (legacy) and **V2** (current) coexist. Key difference is output expansion:

```csharp
// DependencyInjection/UmbracoBuilderExtensions.cs:49-52
// V1 uses RequestContextOutputExpansionStrategy
// V2+ uses RequestContextOutputExpansionStrategyV2
return apiVersion.MajorVersion == 1
    ? provider.GetRequiredService<RequestContextOutputExpansionStrategy>()
    : provider.GetRequiredService<RequestContextOutputExpansionStrategyV2>();
```

**Why V2**: Improved `expand` and `fields` query parameter parsing (tree-based).

## V1 vs V2 Differences

| Feature | V1 | V2 |
|---------|----|----|
| Output expansion | Basic | Tree-based parsing |
| `expand` parameter | Flat list | Nested syntax |
| `fields` parameter | Limited | Full property selection |
| Default expansion strategy | `RequestContextOutputExpansionStrategy` | `RequestContextOutputExpansionStrategyV2` |

**Migration note**: V1 is deprecated; plan removal when V17+ drops V1 support.

## V1 Removal Pending

Technical debt (TODOs in codebase), 4 locations:
- `DependencyInjection/UmbracoBuilderExtensions.cs:98` - FIXME: remove matcher policy
- `Routing/DeliveryApiItemsEndpointsMatcherPolicy.cs:11` - FIXME: remove class
- `Filters/SwaggerDocumentationFilterBase.cs:79,83` - FIXME: remove V1 swagger docs
