# Umbraco.Cms

[← Repository root](../../CLAUDE.md)

The `Umbraco.Cms` NuGet meta-package: "Installs Umbraco CMS with all default dependencies in your ASP.NET Core project." It has no source code. The project is only `Umbraco.Cms.csproj`, which sets `IncludeBuildOutput` to `false` and exists to pull in a fixed set of projects as package dependencies.

## What It References

| Project | Guide |
|---------|-------|
| `Umbraco.Cms.Targets` (minimal install: Delivery API, Management API, static assets, MSBuild props/targets) | [Umbraco.Cms.Targets](../Umbraco.Cms.Targets/CLAUDE.md) |
| `Umbraco.Cms.Imaging.ImageSharp` | [Umbraco.Cms.Imaging.ImageSharp](../Umbraco.Cms.Imaging.ImageSharp/CLAUDE.md) |
| `Umbraco.Cms.Persistence.Sqlite` (NPoco) | [Umbraco.Cms.Persistence.Sqlite](../Umbraco.Cms.Persistence.Sqlite/CLAUDE.md) |
| `Umbraco.Cms.Persistence.SqlServer` (NPoco) | [Umbraco.Cms.Persistence.SqlServer](../Umbraco.Cms.Persistence.SqlServer/CLAUDE.md) |
| `Umbraco.Cms.Persistence.EFCore.Sqlite` | [Umbraco.Cms.Persistence.EFCore.Sqlite](../Umbraco.Cms.Persistence.EFCore.Sqlite/CLAUDE.md) |
| `Umbraco.Cms.Persistence.EFCore.SqlServer` | [Umbraco.Cms.Persistence.EFCore.SqlServer](../Umbraco.Cms.Persistence.EFCore.SqlServer/CLAUDE.md) |

Not referenced, and installed separately: `Umbraco.Cms.Imaging.ImageSharp2` ([guide](../Umbraco.Cms.Imaging.ImageSharp2/CLAUDE.md)) and the bounded published-content cache ([Umbraco.PublishedCache.HybridCache.Bounded](../Umbraco.PublishedCache.HybridCache.Bounded/CLAUDE.md)), which is kept out of the default install so its `BitFaster.Caching` dependency stays out of every site's dependency graph.

## Rules

- **Adding or removing a reference changes every default install.** A new `ProjectReference` here becomes a dependency of every site created from the `Umbraco.Cms` package. Put something here only if all sites should get it; otherwise ship it as its own opt-in package. Removing one can break sites that relied on getting it transitively.
- **Minimal versus full install.** `Umbraco.Cms.Targets` is the minimal install (no imaging or database providers). This package adds the default imaging and database providers on top of it.
- **The empty `_._` file is required.** The `GetTargetFrameworkPackageFiles` target writes an empty `lib/<TargetFramework>/_._` into the package before `GenerateNuspec`, so NuGet records the target framework dependency for a package that has no assembly. Keep it if you touch the csproj. `Umbraco.Cms.Targets` uses the same target.

## Consumers in This Repository

`Umbraco.Web.UI`, `Umbraco.Tests.Common`, `Umbraco.Tests.Integration`, `Umbraco.Tests.Benchmarks`, `Umbraco.Tests.AcceptanceTest.UmbracoProject` and `Umbraco.TestData` reference this project, so changes here affect the local site and the test projects. The `templates/UmbracoProject` template references the `Umbraco.Cms` package.
