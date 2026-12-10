---
name: umb-bump-version
description: Bump the Umbraco CMS version across all required files. Use when the user asks to bump, update, or set the version number — e.g., "bump version to 17.3.4", "set version to 18.0.0-rc", "update version". Accepts the target version as an argument.
argument-hint: <version> (e.g., 17.3.4, 18.0.0-rc)
---

# Bump Version - Umbraco CMS

Updates the Umbraco CMS version string across all files that track it.

**Do NOT use AskUserQuestion if a version argument is provided. Only ask if `$ARGUMENTS` is empty or cannot be parsed as a version.**

## Arguments

- `$ARGUMENTS` - Required: the target version string (e.g., `17.3.4`, `18.0.0-rc`)

## Files to Update

The following 5 files must be updated with the new version:

| # | File | Field |
|---|------|-------|
| 1 | `version.json` | `"version"` |
| 2 | `src/Umbraco.Web.UI.Client/package.json` | `"version"` |
| 3 | `src/Umbraco.Web.UI.Client/package-lock.json` | top-level `"version"` AND `packages[""].version` |
| 4 | `tests/Umbraco.Tests.AcceptanceTest/package.json` | `"version"` |
| 5 | `tests/Umbraco.Tests.AcceptanceTest/package-lock.json` | top-level `"version"` AND `packages[""].version` |

**Note**: For major version bumps (e.g., 17.x to 18.x), `src/Umbraco.Web.UI.Login/package.json` has a caret-ranged dependency on `@umbraco-cms/backoffice` (e.g., `^17.2.0`) that will need manual updating. This skill does not handle that — major bumps involve many other changes beyond version strings.

## Instructions

### 1. Parse and Validate the Version

Extract the version from `$ARGUMENTS`. It must be a valid semver-like string (e.g., `17.3.4`, `18.0.0-rc`, `17.4.0-preview.1`). If no version is provided or it cannot be parsed, ask the user for the target version.

### 2. Read the Current Version

Read `version.json` and extract the current `"version"` value. If the current version already equals the target version, report that the version is already set and stop — do not edit, stage, or commit anything.

Otherwise, display both versions:

```
Bumping version: {current} -> {target}
```

### 3. Update All Files

Update each of the 5 files listed above, replacing the old version with the new version. For each file:

- **`version.json`**: Replace the `"version"` value.
- **`package.json` files**: Replace the `"version"` value (near the top of the file).
- **`package-lock.json` files**: Replace BOTH the top-level `"version"` value AND the `"version"` inside the `"packages": { "": { ... } }` block. These are always in the first ~10 lines of the file.

Use targeted edits — do NOT rewrite entire files. Be precise to avoid changing version strings in dependency entries.

### 4. Verify

After all edits, grep for the target version value across the 5 files to confirm all updates landed correctly:

```bash
grep -n "\"version\": \"{version}\"" version.json src/Umbraco.Web.UI.Client/package.json src/Umbraco.Web.UI.Client/package-lock.json tests/Umbraco.Tests.AcceptanceTest/package.json tests/Umbraco.Tests.AcceptanceTest/package-lock.json
```

Expect exactly 7 matches (one per `package.json` and `version.json`, two per `package-lock.json`).

### 5. Stage and Commit

Stage only the 5 changed files:

```bash
git add version.json src/Umbraco.Web.UI.Client/package.json src/Umbraco.Web.UI.Client/package-lock.json tests/Umbraco.Tests.AcceptanceTest/package.json tests/Umbraco.Tests.AcceptanceTest/package-lock.json
```

Then commit with the message `Bump version to {version}.` — replacing `{version}` with the target version:

```bash
git commit -m "Bump version to {version}."
```

### 6. Major Release Checks

Run this step only when the target is a major release: its minor and patch are both `0` (e.g. `19.0.0`, `19.0.0-rc`, `19.0.0-beta1`). Skip it for every other bump.

These are checks, not edits. Report the outcome, but don't change any of these files in the version bump commit. The follow-up change usually goes to a different branch, and the package it points at may not be published yet.

#### 6.1 Starter Kit Version in the Project Template

`templates/UmbracoProject/.template.config/starterkits.template.json` pins the `Umbraco.TheStarterKit` version that `dotnet new umbraco --starter-kit Umbraco.TheStarterKit` installs. It isn't tied to `version.json`, so it's easy to forget when a major ships. For example, the 19.0.0 release needed a separate fix in [#25031](https://github.com/umbraco/Umbraco-CMS/pull/25031).

1. In the `StarterKitVersion` switch, read the `value` of the case whose condition covers `UmbracoRelease == 'Latest' || UmbracoRelease == 'Custom'`.
2. If its major matches the target major, report it as up to date.
3. Otherwise, list the versions published on NuGet for that major:

   ```bash
   curl -s https://api.nuget.org/v3-flatcontainer/umbraco.thestarterkit/index.json
   ```

   Then report a **warning** that gives the pinned value, the target major and the matching versions on NuGet (or that none are published yet). Say that the Latest/Custom case needs updating in a separate PR, as in #25031. For a stable target (`19.0.0`), recommend the stable starter kit release of that major. For a prerelease target, say that the update is normally made once the stable starter kit is published.

Leave the `LTS` case alone. It only moves when a new LTS major ships, so mention it only if the target major is the new LTS.

### 7. Report

Output a summary:

```
Version bumped to {version} in:
- version.json
- src/Umbraco.Web.UI.Client/package.json
- src/Umbraco.Web.UI.Client/package-lock.json
- tests/Umbraco.Tests.AcceptanceTest/package.json
- tests/Umbraco.Tests.AcceptanceTest/package-lock.json

Changes staged and committed.
```

For a major release, add the outcome of each check from step 6. Put any warnings last so they aren't missed:

```
Major release checks:
- Starter kit (Latest/Custom): ⚠️ pinned to 18.0.0; 19.0.0 is on NuGet. Update starterkits.template.json in a separate PR (see #25031).
```
