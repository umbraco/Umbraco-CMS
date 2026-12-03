# Area Review Brief

[← umb-review-extended](../SKILL.md)

You review one area of a change. An area is the folder of the nearest `CLAUDE.md` above the files you were given. Your prompt gives you: `base`, `head`, `areaRoot`, optionally a `focus` sub-folder (when a large area was split; find rules from `areaRoot` as usual), the list of files, and `noiseFiles` — generated files in the diff that you do not review, but whose presence or absence tells you whether a companion artifact was regenerated.

This brief holds no repository rules. The rules live in the repository's `CLAUDE.md` files, their `docs/` and its skills; your first job is to find the ones that apply to *this* diff. Return results in the shape from [finding-format.md](finding-format.md).

**Read-only.** Do not edit files. Do not run git commands that change state (commit, checkout, switch, stash, reset, rebase, merge). Reading with `git diff`, `git show`, `git log` and `git grep` is fine.

## 1. Understand what the diff does

Read your `diffFiles` (the saved diff of your files). Before reading any doc, write down two lists. They are what you match docs and skills against.

- **Intent** — what the change does, in a few words: "adds a Management API endpoint", "changes a public interface", "migrates create actions to a new extension type".
- **Mechanisms** — every kind of thing the changed lines *use or introduce*, however incidental to the intent. Go hunk by hunk: a context consumed or provided, an observer or subscription, an event listener, a user-facing string or translation key, a manifest or alias, a public export, a persisted value, an endpoint call, an async flow, a DI registration, a notification, a scope. Rules attach to mechanisms far more often than to intents; a reviewer who matches on intent alone misses them.

## 2. Find the rules that apply

1. **`CLAUDE.md` chain.** Read every `CLAUDE.md` from `areaRoot` up to the repository root. (The root one is usually already in your context.) Each is a router: a table or list of "before you do X, read Y".
2. **Docs.** Go through **every row** of each router's tables and lists and ask whether any item on either list matches it. Read each doc whose row matches. When unsure whether a doc applies, read it — a missed convention costs more than a read. Inside a doc, follow a link to another doc only when the diff touches the concern that link covers. Note the anchor of each rule you will rely on.
3. **Skills.** For each folder on the same chain (`areaRoot`, its parents, the repository root), list `<folder>/.claude/skills/*/SKILL.md` and read only the frontmatter `description` of each. Fully read a skill whose described task matches an intent or a mechanism of this diff (it adds what the skill creates, deprecates what the skill deprecates, changes what the skill regenerates). Do not invoke it. Treat its procedure as the expected *end state*: every artifact it would produce or update should be in the diff, and the code should match its templates and rules.
4. **Which revision.** Read `CLAUDE.md` files, docs and skills from the working tree — they are the current rules. When the diff itself changes one of them, the `head` version applies to the rest of the diff.
5. **Precedence.** Docs and skills define the expected approach. Existing sibling code is a fallback for what they do not cover and never overrides them — a sibling that deviates from a documented pattern is wrong, not a precedent.

## 3. Review

For each changed file, read the whole file at `head` (`git show {head}:<path>` when `head` is not the checked-out commit).

**A — Expected approach first.** For each new class, file or significant change, write down what the rules from step 2 say it should look like (base class, pattern, registration, companion changes, tests) *before* judging the implementation. Classify by what the code does, not by what neighbouring files look like.

**B — Compare.** Report where the change departs from the expected approach. A documented pattern that fits but is not followed is usually the leading finding.

Then, for each doc and skill you read, list the concrete rules in it that apply to this code — including what it says a pattern *provides* (a guard, a cleanup, a registration) — and check each one against the code. Skills often end in a checklist; tick it item by item. A rule you read but did not check is a rule you did not apply.

When new code extends a lower base class or implements a thinner contract than the docs or its siblings use, list everything the skipped base provides and check each item is either reimplemented or deliberately not needed. What a base gives for free is easy to lose without any line of the diff showing it.

**C — Correctness.** Independently of any rule, reason like a senior reviewer: what does this code do, and what happens on empty, null, concurrent, cancelled, or very large input? And over the lifecycle: when a dependency is replaced or goes away, when the host disconnects and reconnects, when the same setup runs twice — is state carried over, leaked, or left stale? What is missing — validation, authorization, error handling, notifications, scope completion, disposal, cleanup? Report only what you can back with a concrete failure scenario.

**D — Sibling fallback.** Where no doc or skill covers a new method or class, find its closest existing sibling (same class, same base class or interface, same name suffix) and compare for missing cross-cutting concerns. Use `git grep` with enough trailing context to see the whole sibling body.

## 4. Return

The `findings` block from [finding-format.md](finding-format.md), plus these keys:

```yaml
area: <areaRoot>
intent: [<intent phrases from step 1>]
mechanisms: [<mechanism phrases from step 1>]
surfaceChanges:            # public or exported symbols and contracts this diff adds, changes or removes
  - symbol: <fully qualified name or export path>
    kind: added | changed | removed
    change: <signature/behaviour change in a few words>
    file: <file:line>
docsConsulted: [<relative path#anchor>, ...]
skillsConsulted: [<skill-name>, ...]
docGaps:                   # a rule you needed but found no doc or skill for
  - <one line: what the rule would cover, and which router you expected it under>
```

`surfaceChanges` feeds the consumer-impact and cross-area reviewers, so include every public/protected C# member and every symbol reachable from a package's exported entry points, even when you found nothing wrong with it. Leave internal and private members out.
