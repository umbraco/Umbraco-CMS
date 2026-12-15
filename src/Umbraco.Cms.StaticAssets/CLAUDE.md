# Umbraco.Cms.StaticAssets

[← Repository root](../../CLAUDE.md)

Static assets and Razor views for Umbraco CMS. This is a Razor Class Library (RCL) that packages all backoffice, login, and website assets for deployment.

**Project Type**: Razor Class Library (NuGet package)
**Target Framework**: net10.0
**SDK**: Microsoft.NET.Sdk.Razor

This project packages all static assets required for Umbraco CMS at runtime:

1. **Razor Views** - Server-rendered pages for backoffice, login, and error pages
2. **Static Web Assets** - JavaScript, CSS, fonts, images served at runtime
3. **Build Integration** - References the backoffice and login projects, which build their assets into `wwwroot/` when their sources change

**No C# Source Code** - This is a pure asset packaging project. All functionality comes from referenced projects (`Umbraco.Cms.Api.Management`, `Umbraco.Web.Website`).

---

## Docs

| Doc | Covers |
|---|---|
| [docs/build-system.md](docs/build-system.md) | The backoffice and login projects, when they restore and build, clean and preserve markers, building assets by hand |
| [docs/static-web-assets.md](docs/static-web-assets.md) | Asset categories and where they are served, logo assets, Block Grid demo views, backoffice localization files, Monaco editor, theming |

## Read Before Acting

| Before you... | Read |
|---|---|
| Change how the backoffice or login assets are built, cleaned or registered | [docs/build-system.md](docs/build-system.md) |
| Add, rename or move a file under `wwwroot/` | [docs/static-web-assets.md](docs/static-web-assets.md) |
| Change a logo or branding asset | [wwwroot/umbraco/assets/README.md](wwwroot/umbraco/assets/README.md) |
| Change the backoffice source | [Umbraco.Web.UI.Client](../Umbraco.Web.UI.Client/CLAUDE.md) |
| Change the login source | [Umbraco.Web.UI.Login](../Umbraco.Web.UI.Login/CLAUDE.md) |

---

## Folder Structure

```
Umbraco.Cms.StaticAssets/
├── umbraco/                                # Razor Views (server-rendered)
│   ├── UmbracoBackOffice/
│   │   └── Index.cshtml                    # Backoffice SPA shell
│   ├── UmbracoLogin/
│   │   └── Index.cshtml                    # Login page
│   └── UmbracoWebsite/
│       ├── NoNodes.cshtml                  # "No published content" page
│       ├── NotFound.cshtml                 # 404 error page
│       └── Maintenance.cshtml              # Maintenance mode page
│
├── wwwroot/                                # Static Web Assets
│   ├── App_Plugins/
│   │   └── Umbraco.BlockGridEditor.DefaultCustomViews/  # Block grid demo templates
│   └── umbraco/
│       ├── assets/                         # Logos and branding (see README.md)
│       ├── backoffice/                     # Built backoffice SPA (from Umbraco.Web.UI.Client)
│       │   ├── apps/                       # Application modules
│       │   ├── assets/                     # Fonts, language files
│       │   ├── css/                        # Themes and stylesheets
│       │   └── monaco-editor/              # Code editor assets
│       ├── login/                          # Built login SPA (from Umbraco.Web.UI.Login)
│       └── website/                        # Frontend website assets (fonts, CSS)
│
└── Umbraco.Cms.StaticAssets.csproj         # Build configuration
```

## Project Dependencies

```xml
<ProjectReference Include="..\Umbraco.Cms.Api.Management\Umbraco.Cms.Api.Management.csproj" />
<ProjectReference Include="..\Umbraco.Web.Website\Umbraco.Web.Website.csproj" />
```

It also references `Umbraco.Web.UI.Client.csproj` and `Umbraco.Web.UI.Login.csproj` without their output, so they build first. See [docs/build-system.md](docs/build-system.md#frontend-projects).

---

## Razor Views

| View | Purpose |
|------|---------|
| `UmbracoBackOffice/Index.cshtml` | Backoffice SPA entry point with `<umb-app>` web component |
| `UmbracoLogin/Index.cshtml` | Login page with `<umb-auth>` web component |
| `UmbracoWebsite/NoNodes.cshtml` | Welcome page when no content published |
| `UmbracoWebsite/NotFound.cshtml` | 404 error page (debug info in debug mode) |
| `UmbracoWebsite/Maintenance.cshtml` | Maintenance mode during upgrades |

## Backoffice Index View (umbraco/UmbracoBackOffice/Index.cshtml)

Key injected services:
- `IBackOfficePathGenerator` - Generates backoffice URL paths
- `IPackageManifestService` - Package manifest discovery
- `IJsonSerializer` - JSON serialization for import maps
- `IProfilerHtml` - MiniProfiler integration

Key features:
- **Import Maps** (line 35): `Html.BackOfficeImportMapScriptAsync()` generates JavaScript module import maps
- **Debug Mode** (line 16, 63-66): `?umbDebug=true` query param enables profiler
- **NoScript Fallback** (lines 40-60): Displays message if JavaScript disabled

## Login View (umbraco/UmbracoLogin/Index.cshtml)

Configures `<umb-auth>` web component with attributes:
- `return-url` - Redirect after login
- `logo-image` / `background-image` - Branding URLs from `BackOfficeGraphicsController`
- `username-is-email` - From `SecuritySettings`
- `allow-user-invite` / `allow-password-reset` - Email capability check
- `disable-local-login` - External login provider configuration

---

## Project-Specific Notes

### Static Web Asset Base Path

```xml
<StaticWebAssetBasePath>/</StaticWebAssetBasePath>
```

Assets are served from root path, not under assembly name.

### Compression Disabled

```xml
<CompressionEnabled>false</CompressionEnabled>
```

Comment notes `MapStaticAssets()` is not used (yet).

### Known Technical Debt

1. **Warning Suppression** (`.csproj:14-16`): `NU5123` - File paths too long for NuGet package. TODO indicates files should be renamed.

2. **Excluded Content** (`.csproj:31`): `wwwroot/umbraco/assets/README.md` explicitly excluded from package.

---

## Quick Reference

### Essential Files

| File | Purpose |
|------|---------|
| `umbraco/UmbracoBackOffice/Index.cshtml` | Backoffice entry point |
| `umbraco/UmbracoLogin/Index.cshtml` | Login page |
| [wwwroot/umbraco/assets/README.md](wwwroot/umbraco/assets/README.md) | Asset documentation |
| `Umbraco.Cms.StaticAssets.csproj` | Frontend project references and static web asset registration |

### Related Projects

| Project | Relationship |
|---------|--------------|
| [Umbraco.Web.UI.Client](../Umbraco.Web.UI.Client/CLAUDE.md) | Source for backoffice assets (npm build) |
| [Umbraco.Web.UI.Login](../Umbraco.Web.UI.Login/CLAUDE.md) | Source for login assets (npm build) |
| [Umbraco.Cms.Api.Management](../Umbraco.Cms.Api.Management/CLAUDE.md) | Razor view dependencies |
| [Umbraco.Web.Website](../Umbraco.Web.Website/CLAUDE.md) | Razor view dependencies |
