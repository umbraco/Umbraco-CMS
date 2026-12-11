---
name: umb-merge-up
description: Merge one Umbraco CMS branch up into another (e.g. v17/dev → v18/dev, release/18.4.0 → release/19.0, release/19.0 → main) through a merge branch and PR. Creates `v{N}/task/merge-from-{source}` from the destination, merges the source, resolves every conflict against the destination's structure (asking for guidance where intent is unclear), sweeps for the silent breakages clean merges cause, verifies builds and tests, pushes and opens a PR describing the PRs merged up and the reconciliations made — then stops for CI and review. When the user says to continue, merges the branch into the destination locally, pushes, and confirms the PR closed as merged. Use when the user asks to merge up, merge a branch into another, or do a merge-up/merge-from between Umbraco release or dev branches. Does NOT apply to retargeting a contributor's PR (use umb-retarget-pr) or cherry-picking a single fix.
argument-hint: <source-branch> <destination-branch> (e.g., v17/dev v18/dev)
---

# Merge Up - Umbraco CMS

Changes flow up through the maintained lines: release branch → its dev branch, and older line → newer line (17 → 18 → 19/main). This skill does one such merge through a reviewable PR so CI runs on the exact result before it lands.

Two phases, separated by a hard stop:

1. **Prepare** (steps 1–8): build the merge branch, resolve, verify, push, open the PR, report. **Then stop.** The user monitors CI, reviews the write-up, may build and run the site locally, and tells you to continue.
2. **Land** (step 9): only after the user says so.

A clean auto-merge is **not** evidence of a correct merge. Most of the real work is in step 5, finding what git merged "cleanly" into something broken.

## Arguments

- `$ARGUMENTS`: the source branch, then the destination branch, e.g. `v17/dev v18/dev`, `release/18.4.0 release/19.0`, `release/19.0 main`. Strip any `origin/` prefix. If either is missing, ask.

**Merge branch name:** `v{D}/task/merge-from-{S}`, where:
- `{D}` is the major from the destination's `version.json` (`git show origin/{dest}:version.json`), so `main` resolves to its current major;
- `{S}` is the source's major for a dev branch (`v17/dev` → `17`), or the version for a release branch (`release/18.4.0` → `18.4.0`, `release/19.0` → `19.0`).

Examples: `v17/dev` → `v18/dev` gives `v18/task/merge-from-17`; `release/18.4.0` → `release/19.0` gives `v19/task/merge-from-18.4.0`; `release/19.0` → `main` gives `v19/task/merge-from-19.0`.

### Chained merge-ups

When asked for two hops at once (e.g. `v17/dev` → `v18/dev`, then `v18/dev` → `main`), run the skill once per hop, in order. Take the first hop's merge branch as the **source** of the second (`origin/v18/task/merge-from-17`, not `origin/v18/dev`), so the second PR carries the older line's changes too and CI tests the exact result. Name the second branch after the source line (`v19/task/merge-from-18`). Its PR body opens with "Merges `v18/task/merge-from-17` (#first) into `main`. That branch is `v18/dev` plus the latest `v17/dev`. This PR is based on #first and should be merged after it.", and lists the PRs merged up under "From `v17/dev` (via #first)" and "From `v18/dev`" (see #24734).

The first hop's reconciliations come up with its branch. Don't redo them, but check them against the second destination: a rename on the second line may need them adjusting again.

If the first branch gets more commits before landing (CI fixes, review changes), merge it into the second branch again and push, so the second PR still contains the first PR's head. Land them in order (step 9).

### Working in a worktree

If the user asks, or their checkout is busy, do the merge in a worktree: `git worktree add --detach ../{repo}-merge-up origin/{dest}`, then create the merge branch there (step 3). `cd` into a folder outside the session's working directories doesn't persist between calls, so start every command with `cd <worktree> &&` or use `git -C <worktree>`. A fresh worktree has no client `node_modules`; run `npm ci` in `src/Umbraco.Web.UI.Client` before any client step, and again after switching the worktree to a branch with a different lockfile. Revert any `mockServiceWorker.js` files that `npm ci` rewrites. Remove the worktree after landing (step 9).

## Required reading

- [`../_shared/major-version-landmarks.md`](../_shared/major-version-landmarks.md): structural changes between majors, known renames, and files each line keeps its own copy of. Read it before resolving anything in a cross-major merge. It tells you where the source's changes now live on the destination.
- Root `CLAUDE.md` §6 (obsoletion rules) and §11 (verification discipline).
- The `umb-update-openapi` skill, if the merge touches the Management API.

## Phase 1: Prepare

### 1. Preflight

```bash
gh auth status
git status --short          # must be clean, unless you work in a worktree (see above)
git fetch origin {source} {dest}
git rev-list --count origin/{dest}..origin/{source}   # 0 → nothing to merge; say so and stop
```

If the working tree isn't clean, stop and ask. Don't stash the user's work.

If a local or remote branch with the merge branch's name exists, delete it, after two checks:

1. **Open PR:** `gh pr list --head {merge-branch} --state open`. If there is one, that's probably someone's in-progress merge, so ask before deleting. Removing the remote branch closes their PR.
2. **Work that exists nowhere else:** list commits on the branch that are in neither the destination nor the source.

   ```bash
   git log --oneline origin/{merge-branch} --not origin/{dest} origin/{source}            # remote branch
   git log --oneline {merge-branch} --not origin/{dest} origin/{source} origin/{merge-branch}  # local-only commits
   ```

   If either lists commits, the branch holds work that would be lost, for example an earlier merge-up's resolutions that never landed. Show the commits and ask before deleting.

Once both checks are clear, or the user has agreed:

```bash
git branch -D {merge-branch} 2>/dev/null
git push origin --delete {merge-branch} 2>/dev/null
```

### 2. Inventory what's coming up

```bash
git log --no-merges --format='%h %s' origin/{dest}..origin/{source}
```

Squash-merged PRs appear as `Title (#NNNNN)`. Collect them for the PR description, and leave out commits that are themselves merges or merge-ups (`Merge ...`, `Merge-up: ...`). If a commit has no PR number, list it by subject. For each PR, skim what it changes (`gh pr view <n> --json title,files,body`): the files tell you which landmarks it may cross.

**Merge-up notes.** Authors record what to watch for when a PR merges up, in a `Merge-up notes` section of the PR description (a `##` or `###` heading, sometimes qualified, e.g. `### Merge-up notes (v18 / v19)`, and sometimes split into a sub-section per hop, e.g. **17 → 18**). Read that section in every PR's body. The heading varies: also look for `Merge-up note` and a bare `Merge-up`. Some authors write the note inline instead, e.g. "when this merges up, the conflict on `X.cs` should be resolved by keeping v18's deletion". So also search each body for "merge up", "merge-up", and the destination's branch or major (`v18`, `main`). If a PR was retargeted from another PR (its body says "Retargeted to … from #NNNNN"), read the original PR's description too.

Note down, per PR, the guidance that applies to this hop. Ignore sub-sections for other hops. The notes are a starting point, not a verdict: they were written when the PR was opened, against the destination as it was then, often without building it. Check each point against the destination as it is now. Follow it where it still holds. Where it doesn't (the code has moved, or a later PR already changed it), work out the right resolution and record the deviation and why.

### 3. Merge

```bash
git switch -c {merge-branch} origin/{dest}
git merge --no-ff --no-commit origin/{source}
git diff --name-only --diff-filter=U     # conflicted files
```

### 4. Resolve conflicts

For each conflicted file, understand both sides before editing:

```bash
git diff $(git merge-base HEAD MERGE_HEAD) MERGE_HEAD -- <file>   # what the source changed
git diff $(git merge-base HEAD MERGE_HEAD) HEAD -- <file>         # what the destination changed
```

Resolve by **applying the source's intent to the destination's code**, never by picking a side wholesale. Check the landmarks file for where the code now lives (for example, a v17 `ContentService` change may belong in v18's `PublishableContentServiceBase`). Where the PR that made the change has merge-up notes (step 2), apply them here.

Recurring patterns:

- **Obsolete constructor or method pairs** (§6.1/§6.2): keep the destination's signatures and parameter types, and add the source's new parameter to both. Re-check the usings the remaining obsolete constructor needs: the destination may have dropped them along with its own obsolete members.
- **Obsolete members scheduled for a version the destination has already shipped** (e.g. a v17 change "scheduled for removal in Umbraco 19" merging into 19.1): check the member on the destination before deciding.
  - The destination already removed it: drop it, along with any stray `: this(...)` arguments left over from a deleted constructor.
  - The destination still has it, typically as the existing public constructor the source just obsoleted: keep it, and change the removal to the next major ("Scheduled for removal in Umbraco 20"). Removing it now would be a binary breaking change within the destination's major. Apply the same version on every line the change merges through, so the message agrees across lines.
- **Taking one side of a file**: `git checkout --ours/--theirs -- <file>` only works on conflicted paths. On a file that merged cleanly it silently keeps the merged result. Use `git checkout HEAD -- <file>` (destination) or `git checkout MERGE_HEAD -- <file>` (source). To take the destination's version but keep other source PRs' changes to the same file (for example, when a source PR is a backport the destination already has), take the destination's version and replay the other PRs' commits on top: `git diff <commit>^ <commit> -- <file> | git apply --3way --index`.
- **"Keep both"** (both sides added something adjacent): keep both, in an order that makes sense. In client manifests and test files, re-read the result: a "keep both" can land inside the wrong object or `describe` suite. A test placed in a suite with a different `afterEach` can break the whole test run even though every test passes.
- **Migrations**: see the landmarks file's merge-up section (plan placement, re-runs for sites already past that point, no back-porting of newer states).
- **Files each line keeps its own copy of** (landmarks file): take the destination's version, or regenerate.

**Ask for guidance** (`AskUserQuestion`, one focused question with the options you see) when the right resolution depends on product intent rather than code: both sides changed behaviour differently, a source fix may not apply to the destination's redesigned feature, or porting it would need new design. Say what each side does and what you'd recommend. Don't guess at behaviour.

**Mirroring:** when the source changes document-specific code that has an element (v18+) or search-abstraction (v19+) counterpart on the destination, decide whether the counterpart needs the same change. If it does, make it, and record it as a reconciliation. If the change doesn't apply at all on the destination (e.g. it fixed the removed Examine integration), drop it, record why, and check whether the bug exists in the replacement. If it does, flag it to the user as needing its own fix.

### 5. Sweep for silent breakage

Do all of these, even when there were no conflicts:

1. **Merge-up notes.** Go through every note collected in step 2 and confirm it has been dealt with, including notes for files that merged cleanly. Notes often describe exactly that case, e.g. an element counterpart that needs the same change, or a member to obsolete on the destination.
2. **Completeness.** List files the source changed (`git diff --name-only $(git merge-base HEAD MERGE_HEAD) MERGE_HEAD`). For each one the destination also changed, compare the staged result with both sides. Pay attention to renames and file splits: git records the new file as an add, so the destination's edits to the original file can vanish without a conflict.
3. **Renamed and deleted APIs in clean-merged additions.** Grep the merged diff (`git diff --cached HEAD`) for the "older line" names in the landmarks file's renames table, and for any type the destination deleted. Pay particular attention to tests: an obsolete method still compiles, but a Moq setup on it never matches. Also look for imports and usings the destination removed along with old code. New source code that relies on one merges cleanly without it, for example a new `UmbDeprecation` warning in a file where the destination's deprecation cleanup removed the `UmbDeprecation` import. The build or `tsc` catches these, but only if you compare against the destination's baseline (step 6).
4. **Package and project files.** Check `git diff --cached HEAD --stat | grep -iE 'csproj|props|package.json'`. Look for duplicate `PackageReference`s, resurrected pins, and versions moving backwards. Keep the higher version of any package both sides changed.
5. **Files each line keeps its own copy of.** Confirm every one in the landmarks list is the destination's copy, or has been regenerated.
6. **Generated artefacts.** If the merged changes touch Management API controllers or models, regenerate `OpenApi.json` and the client on this branch (`umb-update-openapi`), after the build passes. If localization keys were added, regenerate the known-keys files (`npm run generate:localization-keys`); a diff of line endings only means they're already in sync, so revert it.

   The spec must come from a backend built from the merge branch:
   - Don't reuse a server that's already answering on 44339. That's usually the user's dev site, running another checkout, and its document is wrong for this branch.
   - Start the backend from the merge branch on a free port, with `--no-build` after a fresh build. A worktree has no database, so give it an unattended SQLite install through environment variables: `ConnectionStrings__umbracoDbDSN='Data Source=|DataDirectory|/MergeUp.sqlite.db;Cache=Shared;Foreign Keys=True;Pooling=True'`, `ConnectionStrings__umbracoDbDSN_ProviderName=Microsoft.Data.Sqlite`, `Umbraco__CMS__Unattended__InstallUnattended=true`, and the `UnattendedUserName`, `UnattendedUserEmail` and `UnattendedUserPassword` settings (any throwaway values). The database lands in the ignored `umbraco/Data` folder.
   - Pass `generate:openapi` the **full document URL**, not just the host. The path differs by line: `/umbraco/openapi/management.json` from 18, `/umbraco/swagger/management/swagger.json` on 17 (the script's default; see `DEFAULT_URL` in `devops/openapi/index.js`).
   - Stop the backend afterwards.

   In a cross-major merge, the merged `OpenApi.json` carries the older line's generator output, e.g. Swashbuckle's `oneOf` wrappers merged into an 18+ document. After regenerating, the spec should differ from the destination's only by the merged endpoints.

### 6. Verify

- **Build** the solution, or at least every project touched, plus the test projects. Do a fresh build, and don't pipe the output in a way that hides the exit code. A running local site's file locks (MSB3021) can mask real compile errors, so look for non-lock errors.
- **Run tests** for the areas the merged PRs touched: the unit and integration tests they added or changed, plus any tests around your reconciliations. A test you added for a reconciliation must fail without it.
- **Client** (if client files were merged): `npx tsc --noEmit` from `src/Umbraco.Web.UI.Client`. New mock data files from an older line often lack properties the newer line's models require. Compare the errors against the destination's baseline: some errors may already exist there, and only new ones are yours. Run eslint on the changed `src` files (CI lints `src` only). Run client unit tests for the touched areas. The browser runner usually times out on a cold start locally ("Browser tests did not start after 20000ms"), which is a timeout, not a failure. Run it with a temporary config next to the default one, `web-test-runner.tmp.config.mjs`, containing `import devConfig from './web-test-runner.dev.config.mjs'; export default { ...devConfig, testsStartTimeout: 180000, browserStartTimeout: 180000, testsFinishTimeout: 180000, concurrency: 1 };`, via `npx web-test-runner --config ./web-test-runner.tmp.config.mjs --files "<globs>"`. Delete the config afterwards.
- Remove unused usings from the C# files you modified (root `CLAUDE.md` §11).

### 7. Commit, push, open the PR

Commit the merge with conflict resolutions and reconciliations included. Keep git's default message (`Merge branch '{source}' into {merge-branch}`), or for a remote-tracking source write it the same way without the `origin/` prefix. Fixes found later (for example from CI) go in follow-up commits with conventional messages.

```bash
git commit --no-edit        # or: git commit -m "Merge branch '{source}' into {merge-branch}"
git push -u origin {merge-branch}
gh pr create --base {dest} --head {merge-branch} --title "<title>" --body-file <scratch file>
```

**Title:** `Merge-up: Merge {source} into {dest}`, following the repository's "Area: Description" PR naming convention. When there are notable reconciliations, add the headline areas in parentheses, e.g. `Merge-up: Merge v17/dev into v18/dev (tree batch endpoints, domain routing from publish status)`.

**Body** (see #24733 for a full example):

```markdown
Merges `{source}` into `{dest}`.

## PRs merged up

- #NNNNN Title
- ...

## V{D} reconciliations

**<Area or PR>**
- What differed on `{dest}`, and what was done (ported to X, mirrored to elements, kept destination's signature, dropped because…).
- Where the PR had merge-up notes: say they were followed, or what was done differently and why.

**Other**
- Smaller items, regenerated files, follow-ups for the user (e.g. a bug that needs its own fix on this line).

## Testing

- What was built and run, with pass counts; client checks and any pre-existing failures; what couldn't be run locally.

🤖 Generated with [Claude Code](https://claude.com/claude-code)
```

Use the destination's major in the reconciliations heading. If nothing needed reconciling, say "Merged cleanly; no reconciliations needed." Keep the Testing section short.

Strip closing keywords from the listed titles (`(closes #NNNNN)`, `fixes`, `resolves`). In the PR body, GitHub reads them as instructions to close those issues when the merge reaches the default branch.

### 8. Report and stop

Tell the user:
- the PR link and the branch;
- the PRs merged up (count, plus any notable ones);
- the reconciliations made, and any decisions they guided;
- the PRs with merge-up notes, and any note that wasn't followed as written, with the reason;
- verification results, including what wasn't run;
- anything they should check: areas worth testing on a running site, follow-up fixes needed on this line.

Then stop. Don't land the merge. The user will monitor CI, review, possibly build and run the branch locally, and ask you to continue.

## Phase 2: Land (only when the user says to continue)

### 9. Merge into the destination and push

Do every check before changing anything locally. Land the commit CI tested: `origin/{merge-branch}`, not the local branch, which may be stale if the user or a reviewer pushed fixes to it.

```bash
git fetch origin {dest} {merge-branch}
git rev-parse origin/{merge-branch}                    # must equal the PR's head: that's the commit CI tested
gh pr view {pr} --json headRefOid --jq .headRefOid
gh pr checks {pr}                                      # required checks passed; if not, report and stop (unless the user says to land without waiting)
git merge-base --is-ancestor origin/{dest} origin/{merge-branch} && echo "dest unchanged"
```

If the ancestor check fails, `{dest}` has moved since the merge branch was created, and landing now would create a merge commit CI never tested. Stop and ask: either merge `origin/{dest}` into the merge branch, push it and wait for CI again (going back to steps 4–8 for any new conflicts), or land it anyway with `git merge --no-ff origin/{merge-branch}` in place of the fast-forward below.

When all checks pass:

```bash
git switch {dest}
git merge --ff-only origin/{dest}             # bring the local destination up to date
git merge --ff-only origin/{merge-branch}     # the destination becomes exactly the tested commit
git push origin {dest}
```

If the push is rejected (someone pushed in the meantime), fetch and re-assess. Never force-push a shared branch.

Then verify and clean up:

```bash
gh pr view {pr} --json state,mergedAt     # expect MERGED: GitHub closes the PR when its commits reach the base
git branch -d {merge-branch}
```

If the PR shows as closed but not merged, or is still open, report it rather than closing it by hand. Report the final state: destination pushed at `<sha>`, PR merged, local branch deleted.

For chained merge-ups, land the first PR fully (including the PR check) before starting the second. If you worked in a worktree, land from it: the destinations usually aren't checked out there, so `git switch {dest}` works. Remove the worktree afterwards with `git worktree remove --force <worktree>`. It holds only ignored files by then (`node_modules`, build output, the temporary database), so confirm `git status --short` is empty first.
