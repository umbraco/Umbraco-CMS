# Umbraco.Cms.DevelopmentMode.Backoffice

[← Repository root](../../CLAUDE.md)

Development-time library enabling **InMemoryAuto** ModelsBuilder mode with runtime Razor view compilation. Allows content type changes to instantly regenerate strongly-typed models without application restart.

**Type**: Class Library (NuGet Package)
**Target Framework**: .NET 11.0
**Purpose**: Enable hot-reload of ModelsBuilder models during development

## Key Technologies

- **Microsoft.AspNetCore.Mvc.Razor.RuntimeCompilation** - Runtime Razor view compilation
- **Microsoft.CodeAnalysis.CSharp** (Roslyn) - Runtime C# compilation
- **AssemblyLoadContext** - Collectible assembly loading/unloading

## Dependencies

- [Umbraco.Web.Common](../Umbraco.Web.Common/CLAUDE.md) - Umbraco web infrastructure

## Design Patterns

1. **Clone-and-Own Pattern** - ASP.NET Core's RuntimeViewCompiler and related classes are cloned because internal APIs can't be extended
2. **Collectible AssemblyLoadContext** - Enables assembly unloading for hot-reload
3. **FileSystemWatcher** - Monitors `~/umbraco/Data/TEMP/InMemoryAuto/` for changes
4. **Lazy Initialization** - References resolved on first use, not startup

---

## Docs

| Doc | Covers |
|---|---|
| [docs/in-memory-auto.md](docs/in-memory-auto.md) | Project structure, `InMemoryModelFactory` lifecycle, assembly caching strategy, collectible `AssemblyLoadContext`, compilation and model binding errors, technical debt, race conditions, unused assembly cleanup, reflection for cache clearing |

## Read Before Acting

| Before you... | Read |
|---|---|
| Change anything in this project | The design overview in `DependencyInjection/UmbracoBuilderExtensions.cs:13-80`, summarised in [Why Clone-and-Own](#why-clone-and-own-critical-context) |
| Change model generation, loading or cache busting | [docs/in-memory-auto.md](docs/in-memory-auto.md) |
| Update a cloned ASP.NET Core file | [Cloned Microsoft Code](#cloned-microsoft-code) |

---

## Why Clone-and-Own (CRITICAL CONTEXT)

The 80-line comment in `DependencyInjection/UmbracoBuilderExtensions.cs:13-80` explains why this project exists. Key points:

1. **Problem**: ASP.NET Core's `RuntimeViewCompiler` loads assemblies into the default `AssemblyLoadContext`, which can't reference collectible contexts (breaking change in .NET 7)
2. **Failed Solutions**:
   - Reflection to clear caches (unstable, internal APIs)
   - Service wrapping via DI (still loads into wrong context)
3. **Solution**: Clone `RuntimeViewCompiler`, `RazorReferenceManager`, `ChecksumValidator`, and related classes, modifying them to:
   - Load compiled views into the same collectible `AssemblyLoadContext` as models
   - Explicitly add InMemoryAuto models assembly reference during compilation

---

## Security

**Temp File Location**: Models compiled to `~/umbraco/Data/TEMP/InMemoryAuto/` - ensure this directory isn't web-accessible.

---

## Configuration

**Enable InMemoryAuto mode** (appsettings.json):
```json
{
  "Umbraco": {
    "CMS": {
      "Runtime": {
        "Mode": "BackofficeDevelopment"
      }
    }
  }
}
```

**Requirements**:
- `RuntimeMode` must be `BackofficeDevelopment` — this package registers nothing outside it
- `ModelsMode` needs no entry: this package raises an unconfigured mode to `InMemoryAuto`, since core defaults to the `Nothing` it can satisfy alone. Configuring any other mode is honoured and leaves models to whatever provides that mode

**Runtime mode validation**: `InMemoryAuto` in force with no factory able to generate models at runtime fails the boot, from `InMemoryModelsBuilderModeValidator` in `Umbraco.Infrastructure`. It asks the `IPublishedModelFactory` in force, so registering one here is what satisfies it — as would any other component supplying one.

---

## Quick Reference

### Essential Commands

```bash
# Pack for NuGet
dotnet pack src/Umbraco.Cms.DevelopmentMode.Backoffice/Umbraco.Cms.DevelopmentMode.Backoffice.csproj -c Release

# Run integration tests
dotnet test tests/Umbraco.Tests.Integration/ --filter "FullyQualifiedName~ModelsBuilder"
```

**Note**: This library has no direct tests - tested via integration tests in `Umbraco.Tests.Integration`.

**Focus areas when modifying**:
- Assembly loading/unloading cycles
- Razor view compilation with models
- Cache invalidation timing
- Model binding error scenarios

### Essential Classes

| Class | Purpose | File |
|-------|---------|------|
| `InMemoryModelFactory` | Core model generation/loading | `InMemoryAuto/InMemoryModelFactory.cs` |
| `CollectibleRuntimeViewCompiler` | Custom Razor compiler | `InMemoryAuto/CollectibleRuntimeViewCompiler.cs` |
| `InMemoryAssemblyLoadContextManager` | Collectible assembly management | `InMemoryAuto/InMemoryAssemblyLoadContextManager.cs` |
| `RuntimeCompilationCacheBuster` | Cache invalidation | `InMemoryAuto/RuntimeCompilationCacheBuster.cs` |
| `UmbracoBuilderExtensions` | DI setup + design rationale | `DependencyInjection/UmbracoBuilderExtensions.cs` |

### Important Files

- **Design Overview**: `DependencyInjection/UmbracoBuilderExtensions.cs:13-80` - READ THIS FIRST
- **Project File**: `Umbraco.Cms.DevelopmentMode.Backoffice.csproj`
- **Model Factory**: `InMemoryAuto/InMemoryModelFactory.cs` - Most complex class

### Cloned Microsoft Code

These files are clones of ASP.NET Core internals - check upstream for updates:
- `ChecksumValidator.cs` - https://github.com/dotnet/aspnetcore/blob/main/src/Mvc/Mvc.Razor.RuntimeCompilation/src/ChecksumValidator.cs
- `UmbracoRazorReferenceManager.cs` - https://github.com/dotnet/aspnetcore/blob/main/src/Mvc/Mvc.Razor.RuntimeCompilation/src/RazorReferenceManager.cs
- `CompilationOptionsProvider.cs` - Partial clone of CSharpCompiler
- `CompilationExceptionFactory.cs` - Partial clone of CompilationFailedExceptionFactory

### Getting Help

- **Core Patterns**: [Umbraco.Core](../Umbraco.Core/CLAUDE.md)
- **Official Docs**: https://docs.umbraco.com/umbraco-cms/reference/configuration/modelsbuildersettings

---

**This library enables hot-reload of content models during development. The core complexity is working around ASP.NET Core's internal Razor compilation APIs. Always read the design overview in `UmbracoBuilderExtensions.cs:13-80` before making changes.**
