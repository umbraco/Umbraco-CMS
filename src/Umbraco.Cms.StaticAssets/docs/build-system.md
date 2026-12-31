# Build System

[← Umbraco.Cms.StaticAssets](../CLAUDE.md)

The MSBuild targets in the project file that build the backoffice and login frontends on demand, and how to build or preserve those assets by hand.

## Frontend Build Integration (csproj lines 36-90)

The `.csproj` contains MSBuild targets that automatically build frontend projects when assets are missing.

**Backoffice Build** (lines 36-90):

```
BackofficeProjectDirectory = ../Umbraco.Web.UI.Client/
BackofficeAssetsPath = wwwroot/umbraco/backoffice
```

**Login Build** (lines 102-148):
```
LoginProjectDirectory = ../Umbraco.Web.UI.Login/
LoginAssetsPath = wwwroot/umbraco/login
```

## Build Targets

| Target | Purpose |
|--------|---------|
| `BuildBackofficeStaticAssetsPreconditions` | Checks if Backoffice build needed (Visual Studio only) |
| `RestoreBackoffice` | Runs `npm i` if package-lock changed |
| `BuildBackoffice` | Runs `npm run build:for:cms` |
| `DefineBackofficeAssets` | Registers Backoffice assets with StaticWebAssets system |
| `CleanBackoffice` | Removes built Backoffice assets on `dotnet clean` |
| `BuildLoginStaticAssetsPreconditions` | Checks if Login build needed (Visual Studio only) |
| `RestoreLogin` | Runs `npm i` if Login's package-lock changed |
| `BuildLogin` | Runs `npm run build` in Login. Depends on `RestoreBackoffice` because Login's `tsc` walks Client's `src/` via tsconfig path aliases and needs Client's `node_modules` populated for transitive `lit`/`rxjs`/UUI resolution |
| `DefineLoginAssets` | Registers Login assets with StaticWebAssets system |
| `CleanLogin` | Removes built Login assets on `dotnet clean` |

## Build Conditions

- **UmbracoBuild Variable**: When set (CI/CD), skips frontend builds (pre-built assets expected)
- **Visual Studio Detection**: `'$(UmbracoBuild)' == ''` indicates VS build
- **preserve.backoffice Marker**: Skip clean if `preserve.backoffice` file exists in solution root

## Build Commands (Manual)

```bash
# Build backoffice assets (from Umbraco.Web.UI.Client)
cd src/Umbraco.Web.UI.Client
npm install
npm run build:for:cms

# Build login assets (from Umbraco.Web.UI.Login)
cd src/Umbraco.Web.UI.Login
npm install
npm run build
```

## Preserve Assets During Clean

Create marker file to prevent asset deletion:

```bash
touch preserve.backoffice  # In solution root
touch preserve.login       # In solution root
```
