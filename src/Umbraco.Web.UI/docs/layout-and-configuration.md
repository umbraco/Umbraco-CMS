# Project Layout and Configuration

[← Umbraco.Web.UI](../CLAUDE.md)

What the development site contains, how it starts, and the configuration and ModelsBuilder settings it ships with.

## Folder Structure

```
Umbraco.Web.UI/
├── Composers/
│   ├── ControllersAsServicesComposer.cs    # DI validation composer (66 lines)
│   └── UmbracoAppAuthenticatorComposer.cs  # 2FA example (commented out)
├── Properties/
│   └── launchSettings.json                  # Debug profiles (29 lines)
├── Views/
│   ├── _ViewImports.cshtml                  # Global view imports
│   ├── page.cshtml                          # Generic page template
│   ├── BlockPage.cshtml                     # Block page template
│   ├── BlockTester.cshtml                   # Block testing template
│   └── Partials/
│       ├── blockgrid/                       # Block grid partials
│       │   ├── area.cshtml
│       │   ├── areas.cshtml
│       │   ├── items.cshtml
│       │   └── default.cshtml
│       ├── blocklist/                       # Block list partials
│       │   ├── Components/textBlock.cshtml
│       │   └── default.cshtml
│       └── singleblock/                     # Single block partials
│           └── default.cshtml
├── wwwroot/
│   └── favicon.ico                          # Site favicon
├── umbraco/                                 # Runtime data directory
│   ├── Data/                                # SQLite database, temp files
│   │   ├── Umbraco.sqlite.db               # Development database
│   │   └── TEMP/                           # ModelsBuilder, DistCache
│   ├── Logs/                               # Serilog JSON logs
│   └── models/                             # Generated content models
├── appsettings.json                         # Production config
├── appsettings.Development.json             # Development overrides
├── appsettings.template.json                # Template for new installs
├── appsettings.Development.template.json    # Dev template
├── appsettings-schema.json                  # JSON schema reference
├── appsettings-schema.Umbraco.Cms.json      # Full Umbraco schema (71KB)
├── umbraco-package-schema.json              # Package manifest schema (495KB)
├── Program.cs                               # Application entry point (33 lines)
└── Umbraco.Web.UI.csproj                    # Project file (75 lines)
```

## Program.cs (33 lines)

Minimal Umbraco startup using builder pattern:

```csharp
WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

builder.CreateUmbracoBuilder()
    .AddBackOffice()
    .AddWebsite()
#if UseDeliveryApi
    .AddDeliveryApi()
#endif
    .AddComposers()
    .Build();

WebApplication app = builder.Build();

await app.BootUmbracoAsync();

app.UseUmbraco()
    .WithMiddleware(u =>
    {
        u.UseBackOffice();
        u.UseWebsite();
    })
    .WithEndpoints(u =>
    {
        u.UseBackOfficeEndpoints();
        u.UseWebsiteEndpoints();
    });

await app.RunAsync();
```

**Preprocessor Directives**:
- `#if UseDeliveryApi` - Enable/disable Delivery API
- `#if UseHttpsRedirect` - Enable/disable HTTPS redirection

## Launch Profiles (Properties/launchSettings.json)

| Profile | URL | Command |
|---------|-----|---------|
| Umbraco.Web.UI | https://localhost:44339, http://localhost:11000 | Project |
| IIS Express | http://localhost:11000, SSL port 44339 | IISExpress |

## appsettings.template.json

Default configuration for new installations:

| Setting | Value | Description |
|---------|-------|-------------|
| `DefaultUILanguage` | `en-us` | Backoffice language |
| `HideTopLevelNodeFromPath` | `true` | Clean URLs |
| `TimeOut` | `00:20:00` | Session timeout |
| `UseHttps` | `false` | HTTPS enforcement |
| `UsernameIsEmail` | `true` | Email as username |
| `UserPassword.RequiredLength` | `10` | Minimum password length |

## appsettings.Development.template.json

Development-specific overrides:

| Setting | Value | Description |
|---------|-------|-------------|
| `Hosting.Debug` | `true` | Debug mode enabled |
| `Search.Examine.LuceneDirectoryFactory` | `TempFileSystemDirectoryFactory` | Examine indexes in temp |
| Console logging | `Async` sink | Serilog console output |
| Examine log levels | `Debug` | Detailed Examine logging |

## Auto-Copy Build Target

MSBuild targets automatically copy template files if missing (appsettings.json and appsettings.Development.json).

## InMemoryAuto Mode

The project runs in `InMemoryAuto` mode without configuring it: `Umbraco.Cms.DevelopmentMode.Backoffice` is referenced and the runtime mode defaults to `BackofficeDevelopment`, so that package raises the models mode from the default. Core defaults to generating nothing, being the only mode it can satisfy without an optional package.

In this mode:
- Models auto-generated at runtime
- Source stored in `umbraco/Data/TEMP/InMemoryAuto/`
- Compiled assembly in `Compiled/` subdirectory
- `models.hash` tracks content type changes

## Generated Models Location

```
umbraco/models/*.generated.cs    # Source files (for reference)
umbraco/Data/TEMP/InMemoryAuto/  # Runtime compilation
```

## Razor Compilation Settings

Razor compilation is disabled for InMemoryAuto mode (`RazorCompileOnBuild=false`, `RazorCompileOnPublish=false`).

