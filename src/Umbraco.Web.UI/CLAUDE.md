# Umbraco.Web.UI

[← Repository root](../../CLAUDE.md)

Main ASP.NET Core web application for running Umbraco CMS. This is the development test site that references all Umbraco packages and provides a minimal startup configuration for testing and development.

**Project Type**: ASP.NET Core Web Application
**SDK**: Microsoft.NET.Sdk.Web
**Target Framework**: net10.0
**IsPackable**: false (not published as NuGet package)
**Namespace**: Umbraco.Cms.Web.UI

This is the **runnable Umbraco instance** used for development and testing. It:

1. **References All Umbraco Packages** - Via the `Umbraco.Cms` meta-package
2. **Provides Minimal Startup** - Simple `Program.cs` with builder pattern
3. **Includes Development Tools** - Backoffice development mode support
4. **Demonstrates Patterns** - Example composers, views, and block templates

---

## Docs

| Doc | Covers |
|---|---|
| [docs/layout-and-configuration.md](docs/layout-and-configuration.md) | Folder structure, `Program.cs` and its preprocessor directives, launch profiles, `appsettings` templates, auto-copy build target, ModelsBuilder `InMemoryAuto` mode and Razor compilation settings |

## Read Before Acting

| Before you... | Read |
|---|---|
| Change ICU globalization or `UmbracoUseAppLocalIcu` | [App-Local ICU](#app-local-icu) — mirror the change in the project template |
| Add or update a package version in this project | [Package Version Management](#package-version-management) — this project does not use central package management |
| Change startup (`Program.cs`) or the `appsettings` templates | [docs/layout-and-configuration.md](docs/layout-and-configuration.md) |
| Change in-memory model generation | [Umbraco.Cms.DevelopmentMode.Backoffice](../Umbraco.Cms.DevelopmentMode.Backoffice/CLAUDE.md) |

---

## Running the Application

```bash
# Run with Kestrel (recommended)
dotnet run --project src/Umbraco.Web.UI

# Run with watch for auto-reload
dotnet watch --project src/Umbraco.Web.UI

# Run from Visual Studio
# Profile: "Umbraco.Web.UI" (https://localhost:44339)
# Profile: "IIS Express" (http://localhost:11000)
```

### Database

SQLite is configured by default for development:
- Location: `src/Umbraco.Web.UI/umbraco/Data/Umbraco.sqlite.db`
- Connection string configured in `appsettings.json`

---

## Project Dependencies

```xml
<ProjectReference Include="..\Umbraco.Cms\Umbraco.Cms.csproj" />
<ProjectReference Include="..\Umbraco.Cms.DevelopmentMode.Backoffice\..." />
```

- **Umbraco.Cms** - Meta-package referencing all Umbraco packages
- **Umbraco.Cms.DevelopmentMode.Backoffice** - Hot reload for backoffice development

---

## ControllersAsServicesComposer (lines 36-38)

Registers all controllers in the DI container for validation purposes:

```csharp
public void Compose(IUmbracoBuilder builder) => builder.Services
    .AddMvc()
    .AddControllersAsServicesWithoutChangingActivator();
```

**Purpose**: Detects ambiguous constructors in CMS controllers that would cause issues with `ServiceBasedControllerActivator`. Not shipped in `Umbraco.Templates`.

---

## ICU Globalization

### App-Local ICU

Opts in to app-local ICU (`Microsoft.ICU.ICU4C.Runtime` v72.1.0.3) so globalization behaves consistently across Windows / Linux hosts (notably Windows Server 2016 and Windows 10 1703–1809, which otherwise fall back to NLS). Gated by the `UmbracoUseAppLocalIcu` MSBuild property, which defaults to `true` for non-macOS Linux/Windows builds and `false` otherwise — mirroring the prior `RuntimeIdentifier`-aware condition.

**Override paths**:

| Scope | How |
| --- | --- |
| Build/publish | `dotnet publish -p:UmbracoUseAppLocalIcu=false` (or set the property in `.csproj` / `Directory.Build.props`) |
| Post-publish, no rebuild | Edit the published `*.runtimeconfig.json` and remove (or change) `System.Globalization.AppLocalIcu` under `runtimeOptions.configProperties` |

**Note on `DOTNET_SYSTEM_GLOBALIZATION_APPLOCALICU`**: this env var **cannot** override a value that's already in `runtimeconfig.json` — verified empirically on .NET 10. AppLocalIcu is read by the native host before the CLR boots, so the general .NET 9 env-var-precedence rule does not apply here. The env var is only honored when the runtimeconfig has no AppLocalIcu entry (i.e. either build with `-p:UmbracoUseAppLocalIcu=false` or strip the key from `runtimeconfig.json` first). Use one of the two paths above instead.

**Other notes**:
- Keep `UmbracoAppLocalIcuVersion` in sync with the `Microsoft.ICU.ICU4C.Runtime` package version.
- Mirror any change here in `templates/UmbracoProject/UmbracoProject.csproj` (both the CPM and non-CPM branches).

---

## Project-Specific Notes

### Development vs Production

This project is for **development only**:
- `IsPackable=false` - Not published as NuGet
- `EnablePackageValidation=false` - No package validation
- References `DevelopmentMode.Backoffice` for hot reload

### Package Version Management

```xml
<ManagePackageVersionsCentrally>false</ManagePackageVersionsCentrally>
```

Does NOT use central package management. Versions specified directly:
- `Microsoft.EntityFrameworkCore.Design` - For EF Core migrations tooling
- `Microsoft.Build.Tasks.Core` - Security fix for EFCore.Design dependency
- `Microsoft.ICU.ICU4C.Runtime` - Globalization (gated by `UmbracoUseAppLocalIcu`, see [App-Local ICU](#app-local-icu))

### Umbraco Targets Import

Imports shared build configuration from `Umbraco.Cms.Targets` project (props and targets).

### Excluded Views

Three Umbraco views excluded from content (UmbracoInstall, UmbracoLogin, UmbracoBackOffice) as they come from `Umbraco.Cms.StaticAssets` RCL.

### Known Technical Debt

1. **Warning Suppression**: `SA1119` - Unnecessary parenthesis to fix

### Runtime Data (umbraco/ directory)

| Directory | Contents | Git Status |
|-----------|----------|------------|
| `umbraco/Data/` | SQLite database, MainDom locks | Ignored |
| `umbraco/Logs/` | Serilog JSON trace logs | Ignored |
| `umbraco/models/` | Generated content models | Ignored |
| `umbraco/Data/TEMP/` | ModelsBuilder, DistCache | Ignored |

---

## Quick Reference

### Essential Commands

```bash
# Run development site
dotnet run --project src/Umbraco.Web.UI

# Clean runtime data (reset database)
rm -rf src/Umbraco.Web.UI/umbraco/Data

# Reset to fresh install
rm src/Umbraco.Web.UI/appsettings.json
rm src/Umbraco.Web.UI/appsettings.Development.json
```

### Important Files

| File | Purpose |
|------|---------|
| `Program.cs` | Application entry point |
| `appsettings.template.json` | Default configuration |
| `appsettings.Development.template.json` | Development overrides |
| `launchSettings.json` | Debug profiles |
| `Composers/ControllersAsServicesComposer.cs` | DI validation |

### URLs

| Environment | URL |
|-------------|-----|
| Development (Kestrel) | https://localhost:44339 |
| Development (HTTP) | http://localhost:11000 |
| Backoffice | /umbraco |
| Installer | /install (on first run) |

### Related Projects

| Project | Relationship |
|---------|--------------|
| `Umbraco.Cms` | Meta-package (all dependencies) |
| [Umbraco.Cms.DevelopmentMode.Backoffice](../Umbraco.Cms.DevelopmentMode.Backoffice/CLAUDE.md) | Hot reload support |
| [Umbraco.Cms.StaticAssets](../Umbraco.Cms.StaticAssets/CLAUDE.md) | Backoffice/login views |
| `Umbraco.Cms.Targets` | Build configuration |
| [Umbraco.Web.Common](../Umbraco.Web.Common/CLAUDE.md) | Web functionality |
