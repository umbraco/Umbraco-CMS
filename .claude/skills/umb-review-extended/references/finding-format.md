# Finding Format

[← umb-review-extended](../SKILL.md)

Every review subagent returns its findings in this shape and nothing else. The orchestrator merges them without re-reading code, so a finding has to stand on its own.

## What counts as a finding

- **Changed code only.** The issue must sit in lines this diff adds or changes, or be caused by them (a changed default that breaks an unchanged caller counts; an old bug in untouched code does not).
- **Substantive only.** Never report formatting, whitespace, comment grammar or wording, harmless redundant syntax, or duplication that causes no bug. Leave compile errors, missing imports and broken references to CI.
- **These are substantive, not style:** missing XML doc / JSDoc on a new public or exported member; a comment, branch or identifier in a shared layer that names one concrete implementation instead of describing the contract; an unused `using` the diff adds or leaves behind (only when confident — extension methods, attributes, `<see cref>`, `using static` and `#if` blocks hide real usage).
- **Non-breaking fixes only.** Never suggest a fix that itself changes public API surface in a way the repository's breaking-change rules forbid. Offer the non-breaking alternative.
- **Once per pattern.** Report a repeated issue once and list the other locations in `alsoAt`.

## Severity

| Severity | Meaning |
|---|---|
| **Critical** | Must fix before merge: security vulnerability, data loss, broken functionality, a breaking change that skips the documented pattern |
| **Important** | Should fix: architectural or documented-pattern violation, missing test for changed behaviour, performance problem, missing companion change (for example a generated artifact not regenerated) |
| **Suggestion** | Worth considering: readability, missing docs on public members, a simpler or more general alternative |

## Shape

Return a fenced `yaml` block:

```yaml
findings:
  - id: <area-short-name>-<n>          # unique within your result
    file: src/Path/To/File.cs
    line: 42
    severity: Critical | Important | Suggestion
    claim: <one sentence: what is wrong>
    ruleSource: <relative doc link with anchor | `<skill-name>` skill | correctness>
    evidence: <the code or doc text that shows it, quoted briefly>
    failureScenario: <concrete input or state → wrong result>
    fix: <concrete change; a short code snippet when it helps>
    alsoAt: [<file:line>, ...]          # optional
```

`ruleSource` is required. A finding that says code breaks a convention must point at the doc anchor or skill that states the convention, so the verifier can check the rule really says that. A finding about behaviour (a bug, a race, a missing null check) uses `correctness` and must have a concrete `failureScenario`. If you believe something is wrong but can find no rule for it and cannot describe a failure, do not report it as a finding — report it under `docGaps` if your brief asks for that.

Briefs may ask for extra top-level keys next to `findings` (for example `surfaceChanges`). Keep every value terse: no narrative, no file dumps.
