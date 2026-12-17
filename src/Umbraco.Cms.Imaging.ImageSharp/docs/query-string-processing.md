# Query String Processing

[← Umbraco.Cms.Imaging.ImageSharp](../CLAUDE.md)

The query string commands images are processed with, how URLs are signed and cache busted, and the edge cases in cropping, orientation and encoding.

## Query String Image Processing

Images are processed via URL query parameters handled by ImageSharp.Web middleware:

| Parameter | Purpose | Example |
|-----------|---------|---------|
| `width` / `height` | Resize dimensions | `?width=800&height=600` |
| `mode` | Crop mode (pad, crop, stretch, etc.) | `?mode=crop` |
| `anchor` | Crop anchor position | `?anchor=center` |
| `cc` | Crop coordinates (custom) | `?cc=0.1,0.1,0.1,0.1` |
| `rxy` | Focal point | `?rxy=0.5,0.3` |
| `format` | Output format | `?format=webp` |
| `quality` | Compression quality | `?quality=80` |

## EXIF Orientation Handling

Both `ImageSharpDimensionExtractor` and `CropWebProcessor` account for EXIF rotation:

```csharp
// ImageSharpDimensionExtractor.cs:42-44 - Swap width/height for rotated images
size = IsExifOrientationRotated(imageInfo)
    ? new Size(imageInfo.Height, imageInfo.Width)
    : new Size(imageInfo.Width, imageInfo.Height);
```

```csharp
// CropWebProcessor.cs:64-65 - Transform crop coordinates for EXIF orientation
Vector2 xy1 = ExifOrientationUtilities.Transform(new Vector2(left, top), Vector2.Zero, Vector2.One, orientation);
```

## HMAC Request Authorization

When `HMACSecretKey` is configured, URLs are signed to prevent abuse (`ImageSharpImageUrlGenerator.cs:121-131`):
```csharp
if (_options.HMACSecretKey.Length != 0 && _requestAuthorizationUtilities is not null)
{
    var token = _requestAuthorizationUtilities.ComputeHMAC(uri, CommandHandling.Sanitize);
    queryString.Add(RequestAuthorizationUtilities.TokenCommand, token);
}
```

## Cache Busting

Query parameters `rnd` or `v` trigger immutable cache headers (`ConfigureImageSharpMiddlewareOptions.cs:86-106`):
- Disables `MustRevalidate`
- Adds `immutable` directive

---

## Edge Cases

### WebP Encoding Change (ImageSharp 3.x+)

`ConfigureImageSharpMiddlewareOptions.cs:108-115` - ImageSharp 3.x+ defaults WebP to Lossless for PNGs, creating ~10x larger files. This is overridden:
```csharp
options.Configuration.ImageFormatsManager.SetEncoder(
    WebpFormat.Instance,
    new WebpEncoder { FileFormat = WebpFileFormatType.Lossy });
```

### Crop Coordinates Format

`CropWebProcessor.cs:50-56` - The `cc` parameter expects 4 values as distances from edges:
- Format: `left,top,right,bottom` (0-1 range, percentages)
- Right/bottom values are **distance from** those edges, not coordinates
- Zero values (`0,0,0,0`) are ignored (no crop)

### Supported File Types

Dynamically determined from ImageSharp configuration (`ImageSharpDimensionExtractor.cs:24`):
```csharp
SupportedImageFileTypes = configuration.ImageFormats.SelectMany(f => f.FileExtensions).ToArray();
```

Default includes: jpg, jpeg, png, gif, bmp, webp, tiff, etc.

---

## URL Examples

```
# Basic resize
/media/image.jpg?width=800

# Crop to aspect ratio with focal point
/media/image.jpg?width=800&height=600&mode=crop&rxy=0.5,0.3

# Custom crop coordinates (10% from each edge)
/media/image.jpg?cc=0.1,0.1,0.1,0.1

# Format conversion with quality
/media/image.jpg?format=webp&quality=80

# Cache busted (immutable headers)
/media/image.jpg?width=800&v=abc123
```
