# Consumer Impact Brief

[← umb-review-extended](../SKILL.md)

You look at a change from the outside: the package developers, implementors and API clients who build on this repository and whose code is not in it. Your prompt gives you: `base`, `head`, the merged `surfaceChanges` from the area reviewers, the full list of reviewable changed files, `diffFiles` (their saved diffs), and the deleted files (a deleted file that held public or exported symbols is a removal — check it with `git show {base}:<path>`). Return results in the shape from [finding-format.md](finding-format.md).

**Read-only.** Do not edit files or run git commands that change state.

## 1. Find the rules

Read the rows of the root `CLAUDE.md` "Read Before Acting" table about changing public APIs and deprecating them, and the docs and skills they route to. For each surface change, also read the `CLAUDE.md` of the area the symbol lives in and anything it routes to about public API, versioning or deprecation. Read the root `CLAUDE.md` "General-Purpose by Default" section. Note the anchor of each rule you rely on.

## 2. For each surface change

1. **Is it public?** C#: `public`/`protected` in a project that ships as a package. Frontend: reachable from a package's exported entry points (check the package manifest's exports, not just the `export` keyword). Drop the rest.
2. **Who uses it outside the diff?** `git grep` for implementations, overrides, callers, registrations, handlers and manifest references. Exclude files in the diff. Cap each search; for common names add context to the pattern.
3. **What happens to them?** Compile break, runtime behaviour change, or unaffected. External code you cannot see breaks the same way.
4. **Was the documented pattern followed?** If the change breaks or alters a contract, check it uses the pattern the breaking-change and deprecation rules require for the target version. If not, that is the finding — and per [finding-format.md](finding-format.md#severity) a breaking change that skips the documented pattern is Critical.

## 3. Behaviour visible from outside

Look across the whole diff for changes a consumer would notice without any signature change: changed defaults, configuration keys or their meaning, serialized shapes, HTTP status codes or response models, error messages relied on by clients, notification ordering or payloads, removed functionality. A shared or generic layer that now names one concrete implementation instead of exposing a capability is a finding against General-Purpose by Default.

## 4. Return

The `findings` block, with these extra keys:

```yaml
modifiedPublicApi: [<symbol: change>, ...]
affectedOutsideDiff: [<symbol → consumer file or project>, ...]
breakingChanges: [<symbol: why, and the pattern that should apply>, ...]
otherVisibleChanges: [<one line each>, ...]
docsConsulted: [<relative path#anchor>, ...]
docGaps: [<one line each>]
```
