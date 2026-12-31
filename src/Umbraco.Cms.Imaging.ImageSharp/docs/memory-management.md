# Image Processing Memory

[← Umbraco.Cms.Imaging.ImageSharp](../CLAUDE.md)

How image processing memory is bounded: the pool cap, the single-image ceiling and the concurrency limit, when each engages, how a request waits, and what is logged. [Umbraco.Cms.Imaging.ImageSharp2](../../Umbraco.Cms.Imaging.ImageSharp2/CLAUDE.md#image-processing-memory) shares this policy and differs only in where a request waits.

## Memory Settings (`ImagingMemorySettings`)

Each numeric value defaults to `0`, meaning "derive from the memory available to the process"
(`GC.GetGCMemoryInfo().TotalAvailableMemoryBytes`, which honours a container limit).

| Setting | Purpose | Default |
|---------|---------|---------|
| `Enabled` | Master switch for imaging memory management. When `false`, none of the three bounds is applied and ImageSharp's own memory behaviour is left untouched. | `false` in v17/v18, `true` from v19 |
| `MaximumPoolSizeMegabytes` | Caps the unmanaged buffer pool ImageSharp retains between requests | available / 32, clamped to 16-64 MB |
| `MaximumConcurrentProcessing` | Caps how many images are processed at once | (available / 2) / 64 MB, capped at processor count |
| `MaximumDecodedImageMegabytes` | Caps any single buffer allocated while decoding an image | available / 4, clamped to 256-1024 MB |

`ImagingMemorySettings` in `Umbraco.Core` carries only these four values. What each is derived as,
and whether it applies at all, lives in `ImageProcessingMemory` in this project — the policy only
means anything against ImageSharp's own defaults, which Core knows nothing about.

The feature is **off by default in v17/v18** and **on from v19** (`Enabled`), so a minor upgrade
cannot change how an existing site allocates image memory — a site opts in until the major ships it
on. When enabled, each bound is still **conditional** — it engages only where it earns its keep —
and setting a value explicitly overrides that test, so an operator who names a number gets it.

| Bound | Engages when | Test |
|-------|--------------|------|
| Pool cap | Under 4 GB is available to the process | `ImageProcessingMemory.RequiresPoolSizeLimit` |
| Single image | Under 4 GB is available to the process | `ImageProcessingMemory.RequiresAllocationLimit` |
| Concurrency | Under 4 GB is available to the process | `ImageProcessingMemory.RequiresConcurrencyLimit` |

All three engage on the same flat memory threshold. The pool cap is about *retention*, and
ImageSharp's default there is an eighth of available memory on **any 64-bit host** — [`GetDefaultMaxPoolSizeBytes`](https://github.com/SixLabors/ImageSharp/blob/v3.1.12/src/ImageSharp/Memory/Allocators/UniformUnmanagedMemoryPoolMemoryAllocator.cs#L156)
returns `total / 8` when `Environment.Is64BitProcess`, and a flat 128 MB otherwise. It is never
disproportionate; it is a problem only in absolute terms, where that eighth competes with the memory
the rest of the site needs. Hence a flat memory threshold rather than a ratio.

Concurrency once engaged on a different test — `derived < ProcessorCount`, on the reasoning that
decoding is CPU bound so the cores already cap it. But requests in flight are thread-pool bound, not
core bound, so a low-core host still holds many concurrent decodes, and that test left the gate off
on exactly the low-core, memory-limited instances that most needed it — a 1-core B1 App Service SKU
being the case in point ([#23556](https://github.com/umbraco/Umbraco-CMS/issues/23556)). It now
engages on the shared memory threshold, and `ProcessorCount` survives only as an upper **clamp** on
the resolved value (`ResolveMaximumConcurrentProcessing`), so on a host with cores to spare the bound
simply lands there.

The single-image ceiling exists because the concurrency bound assumes a cost per image
(`EstimatedMegabytesPerImage`, measured against a 12 megapixel JPEG). Peak is `count x size`, and
bounding only the count leaves the size trusted — a 100 megapixel source decodes to roughly 400 MB,
so even a derived limit of 3 would exhaust a 512 MB container. This bounds the other factor, and it
maps onto ImageSharp's `AllocationLimitMegabytes`, whose own default is a flat 1 GB on a 32-bit
process and 4 GB on a 64-bit one.

It applies **per allocation, not per image**: a decode makes several, so the total can still exceed
the ceiling. What it caps is the dominant one — the pixel buffer, roughly `width x height x 3` for a
JPEG — which is enough to catch a source far larger than the host can serve. Over the limit,
ImageSharp throws `InvalidMemoryOperationException` wrapped in an `InvalidImageContentException`
blaming "possibly degenerate dimensions", so `ImageProcessingThrottleMiddleware` logs a warning
naming the setting before letting the failure through. Note this is unrelated to `Resize.MaxWidth`
and `Resize.MaxHeight`, which bound the *output* dimensions, not the source decode.

A request over the limit waits, then after `ImageProcessingThrottle.WaitTimeout` (30 seconds) is
turned away with `503` and a `Retry-After`, logged as a warning. It must not be let through
unthrottled on expiry instead — concurrent decodes are the thing being bounded, so that reinstates
the OOM under sustained load.

`Enabled: false` is the one-setting escape hatch that restores stock ImageSharp behaviour — and,
until v19, the default. `Configure` reports two independent facts about it, each once at startup:

- On a host a bound *would* have engaged on (under the 4 GB threshold), it says so at
  **Information**, naming the available memory, the threshold and the switch
  (`Umbraco:CMS:Imaging:Memory:Enabled`) — so an operator staring at an exit 137 on a memory-limited
  box is pointed at the setting rather than left to find it. On a host with memory to spare it stays
  quiet (Debug), so an unaffected site says nothing.
- If any bound has been set explicitly while the switch is off, that is a contradiction in the
  configuration rather than a property of the host, so it is reported at **Information** whatever
  the host, naming the settings being discarded.

Each bound reports itself at startup — Information when it engages, naming the resolved value, and
Debug when it does not, so an unaffected site running at Information says nothing. Those lines are
the first thing to ask for when diagnosing either an exit 137 or an unexplained change in image
throughput.

**Why these exist**: a source image is decoded at full resolution before any processor runs, and
`ImageSharpMiddleware` only de-duplicates concurrent requests for the *same* URL. A page of distinct
thumbnails therefore decodes every source in parallel, so peak memory is
`concurrent requests x decoded source size` — measured at ~60 MB for one 300x300 thumbnail of a
4000x3000 JPEG. Unbounded, that exhausts a container limit and the process is killed (exit 137).

The concurrency cap is applied in two stages, and requests over it wait rather than being rejected.

1. `ImageProcessingThrottleMiddleware`, registered ahead of `UseImageSharp()` in the pre-pipeline,
   decides whether a request *could* decode: it needs a registered processor command and a format
   that resolves to a configured image format, so an unrelated response like
   `/export.csv?format=xlsx` is left alone. For those that qualify it publishes an
   `ImageProcessingSlot` on `HttpContext.Items` and releases it when the request ends, if nothing
   else has by then.
2. `ConfigureImageSharpMiddlewareOptions` wires `OnBeforeLoadAsync`, which ImageSharp invokes on a
   cache **miss** only, after the source is resolved and immediately before the decode. That is
   where the wait happens, so a cache hit never queues behind a decode.

Splitting it this way keeps the wait precise while leaving a release somewhere it is guaranteed to
run. The place is normally given back from `OnProcessedAsync`, which ImageSharp invokes once the
decoded image has been disposed and before the result is written to the cache and sent — so the
cache write and the response, which hold only the encoded result, do not occupy a place. The
middleware's `finally` releases again when the request ends, which is a no-op after the first, and
covers a request that faulted or was turned away before reaching the hook.

**ImageSharp 2.x differs on the way in, not the way out.** ImageSharp.Web 2.0.2 has no
`OnBeforeLoadAsync` (its earliest hook, `OnParseCommandsAsync`, runs before the cache check), so
`Umbraco.Cms.Imaging.ImageSharp2` takes the place in the middleware for anything its request filter
matches — cache hits included. It does have `OnProcessedAsync`, so the release is the same as above.
The two copies of `ImageProcessingThrottleMiddleware` are therefore *not* interchangeable; the v2
copy is the coarser fallback.

ImageSharp's own pool default is an eighth of available memory on a 64-bit process, released only on
a gen2 collection and then at most 50% per minute, which leaves a container sitting well above its
working set at rest. This memory is unmanaged, so no `DOTNET_GC*` setting governs it.

