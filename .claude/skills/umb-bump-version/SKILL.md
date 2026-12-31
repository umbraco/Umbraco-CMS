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

For major releases there's a sixth file, `templates/UmbracoProject/.template.config/starterkits.template.json`. Step 4 describes when and how it changes.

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

### 4. Update the Starter Kit Version (Major Releases Only)

Run this step only when the target is a major release: its minor and patch are both `0` (e.g. `19.0.0-beta1`, `19.0.0-rc`, `19.0.0`). Skip it for every other bump.

`templates/UmbracoProject/.template.config/starterkits.template.json` pins the `Umbraco.TheStarterKit` version that `dotnet new umbraco --starter-kit Umbraco.TheStarterKit` installs. It isn't tied to `version.json`, so it's easy to forget. For example, 19.0.0 needed a separate fix in [#25031](https://github.com/umbraco/Umbraco-CMS/pull/25031). The starter kit is released alongside each major, so it's updated in the same commit as the version bump.

1. Work out the starter kit version from the target's prerelease label. The starter kit usually has only one beta and one RC per major, so the number after the label is always `1`, however many CMS betas or RCs there are:

   | Target version | Starter kit version |
   |---|---|
   | `X.0.0-beta…` (e.g. `19.0.0-beta1`, `19.0.0-beta2`) | `X.0.0-beta1` |
   | `X.0.0-rc…` (e.g. `19.0.0-rc`, `19.0.0-rc1`, `19.0.0-rc2`) | `X.0.0-rc1` |
   | `X.0.0` | `X.0.0` |
   | any other prerelease label (e.g. `-preview`, `-alpha`) | no change. Mention this in the report. |

2. In the `StarterKitVersion` switch, find the case whose condition covers `UmbracoRelease == 'Latest' || UmbracoRelease == 'Custom'`. If its `value` already equals the version from the table, leave it. This is the usual case for later betas or RCs (`rc1` → `rc2`). Otherwise, replace the `value` with a targeted edit.
3. Leave the `LTS` case alone. It only moves when a new LTS major ships, so mention it in the report only if the target major is the new LTS.
4. If you changed the file, check that the version is on NuGet:

   ```bash
   curl -s https://api.nuget.org/v3-flatcontainer/umbraco.thestarterkit/index.json
   ```

   If the version isn't listed yet, keep the change. The starter kit is due alongside the release. Say in the report that it isn't published yet.

### 5. Verify

After all edits, grep for the target version value across the 5 files to confirm all updates landed correctly:

```bash
grep -n "\"version\": \"{version}\"" version.json src/Umbraco.Web.UI.Client/package.json src/Umbraco.Web.UI.Client/package-lock.json tests/Umbraco.Tests.AcceptanceTest/package.json tests/Umbraco.Tests.AcceptanceTest/package-lock.json
```

Expect exactly 7 matches (one per `package.json` and `version.json`, two per `package-lock.json`).

If step 4 changed the starter kit file, check that the Latest/Custom case now has the new value and the LTS case hasn't changed: `git diff templates/UmbracoProject/.template.config/starterkits.template.json`.

### 6. Stage and Commit

Stage only the changed files: the 5 files above, plus the starter kit file if step 4 changed it:

```bash
git add version.json src/Umbraco.Web.UI.Client/package.json src/Umbraco.Web.UI.Client/package-lock.json tests/Umbraco.Tests.AcceptanceTest/package.json tests/Umbraco.Tests.AcceptanceTest/package-lock.json
git add templates/UmbracoProject/.template.config/starterkits.template.json  # only if step 4 changed it
```

Then commit with the message `Bump version to {version}.` — replacing `{version}` with the target version:

```bash
git commit -m "Bump version to {version}."
```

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

For a major release, add the outcome of step 4. List the starter kit file with the others if it changed, and add one line:

```
Starter kit (Latest/Custom): 18.0.0 -> 19.0.0-rc1 (published on NuGet)
```

Other possible outcomes: `already 19.0.0-rc1, unchanged`, `18.0.0 -> 19.0.0 (not yet published on NuGet)`, or `unchanged, no starter kit mapping for the prerelease label "preview"`.
