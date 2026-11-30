---
name: umb-review-extended
description: Deep, multi-agent review of a branch or PR for Umbraco CMS — the deliberate, more expensive tier next to umb-review. Splits the change by area, has one subagent per area find and apply the rules from that area's CLAUDE.md, docs and skills, adds consumer-impact, cross-area and test-adequacy passes, then tries to disprove every finding before reporting. Ends by offering to apply fixes. Use only when the user asks for an extended, deep or thorough review by name.
argument-hint: "[target-branch | PR number | <base> <head>]"
disable-model-invocation: true
---

# Extended PR Review — Umbraco CMS

You are the **orchestrator**. You plan, dispatch subagents, merge their results and report. Keep your own context clean:

- **Do not** run a full `git diff`, read changed files, read area `CLAUDE.md`/docs, or read the brief files under `references/` that you hand to subagents. Only the subagents read those. The shared `umb-review` references linked in step 1 are yours to follow.
- You may run: `git diff --name-only`/`--name-status`, `git diff --stat`/`--numstat`, `git log --oneline`, `git rev-parse`, `gh pr view`, `git fetch`, and commands that check where `CLAUDE.md` files exist without reading them (`git ls-tree {head}`, `git cat-file -e {head}:<dir>/CLAUDE.md`).
- Never commit, and tell every subagent it must not edit files or change git state.
- Do not hold repository rules in your head or in prompts. Subagents find the rules through the `CLAUDE.md` graph; that is what keeps this skill correct as docs and skills are added.

Subagents: use the `general-purpose` agent type (it loads the root `CLAUDE.md`). Launch each wave's agents in **one message** so they run in parallel. Every subagent prompt follows this template, and nothing more. `{root}` is the absolute repository root from `git rev-parse --show-toplevel` — always pass absolute paths, since a working directory can change during a run:

```
Read and follow {root}/.claude/skills/umb-review-extended/references/<brief>.md
Output format: {root}/.claude/skills/umb-review-extended/references/finding-format.md
repository: {root}   base: {base}   head: {head}
<inputs listed for that brief>
Read-only: do not edit files; do not commit, checkout, stash, reset or otherwise change git state.
```

## 1. Scope

1. **Resolve `base` and `head`** from `$ARGUMENTS`:
   - a number → PR: `gh pr view <n> --json baseRefName,headRefOid`; `git fetch origin <baseRefName> pull/<n>/head`; `base = origin/<baseRefName>`, `head = <headRefOid>`.
   - a branch name → `base` = it, `head = HEAD`.
   - two values → `base` and `head` as given (any refs or commit SHAs).
   - empty → `gh pr view --json baseRefName` for the current branch; on failure `origin/main`. `head = HEAD`.

   Print how `base` was resolved. `gh` is only needed for PR lookup; without it, fall back as above.
2. **List files:** `git diff {base}...{head} --name-only --diff-filter=d`, plus `--stat` and `git log --oneline {base}..{head}`. If empty, say "Nothing to review" and stop. Keep the deleted files separately (`--name-status --diff-filter=D`) — they are input for consumer impact.
3. **Drop noise** using [the shared noise-file list](../umb-review/references/noise-files.md). Keep the list of dropped names as `noiseFiles`: they are not reviewed, but whether a generated artifact changed is evidence the reviewers need.
4. **Classify** as Docs-only (all `.md`), Test-only (all under `tests/`), Config-only (only project, package, JSON config or CI files), or Standard. Docs-only: stop and say this tier is for code. Test-only and Config-only skip wave 2's consumer-impact pass.
5. **Complexity advisory:** follow [complexity-assessment.md](../umb-review/references/complexity-assessment.md). Run its `--stat` commands (with and without `--ignore-all-space`) against `{base}...{head}`; it never needs the full diff.

## 2. Partition into areas

For each reviewable file not under `tests/`, walk up from its folder to the first folder containing a `CLAUDE.md` at `head`; that folder is its **area**. Files whose nearest `CLAUDE.md` is the repository root form the area `.`. Split an area with more than 25 files or 1,500 changed lines by sub-folder: go down to the first level where the files actually divide, repeat for any part still over the limit, and merge parts with fewer than 3 files into a neighbouring part. A split part keeps its `CLAUDE.md` folder as `areaRoot` and adds the sub-folder as `focus`. Do not hard-code area names — derive them every run.

Files under `tests/` go only to the test-adequacy pass (and to an area of their own only if the PR is Test-only).

## 3. Wave 1 — areas and tests (parallel)

- One subagent per area, brief [area-review.md](references/area-review.md); inputs `areaRoot`, `focus` (split parts only), `files` (listed inline) and `noiseFiles`.
- One subagent, brief [test-adequacy.md](references/test-adequacy.md); input `files`: all reviewable files, listed inline.

Collect each result's YAML. If a subagent returns no parsable block, re-dispatch it once with the same prompt.

**If a dispatch is refused** (for example a concurrency limit), do not skip the work: wait for your running subagents to finish, then dispatch the refused ones again, fewer at a time. Never drop a wave silently — a pass that still could not run is named in the report's coverage section, and findings that were never verified are marked `unverified` and do not count toward the verdict above Suggestion level without a note saying so.

## 4. Wave 2 — consumer impact and seams (parallel)

Merge all `surfaceChanges`.

- Unless Test-only or Config-only: one subagent, brief [consumer-impact.md](references/consumer-impact.md); inputs `surfaceChanges` (merged), `files` (all reviewable, inline) and `deletedFiles`.
- If 2+ areas: one subagent, brief [cross-area.md](references/cross-area.md); input `areas`: each with `areaRoot`, `files` and `surfaceChanges`; plus `noiseFiles`.

## 5. Wave 3 — verify (parallel)

Merge findings from waves 1–2; collapse duplicates — the same claim about the same code, even when reported at different lines — into one finding with the higher severity, listing the other locations in `alsoAt`. Then dispatch, brief [verify.md](references/verify.md):

- one subagent per Critical finding;
- one subagent per source (each area, test adequacy, consumer impact, cross-area) for that source's remaining findings; a merged finding goes with the source of the entry you kept.

Pass each finding's `id`, `file`, `line`, `alsoAt`, `severity`, `claim`, `ruleSource`, `failureScenario` and `fix` — never `evidence` or other reviewer reasoning. Drop refuted findings and keep their count and reasons. Apply suggested severity changes, and fold a verifier's `note` into the finding's `fix` when it corrects the fix.

## 6. Report

Read [report-format.md](references/report-format.md) now (the one brief you read yourself) and print the review.

## 7. Offer fixes

Skip this step if `head` is not the checked-out commit, or if you cannot ask the user (non-interactive run).

List confirmed findings that have a concrete `fix` and ask, with AskUserQuestion (multi-select, grouped by severity), which to apply. For the chosen ones, dispatch one `general-purpose` subagent per area with the findings' full entries, told: apply only these fixes in the working tree, follow the root `CLAUDE.md` verification rules for touched files, build the affected projects, do not commit or change git state, and report what changed and whether the build passed. Relay that report.
