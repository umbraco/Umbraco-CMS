# Output Caching

[← Umbraco.Cms.Api.Delivery](../CLAUDE.md)

## Cache Policy Configuration

```csharp
// DependencyInjection/UmbracoBuilderExtensions.cs:120-136
// Content and Media have separate cache durations
options.AddPolicy(
    Constants.DeliveryApi.OutputCache.ContentCachePolicy,
    new DeliveryApiOutputCachePolicy(
        outputCacheSettings.ContentDuration,
        new StringValues([AcceptLanguage, AcceptSegment, StartItem])));
```

**Cache invalidation conditions** (Caching/DeliveryApiOutputCachePolicy.cs:31):
```csharp
// Never cache preview or non-public access
context.EnableOutputCaching = requestPreviewService.IsPreview() is false
    && apiAccessService.HasPublicAccess();
```

**Vary by headers**: `Accept-Language`, `Accept-Segment`, `Start-Item`

The `OutputCache` settings are shown in [Configuration](../CLAUDE.md#configuration-appsettingsjson).
