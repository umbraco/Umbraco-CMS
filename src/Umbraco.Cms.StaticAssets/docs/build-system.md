# Build System

[← Umbraco.Cms.StaticAssets](../CLAUDE.md)

How the backoffice and login assets get built into `wwwroot/` during a .NET build, and how to build or keep them by hand.

## Frontend Projects

| Project | Builds | Into | Output marker |
|---|---|---|---|
| [Umbraco.Web.UI.Client.esproj](../../Umbraco.Web.UI.Client/Umbraco.Web.UI.Client.esproj) | `npm run build:for:cms` | `wwwroot/umbraco/backoffice` | `umbraco-package.json` |
| [Umbraco.Web.UI.Login.esproj](../../Umbraco.Web.UI.Login/Umbraco.Web.UI.Login.esproj) | `npm run build` | `wwwroot/umbraco/login` | `login.js` |

Both are `Microsoft.Build.NoTargets` projects (version pinned under `msbuild-sdks` in `global.json`): they compile nothing and only run the npm targets below. They use the `.esproj` extension, so MSBuild treats them as neither C# nor any other language and the solution lists them as JavaScript projects, and the global packages in `Directory.Packages.props` apply to `.csproj` projects only. `Umbraco.Cms.StaticAssets.csproj` references them with `ReferenceOutputAssembly="false"`, so building StaticAssets, or anything that depends on it such as `Umbraco.Web.UI`, builds them first. `DefineBackofficeAssets` and `DefineLoginAssets` in the StaticAssets project then register the built files as static web assets, and only do so when the asset folder exists.

## When They Build

Each project has targets that run only when an input file is newer than the target's output:

| Target | Runs | When |
|---|---|---|
| `RestoreBackoffice` | `npm ci` | `package-lock.json` is newer than `node_modules/.package-lock.json` |
| `BuildBackoffice` | `npm run build:for:cms` | a file in the backoffice source, config or lockfile is newer than `umbraco-package.json` |
| `RestoreLogin` | `npm ci --ignore-scripts` | as `RestoreBackoffice`, for the login |
| `BuildLogin` | `RestoreBackoffice`, then `npm run build` | a login file, or a backoffice `src/` file or lockfile, is newer than `login.js` |

- **The login depends on the backoffice source.** Its `tsc` compiles against the backoffice `src/` through the tsconfig paths, and needs the backoffice `node_modules` for `lit`, `rxjs` and UUI. That is why `BuildLogin` restores the backoffice and lists its source as inputs.
- **A skipped build says so.** `Report…UpToDate` prints "The backoffice is up to date, skipping its build" when the build target was skipped. Rebuild the project to force a build.
- **`SkipFrontendBuild` turns the targets off.** Set it to `true` in the root `Directory.Build.props`, or pass `-p:SkipFrontendBuild=true`, and both projects skip their restore and build and say so. The assets already in `wwwroot/` are still registered.
- **Deleted files don't trigger a build.** The check compares timestamps only, so removing a source file leaves the output looking current. Rebuild after deleting files.
- **CI.** The pipeline builds the backoffice and login projects in their own steps before the solution build, so a frontend failure shows in its own step log, and the solution build finds them up to date and skips.

## Clean and Preserve Markers

`dotnet clean` (and therefore Rebuild) removes `wwwroot/umbraco/backoffice` and `wwwroot/umbraco/login` through `CleanBackoffice` and `CleanLogin`. Cleaning StaticAssets cleans both, through its project references. To keep the assets, create a marker file in the repository root:

```bash
touch preserve.backoffice
touch preserve.login
```

## Build Commands (Manual)

```bash
cd src/Umbraco.Web.UI.Client
npm ci
npm run build:for:cms

cd src/Umbraco.Web.UI.Login
npm ci
npm run build
```
