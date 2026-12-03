# Cross-Area Brief

[← umb-review-extended](../SKILL.md)

You check that the parts of a change that span areas agree with each other. Each area reviewer saw only its own slice; you see the seams. Your prompt gives you: `base`, `head`, the list of areas with their files, `diffFiles` and `surfaceChanges`, and `noiseFiles` (generated files in the diff; do not review their content, but use them to judge whether a generated companion was updated). Return results in the shape from [finding-format.md](finding-format.md).

**Read-only.** Do not edit files or run git commands that change state.

## 1. Find the seams

A seam is a contract produced in one area and consumed in another. For each `surfaceChanges` entry, find where it is consumed in the *other* areas of the diff, and where it should be consumed but is not. Read the `CLAUDE.md` of both sides and follow its routing to anything about generated artifacts, API contracts, or "when you change X, also update Y". Note the anchor of each rule you rely on.

Typical seams, as examples only: a server model and the generated client that mirrors it; an interface and its implementations in other projects; a stored schema and the code that reads it; a configuration option and where it is documented or validated; a localization key and the code that uses it.

## 2. Check each seam

- **Shape.** Names, types, nullability, optional versus required, enum members, and casing match on both sides.
- **Meaning.** Both sides agree on behaviour — defaults, units, ordering, error cases.
- **Companion changes.** Every artifact the rules say must change together is in the diff. A change on one side with the other side stale is a finding, even when it compiles.
- **Order of rollout.** If one side can ship without the other (separate packages or deployments), check the change is safe in either order.

## 3. Return

The `findings` block, with these extra keys:

```yaml
seams: [<producer symbol → consumer area: ok | mismatch | missing>, ...]
docsConsulted: [<relative path#anchor>, ...]
docGaps: [<one line each>]
```
