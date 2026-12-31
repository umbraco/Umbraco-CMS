# Umbraco.PublishedCache.HybridCache.Bounded

[← Repository root](../../CLAUDE.md)

Optional add-on package (`Umbraco.Cms.PublishedCache.HybridCache.Bounded`) that makes the in-process (L0) converted published-content cache of [Umbraco.PublishedCache.HybridCache](../Umbraco.PublishedCache.HybridCache/CLAUDE.md) bounded and scan-resistant. It supplies a W-TinyLFU implementation backed by BitFaster's `ConcurrentLfu`: frequently requested content is retained, rarely accessed content is evicted, and a one-off full-tree walk cannot grow the cache without bound.

How the L0 cache, its factory and the unbounded default fit together is described in the HybridCache guide. Read it before changing this project.

## How It Is Enabled

1. **Install the package.** `BoundedHybridCacheComposer` is an `IComposer`, so it runs as soon as the assembly is present and calls `builder.AddBoundedHybridCache()`. That extension `TryAddSingleton`s `IBoundedConvertedPublishedContentCacheFactory`.
2. **Set a maximum.** `Umbraco:CMS:Cache:Entry:Document:MaximumLocalCacheItems` and `Umbraco:CMS:Cache:Entry:Media:MaximumLocalCacheItems` bound the document and media caches. Left unset, the cache stays unbounded even with the package installed.

The core HybridCache project resolves the factory with `GetService` (it may be absent) and decides per cache whether to create a bounded or unbounded instance.

## Rules

- **Not part of the default install.** The [Umbraco.Cms](../Umbraco.Cms/CLAUDE.md) meta-package does not reference this project. Keeping it opt-in keeps the `BitFaster.Caching` dependency out of every site. Don't add it there or reference it from the core HybridCache project.
- **Contract lives in the core project.** `IConvertedPublishedContentCache<TKey>` and `IBoundedConvertedPublishedContentCacheFactory` are internal types in `Umbraco.PublishedCache.HybridCache`, which grants this assembly `InternalsVisibleTo`. Changing the contract means changing both projects.
- **Minimum capacity.** `ConcurrentLfu` partitions capacity across window, probation and protected regions, so `maximumItems` below 3 is raised to 3.
- **Byte size is approximate.** `ApproximateSizeInBytes` uses the caller-supplied per-entry size and samples at most 1,000 entries through `SampledSizeEstimator` (Umbraco.Core), scaling by the count. It is for diagnostics, not exact accounting.
- **Don't distort the eviction policy.** Enumerating the cache (size estimate, `RemoveWhere`) is a snapshot read that does not register accesses. Keep reads that are not real content requests off `TryGet`.
- **Package validation is off.** `EnablePackageValidation` is `false` because the package has no published baseline yet; the csproj TODO says to re-enable it once one ships.

## Files

| File | Purpose |
|------|---------|
| `BoundedConvertedPublishedContentCache.cs` | The W-TinyLFU cache (internal, generic over the key: `string` for documents, `Guid` for media) |
| `BoundedConvertedPublishedContentCacheFactory.cs` | Internal `IBoundedConvertedPublishedContentCacheFactory` implementation |
| `BoundedHybridCacheComposer.cs` | Public composer that opts in on install |
| `DependencyInjection/UmbracoBuilderExtensions.cs` | Public `AddBoundedHybridCache()` |

## Tests

`InternalsVisibleTo` is granted to `Umbraco.Tests.UnitTests` and `Umbraco.Tests.Integration`; both reference this project.

- Unit: `ConvertedPublishedContentCacheTests` (calls the internal `RunPendingMaintenance()` to apply eviction synchronously) in `tests/Umbraco.Tests.UnitTests/Umbraco.Infrastructure/HybridCache/`. The core factory's choice between bounded and unbounded is covered by `ConvertedPublishedContentCacheFactoryTests` in the same folder.
- Integration: `DocumentHybridCacheBoundedTests` and `MediaHybridCacheBoundedTests` in `tests/Umbraco.Tests.Integration/Umbraco.PublishedCache.HybridCache/`.

Integration tests disable caching by default; see [Integration Tests](../../tests/Umbraco.Tests.Integration/CLAUDE.md) before trusting a green run.
