# InMemoryAuto Internals

[← Umbraco.Cms.DevelopmentMode.Backoffice](../CLAUDE.md)

How models are generated, compiled, cached and reloaded, how failures surface, and the known issues in that cycle. Read [Why Clone-and-Own](../CLAUDE.md#why-clone-and-own-critical-context) first.

## Project Structure (18 source files)

```
Umbraco.Cms.DevelopmentMode.Backoffice/
├── DependencyInjection/
│   ├── BackofficeDevelopmentComposer.cs   # Auto-registration via IComposer
│   └── UmbracoBuilderExtensions.cs        # DI setup (CRITICAL: contains 80-line design overview)
└── InMemoryAuto/
    ├── InMemoryModelFactory.cs            # Core factory - generates/loads models (876 lines)
    ├── InMemoryAssemblyLoadContextManager.cs  # Manages collectible AssemblyLoadContext
    ├── RoslynCompiler.cs                  # Compiles generated C# to DLL
    ├── CollectibleRuntimeViewCompiler.cs  # Custom IViewCompiler for Razor (489 lines)
    ├── UmbracoViewCompilerProvider.cs     # Provides CollectibleRuntimeViewCompiler
    ├── RuntimeCompilationCacheBuster.cs   # Clears Razor caches on model rebuild
    ├── UmbracoRazorReferenceManager.cs    # Manages Roslyn MetadataReferences
    ├── CompilationOptionsProvider.cs      # Mirrors host app compilation settings
    ├── UmbracoAssemblyLoadContext.cs      # Collectible AssemblyLoadContext wrapper
    ├── ChecksumValidator.cs               # Validates precompiled view checksums
    ├── CompilationExceptionFactory.cs     # Creates detailed compilation errors
    ├── UmbracoCompilationException.cs     # Custom exception with CompilationFailures
    ├── ModelsBuilderAssemblyAttribute.cs  # Marks InMemory assemblies
    ├── ModelsBuilderBindingErrorHandler.cs # Handles model binding version mismatches
    ├── InMemoryModelsBuilderModeValidator.cs # Validates runtime mode configuration
    └── ModelsModeConstants.cs             # "InMemoryAuto" constant
```

## InMemoryModelFactory Lifecycle

```
Content Type Changed → Reset() called → _pendingRebuild = true
                                           ↓
Next View Request → EnsureModels() → GetModelsAssembly(forceRebuild: true)
                                           ↓
                    GenerateModelsCode() → RoslynCompiler.CompileToFile()
                                           ↓
                    ReloadAssembly() → InMemoryAssemblyLoadContextManager.RenewAssemblyLoadContext()
                                           ↓
                    RuntimeCompilationCacheBuster.BustCache() → Views recompile with new models
```

## Assembly Caching Strategy

Models are cached to disk for faster boot (`InMemoryModelFactory.cs:400-585`):

1. **Hash Check**: `TypeModelHasher.Hash(typeModels)` creates hash of content type definitions
2. **Cache Files** (in `~/umbraco/Data/TEMP/InMemoryAuto/`):
   - `models.hash` - Current content type hash
   - `models.generated.cs` - Generated source
   - `all.generated.cs` - Combined source with assembly attributes
   - `all.dll.path` - Path to compiled DLL
   - `Compiled/generated.cs{hash}.dll` - Compiled assembly

3. **Boot Sequence**:
   - Check if `models.hash` matches current hash
   - If match, load existing DLL
   - If mismatch or missing, recompile

## Collectible AssemblyLoadContext

```csharp
// InMemoryAssemblyLoadContextManager.cs:29-37
internal void RenewAssemblyLoadContext()
{
    _currentAssemblyLoadContext?.Unload();  // Unload previous
    _currentAssemblyLoadContext = new UmbracoAssemblyLoadContext();  // Create new collectible
}
```

**Key constraint**: No external references to the `AssemblyLoadContext` allowed - prevents unloading.

## Error Handling

### Compilation Failures

`CompilationExceptionFactory.cs` creates `UmbracoCompilationException` with:
- Source file content
- Generated code
- Diagnostic messages with line/column positions

Errors logged in `CollectibleRuntimeViewCompiler.cs:383-396` and `InMemoryModelFactory.cs:341-354`.

### Model Binding Errors

`ModelsBuilderBindingErrorHandler.cs` handles version mismatches between:
- View's model type (from compiled view assembly)
- Content's model type (from InMemoryAuto assembly)

Reports detailed error messages including assembly versions.

## Edge Cases & Known Issues

### Technical Debt (TODOs)

1. **Circular Reference** - `InMemoryModelFactory.cs:46`:
   ```csharp
   private readonly Lazy<UmbracoServices> _umbracoServices; // TODO: this is because of circular refs :(
   ```

2. **DynamicMethod Performance** - `InMemoryModelFactory.cs:698-701`:
   ```csharp
   // TODO: use Core's ReflectionUtilities.EmitCtor !!
   // Yes .. DynamicMethod is uber slow
   ```

### Race Conditions

`InMemoryModelFactory.cs:800-809` - FileSystemWatcher can cause race conditions on slow cloud filesystems. Own file changes are always ignored.

### Unused Assembly Cleanup

`InMemoryModelFactory.cs:587-612` - `TryDeleteUnusedAssemblies` may fail with `UnauthorizedAccessException` if files are locked. Cleanup retried on next rebuild.

### Reflection for Cache Clearing

`RuntimeCompilationCacheBuster.cs:50-51` uses reflection to call internal `RazorViewEngine.ClearCache()`:
```csharp
Action<RazorViewEngine>? clearCacheMethod = ReflectionUtilities.EmitMethod<Action<RazorViewEngine>>("ClearCache");
```

