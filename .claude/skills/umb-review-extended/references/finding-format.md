# Finding Format

[← umb-review-extended](../SKILL.md)

Every review subagent returns its findings in this shape and nothing else. The orchestrator merges them without re-reading code, so a finding has to stand on its own.

## Work in few turns

Every turn you take re-reads everything already in your context, so the number of turns is what a review costs. Without cutting any check:

- **Batch.** Issue independent reads and searches together in one turn — the brief and this file, the whole `CLAUDE.md` chain, all the docs you picked, all the changed files — instead of one per turn.
- **Read the diff once.** Your prompt lists `diffFiles`: saved diffs for your files. Read them instead of running `git diff`; do not fetch the same diff again. A finding's `line` is the line in the file at `head` (from the hunk header or `git show`), never a line number of the diff file.
- **Never repeat a command** whose output you already have.
- **Slice large output.** When a result is too large to return inline, read the part you need (a line range, a `grep` with context), not the whole saved file.

## What counts as a finding

- **Changed code only.** The issue must sit in lines this diff adds or changes, or be caused by them (a changed default that breaks an unchanged caller counts; an old bug in untouched code does not).
- **Substantive only.** Never report formatting, whitespace, comment grammar or wording, harmless redundant syntax, or duplication that causes no bug. Leave compile errors, missing imports and broken references to CI. The one exception: when a repository doc makes the exact bytes of a file a rule (for example a generated file that must be committed exactly as produced), a formatting change to that file is a finding, with that doc as `ruleSource`.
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
