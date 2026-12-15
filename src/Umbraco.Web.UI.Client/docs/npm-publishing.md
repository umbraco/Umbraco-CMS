# npm Package Publishing

[← Umbraco Backoffice](../CLAUDE.md) | [← Monorepo Root](../../../CLAUDE.md)

How `@umbraco-cms/backoffice` is packed for npm: dependency hoisting, version range conversion, and what plugin developers need to know.

All dependencies are **peerDependencies** because importmap provides runtime code; npm provides types only. This gives plugins version flexibility (e.g., different pre-release versions).

## Dependency Hoisting & Version Ranges

The `npm pack` process (prepack hook) runs `devops/publish/cleanse-pkg.js` which:

1. **Collects dependencies** from all workspace subpackages
2. **Converts to peerDependencies** at the root level
3. **Intelligently adjusts version ranges** based on stability

### Version Range Conversion Logic

Uses the `semver` package (npm's own semver library) for robust parsing:

**Pre-release packages (0.x.y)**

```
Input:  ^0.99.0    or    0.99.0
Output: >=0.99.0 <1.0.0

Why: Pre-release caret (^0.99.0) only allows patch updates (0.99.x).
     Explicit range allows plugins to use 0.99.5 without conflicts.
```

**Stable packages with caret (major ≥ 1)**

```
Input:  ^3.3.1
Output: ^3.3.1    (kept as-is)

Why: Caret already implements the correct range: >=3.3.1 <4.0.0
```

**Stable exact versions (major ≥ 1)**

```
Input:  3.16.0    (from @tiptap/*)
Output: ^3.16.0

Why: Normalizes to conventional semver format
```

### Example Published peerDependencies

```json
{
	"peerDependencies": {
		"lit": "^3.3.1",
		"rxjs": "^7.8.2",
		"@umbraco-ui/uui": "^2.0.0",
		"monaco-editor": "^0.55.1",
		"@tiptap/core": "^3.16.0",
		"@hey-api/openapi-ts": ">=0.99.0 <1.0.0"
	}
}
```

## Plugin Developer Guide

When using `@umbraco-cms/backoffice`:

- **Declare dependencies explicitly** in your `package.json` (don't rely on transitive deps from backoffice)
- **Version ranges are flexible**: `>=0.99.0 <1.0.0` means you can use `0.99.0`, `0.99.5`, or `0.99.99`
- **Types come from npm**: TypeScript gets types from your declared versions
- **Runtime comes from importmap**: The actual code at runtime is managed by the backoffice (importmap)
- **Future compatibility**: When `@hey-api` hits `1.0.0`, the published range will automatically become `^1.0.0`

## Key Files

| File                                         | Purpose                                                                                                            |
| -------------------------------------------- | ------------------------------------------------------------------------------------------------------------------ |
| `package.json`                               | Root package: exports, workspace references, and `@hey-api/openapi-ts` for every workspace that generates a client |
| `devops/publish/cleanse-pkg.js`              | Script that runs during `npm pack` to hoist and convert versions                                                   |
| `devops/package/validate-hey-api-version.js` | Fails `package:validate` when the extension template's `@hey-api/openapi-ts` leaves the backoffice's range         |
| `src/external/*`                             | Dependency wrapper packages                                                                                        |
| `src/packages/core`                          | Generated backend API client and other utilities                                                                   |
