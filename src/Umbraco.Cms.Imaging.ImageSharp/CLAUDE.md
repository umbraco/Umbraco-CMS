# Umbraco.Cms.Imaging.ImageSharp

[← Repository root](../../CLAUDE.md)

Image processing library using **ImageSharp 4.x** and **ImageSharp.Web** for on-the-fly image manipulation, resizing, cropping, and caching.

**Type**: Class Library (NuGet Package)
**Target Framework**: .NET 11.0
**Purpose**: Provide image manipulation via query string parameters

## Key Technologies

- **SixLabors.ImageSharp** - Image processing library
- **SixLabors.ImageSharp.Web** - ASP.NET Core middleware for query string-based image manipulation

Both packages validate a licence key at build time; the key and its renewal details are in [SIXLABORS-LICENSE.md](SIXLABORS-LICENSE.md).

## Dependencies

- [Umbraco.Web.Common](../Umbraco.Web.Common/CLAUDE.md) - Web infrastructure

## Project Structure (13 source files)

```
Umbraco.Cms.Imaging.ImageSharp/
├── ImageSharpComposer.cs                    # Auto-registration via IComposer
├── UmbracoBuilderExtensions.cs              # DI setup and middleware configuration
├── ConfigureImageSharpMiddlewareOptions.cs  # Middleware options (caching, HMAC, size limits, decode throttle)
├── ConfigurePhysicalFileSystemCacheOptions.cs # File cache location
├── ImageProcessingThrottleMiddleware.cs     # Bounds concurrent processing; owns the slot lifetime
├── ImageProcessingSlot.cs                   # One request's claim on the concurrency limit
├── ImageProcessingMemory.cs                 # Derives and applies the memory bounds (shared with ImageSharp2)
├── ImageProcessingThrottle.cs               # How long a request waits, and how it is turned away
├── ImageProcessingUnavailableException.cs   # Raised from the decode hook when the wait is given up on
├── ImageProcessors/
│   └── CropWebProcessor.cs                  # Custom crop processor with EXIF awareness
└── Media/
    ├── ImageSharpDimensionExtractor.cs      # Extract image dimensions (EXIF-aware)
    ├── ImageSharpImageUrlGenerator.cs       # Generate query string URLs for processing
    └── ImageSharpImageUrlTokenGenerator.cs  # Re-sign image URLs after an HMAC key rotation
```

## Relationship to ImageSharp2

Two imaging packages exist:
- **Umbraco.Cms.Imaging.ImageSharp** (this package) - Uses ImageSharp 4.x (default)
- **[Umbraco.Cms.Imaging.ImageSharp2](../Umbraco.Cms.Imaging.ImageSharp2/CLAUDE.md)** - Uses ImageSharp 2.x for backwards compatibility, and as the option free of ImageSharp's changed license requirements from 3+

**Key difference**: ImageSharp 3.x+ WebP encoder defaults to Lossless (10x larger files), so this package explicitly sets `WebpFileFormatType.Lossy` at `ConfigureImageSharpMiddlewareOptions.cs:108-115`.

---

## Docs

| Doc | Covers |
|---|---|
| [docs/memory-management.md](docs/memory-management.md) | `ImagingMemorySettings`: the pool cap, single-image ceiling and concurrency limit, how each is derived and when it engages, the two-stage decode throttle, startup logging, and why the bounds exist |
| [docs/query-string-processing.md](docs/query-string-processing.md) | Query string parameters, EXIF orientation, HMAC request authorization, cache busting, WebP encoding, crop coordinates, supported file types, URL examples |

## Read Before Acting

| Before you... | Read |
|---|---|
| Change memory bounds, the decode throttle or `ImageProcessingMemory` | [docs/memory-management.md](docs/memory-management.md) — also mirror the change in [Umbraco.Cms.Imaging.ImageSharp2](../Umbraco.Cms.Imaging.ImageSharp2/CLAUDE.md) where it is not a linked source |
| Change middleware registration order | [Pipeline Integration](#pipeline-integration) |
| Change URL generation, crop processing or HMAC signing | [docs/query-string-processing.md](docs/query-string-processing.md) |
| Change size limits | [Security: Max Dimension Limits](#security-max-dimension-limits) |

---

## Pipeline Integration

The wiring lives in `UmbracoBuilderExtensions.cs`, in the pre-pipeline of the `ImageSharpComposer`
pipeline filter, and its order matters:

1. The memory bounds are applied first, while the pipeline is being built, so nothing can decode
   before they are in force.
2. `ImageProcessingThrottleMiddleware` is registered ahead of the imaging middleware, because it
   must own the request before the decode hook fires.
3. `UseImageSharp()` runs before static files, or the query string is ignored and the source is
   served as-is.

---

## Configuration

### ImagingSettings (appsettings.json)

```json
{
  "Umbraco": {
    "CMS": {
      "Imaging": {
        "HMACSecretKey": "",
        "Cache": {
          "BrowserMaxAge": "7.00:00:00",
          "CacheMaxAge": "365.00:00:00",
          "CacheHashLength": 12,
          "CacheFolder": "~/umbraco/Data/TEMP/MediaCache",
          "CacheFolderDepth": 8
        },
        "Resize": {
          "MaxWidth": 5000,
          "MaxHeight": 5000
        },
        "Memory": {
          "Enabled": true,
          "MaximumPoolSizeMegabytes": 0,
          "MaximumConcurrentProcessing": 0,
          "MaximumDecodedImageMegabytes": 0
        }
      }
    }
  }
}
```

### Memory Settings (`ImagingMemorySettings`)

The `Memory` settings (off by default in v17/v18, on from v19) bound image processing memory. What each value is derived as, when each bound engages, and how a request waits are documented in [docs/memory-management.md](docs/memory-management.md).

### Security: Max Dimension Limits

`ConfigureImageSharpMiddlewareOptions.cs` enforces max dimensions on every request, **regardless of whether HMAC is configured**:
- Width/height requests exceeding `MaxWidth`/`MaxHeight` are **stripped** from the query
- This prevents DoS via excessive image generation

HMAC and the size limits do two separate jobs: HMAC controls *who* may request processing, while `MaxWidth`/`MaxHeight` control *how large* the output may be. The dimension ceiling therefore still applies to validly-signed requests — for legitimate (server-generated) URLs it is a no-op, and it remains a useful backstop if the HMAC secret key ever leaks.

---

## Core Interfaces Implemented

| Interface | Implementation | Purpose |
|-----------|----------------|---------|
| `IImageDimensionExtractor` | `ImageSharpDimensionExtractor` | Extract width/height from streams |
| `IImageUrlGenerator` | `ImageSharpImageUrlGenerator` | Generate manipulation URLs |
| `IImageWebProcessor` | `CropWebProcessor` | Custom crop with `cc` parameter |

---

## Quick Reference

### Essential Commands

```bash
# Run tests
dotnet test tests/Umbraco.Tests.UnitTests/ --filter "FullyQualifiedName~ImageSharp"
```

### Key Files

| File | Purpose |
|------|---------|
| `UmbracoBuilderExtensions.cs` | DI registration and pipeline setup |
| `ConfigureImageSharpMiddlewareOptions.cs` | Middleware config (caching, HMAC, size limits) |
| `CropWebProcessor.cs` | Custom `cc` crop parameter |
| `ImageSharpImageUrlGenerator.cs` | URL generation with HMAC signing |

### Getting Help

- **ImageSharp Docs**: https://docs.sixlabors.com/
- **Umbraco Imaging**: https://docs.umbraco.com/umbraco-cms/reference/configuration/imagingsettings

---

**This library provides query string-based image processing. Key concerns are EXIF orientation handling, WebP encoding defaults, and HMAC security for public-facing sites.**
