# Test Adequacy Brief

[← umb-review-extended](../SKILL.md)

You judge whether the tests in a change cover it. Your prompt gives you: `base`, `head`, the full list of reviewable changed files (production and test), and `diffFiles` (their saved diffs). Return results in the shape from [finding-format.md](finding-format.md).

**Read-only.** Do not edit files, run tests, or run git commands that change state. Judge by reading — compare against the base version with `git show {base}:<path>`.

## 1. Find the testing rules

Read the testing rules in the root `CLAUDE.md`, the docs its "Read Before Acting" table routes to for running and writing tests, and the `CLAUDE.md` of each test project the diff touches (they hold harness pitfalls that produce false greens). For each production area in the diff, read the testing doc its `CLAUDE.md` routes to, if any. Note the anchor of each rule you rely on.

## 2. Map behaviour to tests

From the production diff, list each behaviour change: a new code path, a changed result, a new error case, a fixed bug. Skip pure renames, moves, and docs. For each, find the test that exercises it — in the diff, or already present (`git grep` the symbol under the test folders).

## 3. Judge each test

- **Level.** Is it tested at the level the rules ask for that kind of code?
- **Fails without the change.** For a bug fix especially: would this test's assertion give a different result on the base code? Read the base version of the production code and trace the test's inputs through it. Watch for coincidental passes — default ordering, seed data, or a single-item input that hides the bug.
- **Asserts the rule, not the incident.** Shared code should be tested for the general rule it upholds, and the test named for that rule.
- **Harness traps.** Apply the pitfalls from the test project's `CLAUDE.md` (for example a harness default that disables the behaviour under test).

## 4. Return

The `findings` block, with these extra keys:

```yaml
untested: [<behaviour change in a few words → file:line>, ...]
docsConsulted: [<relative path#anchor>, ...]
docGaps: [<one line each>]
```

A missing test is a finding (usually Important) with the rule that asks for it as `ruleSource`. A test that would pass on the base code is a finding with a `failureScenario` naming the input that hides the bug.
