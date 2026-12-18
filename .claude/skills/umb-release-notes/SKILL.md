---
name: umb-release-notes
description: Improve a set of auto-generated GitHub release notes for an Umbraco CMS release. Cross-checks the notes against every PR carrying the release label, adds any that are missing, re-files every PR under the most appropriate category, strips purely-internal entries, and drafts an "Upgrade Notes" section that calls out dependency updates resolving security vulnerabilities and anything else to read before upgrading. Use whenever the user asks to tidy up, improve, complete, or recategorize release notes for a given version, or mentions a release-notes text file plus a version number.
argument-hint: <version> <path-to-generated-notes-file>
---

# Umbraco CMS - Improve Release Notes

Takes a file of auto-generated GitHub release notes and produces an improved version that:

1. **Is complete** — every merged PR carrying the `release/<version>` label appears.
2. **Is well-categorized** — every PR sits under the most appropriate heading.
3. **Is free of noise** — purely-internal entries of no value to a reader are removed.
4. **Flags what matters before upgrading.** A `## Upgrade Notes` section lists the dependency updates that resolve known security vulnerabilities, so they aren't hidden among routine bumps. It also lists other points a reader should know before upgrading.

The result is written to a **new** file alongside the input, so the user can diff the two.

**Run autonomously.** Do NOT use `AskUserQuestion` once the required arguments (version and input file path) are available — only ask if one of them is missing from `$ARGUMENTS` and cannot be inferred (see Arguments). Beyond that, make the categorization calls yourself using the rules below; if a handful are genuinely borderline, place them anyway and note the borderline ones in your closing summary so the user can override.

## Arguments

`$ARGUMENTS` contains two values:

1. **Version** — e.g. `17.5.0`, `18.1.0`. The GitHub label to search is `release/<version>` (so version `17.5.0` → label `release/17.5.0`).
2. **Input file path** — full path to the text file holding the auto-generated notes (e.g. `C:\Temp\release-17.5.0-rc.md`).

If either is missing, ask the user once for the missing value, then proceed.

## Prerequisites

Run `gh auth status`. If it fails, tell the user to authenticate `gh` (e.g. `gh auth login`) and stop — the skill needs the GitHub CLI to query PRs. The repo is always `umbraco/Umbraco-CMS`.

## Procedure

### 1. Read the input notes

Read the input file. Note its structure — it is GitHub's generated format:

- A leading HTML comment (`<!-- Release notes generated ... -->`).
- A `## What's Changed` heading followed by `### <emoji> <Category>` sub-headings, each with `* <title> by @<author> in <url>` bullets.
- A trailing `## New Contributors` section and a `**Full Changelog**: ...` line.

Extract the set of PR numbers already present (parse the `/pull/<number>` from each bullet). Preserve each existing bullet's **exact text** (title, author, URL) when you re-emit it — only its category placement may change.

### 2. Fetch every labelled PR

```bash
gh pr list --repo umbraco/Umbraco-CMS --label "release/<version>" --state closed --limit 1000 \
  --json number,title,author,labels,mergedAt \
  --jq '.[] | select(.mergedAt != null) | "\(.number)\t\(.author.login)\t\([.labels[].name] | join(", "))\t\(.title)"' | sort -n
```

This is the authoritative list of what the release *should* contain. Each row gives number, author, labels, title.

**Guard against silent truncation.** `gh pr list` caps at `--limit` without warning, so a large release could drop the overflow and the skill would still look "complete". Count the returned rows and compare against the limit:

```bash
gh pr list --repo umbraco/Umbraco-CMS --label "release/<version>" --state closed --limit 1000 --json number --jq 'length'
```

If this equals 1000, the limit was hit — raise `--limit` and re-fetch before continuing. Do **not** proceed on a truncated list.

### 3. Reconcile

- **Missing labelled PRs** (labelled but not in the input file): these must be **added**. Build a bullet as `* <title> by @<author> in https://github.com/umbraco/Umbraco-CMS/pull/<number>`.
  - **Author handle.** `<author>` in the template is the raw `.author.login` value — the bullet supplies the leading `@`, so do not prepend another. `gh`'s `.author.login` already returns bot accounts with the `[bot]` suffix as part of the login — Dependabot comes back as `dependabot[bot]`, not `dependabot` or `app/dependabot` (the `app/` form only appears in git committer metadata and CODEOWNERS, never in `gh`'s JSON). So the login is already in the right shape; use it verbatim (e.g. `.author.login` of `dependabot[bot]` renders as `@dependabot[bot]`, matching what GitHub's generator wrote for the existing bullets). The only thing to guard against is accidentally stripping or altering the `[bot]` suffix.
- **PRs in the file but not labelled**: keep them. The generated notes span a commit range (see the `Full Changelog` compare link), so they legitimately include backports / earlier-version PRs that lack the current label. For any of these you need to categorize, fetch its labels with:

  ```bash
  gh pr view <number> --repo umbraco/Umbraco-CMS --json number,title,labels \
    --jq '"\(.number)\t\([.labels[].name] | join(", "))\t\(.title)"'
  ```

Do **not** invent or alter the `New Contributors` section — carry it over verbatim. You cannot reliably recompute first-time contributors, so leave it as the generator produced it (mention this in the summary).

### 4. Categorize every PR

Use exactly these headings, in this order. Omit any heading that ends up with no entries.

| Heading | What goes here | Primary signal |
|---|---|---|
| `### 🙌 Notable Changes` | **Don't recategorize existing entries.** Label-driven — but still add any missing PR carrying this label here. | label `category/notable` |
| `### 💥 Breaking Changes` | **Don't recategorize existing entries.** Label-driven — but still add any missing PR carrying this label here. | label `category/breaking` |
| `### 📦 Dependencies` | Dependency bumps | label `dependencies`; or dependabot author |
| `### 🚀 New Features` | New user- or developer-facing capability | label `type/feature` / `category/feature`; or title introduces/adds a genuinely new capability |
| `### 🚤 Performance` | Performance improvements | label `category/performance`; or `Performance:` title prefix |
| `### 🌈 Accessibility Improvements` | A11y improvements (labels, contrast, keyboard) | label `category/accessibility` / `accessibility`; or clear a11y intent (e.g. "improve contrast", "missing labels") |
| `### 🐛 Bug Fixes` | Fixes to broken/incorrect behaviour | default for anything describing a fix |
| `### 🧪 Testing` | Test additions/changes only | label `category/test-automation` / `area/test`; or `E2E`/`QA`/"acceptance tests"/"unit test coverage"/"add tests" titles |
| `### 🛡️ Code Quality, Documentation and Refactoring` | Refactors, deprecations, API tidy-ups, XML/MD documentation, knowledge-base (`MD`) updates | label `category/refactor`; or titles about refactoring, deprecating, renaming, documenting, constants extraction, MD/CLAUDE.md content |
| `### 🧑‍💻 Developer Experience` | Things that improve the experience of developers building on or contributing to Umbraco — dev tooling, build/watch ergonomics, test mocks/harnesses, backoffice dev utilities | `Developer Experience` title prefix; dev tooling; mock/harness changes |

**Rules:**

- **Notable and Breaking are off-limits for recategorization** — never move a PR that is *already in the input file* into or out of these sections; they are driven purely by their labels and the generator placed them correctly. This does **not** exempt them from completeness: a PR discovered as missing in step 3 that carries `category/notable` or `category/breaking` must still be **added** under the matching section.
- Label signals beat title wording, except a `Performance:`/`Developer Experience:` title prefix is decisive for its section.
- A PR with both `type/feature` and `category/refactor` whose title clearly describes a refactor (e.g. "swap relative imports", "re-export type") belongs under Code Quality, not New Features.
- "Add ... tests"/"unit test coverage" → Testing, even if it also touches docs. If a PR adds XML documentation *and* tests, lead with where the title's emphasis lies (documentation → Code Quality; test coverage → Testing).
- When a PR is genuinely 50/50, pick the more reader-useful heading and list it in your closing summary as borderline.

### 5. Remove purely-internal noise

Drop entries that have **no value to anyone reading release notes** — pure repository plumbing with no shipped impact. Examples:

- Branch/merge maintenance ("Fix main branch after merge issue").
- CI/pipeline fixes that don't change the product.
- Reverts of changes that never shipped in a release.

**Keep** anything that ships in the product or genuinely helps developers building on Umbraco — that includes documentation/MD updates, dev tooling, and test mocks (those go to Code Quality or Developer Experience, they are *not* noise). When unsure whether something is noise, keep it and flag it in the summary rather than silently dropping it. List every removal in your closing summary.

### 6. Draft the Upgrade Notes

Readers often skim the `📦 Dependencies` section as routine. When a bump resolves a known vulnerability, the reader needs to know, because it can be a reason to upgrade sooner. This step brings those updates to the top of the notes, with anything else a reader should know before upgrading.

#### 6.1 Find dependency updates that resolve vulnerabilities

Check every PR that ends up under `### 📦 Dependencies`. Also check any PR in another section whose main change is a package version bump or pin.

1. **List the package changes.** For each PR, list every `package: from → to` change:
   - Dependabot titles give a single change (`Bump lodash from 4.17.23 to 4.18.1 in /src/Umbraco.Web.UI.Login`). Grouped Dependabot PRs ("Bump the npm_and_yarn group ... with 4 updates") list each change in the body.
   - For combined update PRs ("Dependencies: Update minor and patch versions", "Update npm dependencies for ..."), read the diff of the manifests: `gh pr diff <number> --repo umbraco/Umbraco-CMS`. Look at `Directory.Packages.props`, the `package.json` files and any `.csproj` with a version. Treat lock-file changes as transitive updates, and check them too when the title or body mentions security, a vulnerability, `npm audit` or a CVE/GHSA.
   - Read the PR body too. Pins added to clear a vulnerability warning usually name the advisory there.
2. **Look up advisories.** Query the GitHub Advisory Database for the **from** version of each package:

   ```bash
   gh api "/advisories?ecosystem=<npm|nuget>&affects=<package>@<from-version>&per_page=100" \
     --jq '.[] | "\(.ghsa_id)\t\(.cve_id)\t\(.severity)\t\(.summary)\t\([.vulnerabilities[] | select(.package.name | ascii_downcase == "<package-lowercase>") | .vulnerable_version_range + " -> " + (.first_patched_version // "none")] | join("; "))"'
   ```

   An advisory counts as **resolved by the bump** when the from version is in its vulnerable range and the to version isn't. The to version has to be at or above `first_patched_version`. If the from version is a floor rather than an exact version, use the version the previous release actually resolved, from the lock file or `Directory.Packages.props` on the base side of the diff. A PR that names a GHSA/CVE in its title or body counts too, even when the API lookup comes back empty. Record that advisory as stated.
3. **Decide whether it ships.** Release-note readers care about what ends up in their site. Something ships when it is a runtime NuGet dependency of a published package, or a runtime npm dependency bundled into the backoffice or login UI. Something doesn't ship when it's only a dev dependency, a build tool, or used by a test or acceptance-test project (`tests/...`). Only list shipped updates in the Upgrade Notes. Report non-shipped ones in the closing summary instead, so the user can decide.

#### 6.2 Collect other points to read before upgrading

Go through the final categorized list, the PR bodies, and the labels for anything a reader must know **before** upgrading, for example:

- Each entry under `### 💥 Breaking Changes`. Give a one-sentence summary of what changes for the reader and link to the PR.
- Changed defaults or behaviour that existing sites will notice, such as a setting that becomes opt-in or a changed default value.
- Migrations that may run for a long time on large databases, or that rebuild caches or indexes on first start.
- New minimum requirements (.NET SDK/runtime, database versions) or configuration that has to be added or changed.

Don't repeat the whole changelog. Only include a point if a reader would be worse off for missing it. If you find none, leave this part out.

#### 6.3 Compose the section

Place `## Upgrade Notes` directly after the leading HTML comment and before `## What's Changed`. If the input already has an `## Upgrade Notes` section (written by hand), keep its prose word for word and add your material below it. Don't duplicate points it already makes.

```markdown
## Upgrade Notes

<Short paragraphs for each point from 6.2, linking to the PR or documentation.>

### Security-related Dependency Updates

The following dependency updates in this release resolve published security vulnerabilities:

* `lodash` 4.17.23 → 4.18.1 (Login UI) resolves [GHSA-r5fr-rjxr-66jc](https://github.com/advisories/GHSA-r5fr-rjxr-66jc) (CVE-2026-4800, high), [GHSA-f23m-r3pf-42rh](https://github.com/advisories/GHSA-f23m-r3pf-42rh) (CVE-2026-2950, medium), in https://github.com/umbraco/Umbraco-CMS/pull/22334
```

- Write one bullet per package. Give the version change and, in brackets, where it ships when that isn't obvious (Login UI, backoffice, a named NuGet package). Then list each resolved advisory as a link with its CVE and severity, and finish with the PR URL.
- Order the bullets by highest severity first.
- Leave the PR's bullet in `### 📦 Dependencies` as it is. The Upgrade Notes add to it rather than move it.
- If no dependency update resolves a shipped vulnerability, leave out the sub-section. Leave out the whole `## Upgrade Notes` section if 6.2 also found nothing.

The Upgrade Notes are drafted prose for an external audience. Write them in the tone of the existing notes (see the [17.4.0-rc release](https://github.com/umbraco/Umbraco-CMS/releases/tag/release-17.4.0-rc) for an example), and tell the user in the summary that the section needs a human review before publishing.

### 7. Write the output

Write to a new file in the **same folder** as the input, named by appending ` - with updates` before the extension:

- Input `C:\Temp\release-17.5.0-rc.md` → Output `C:\Temp\release-17.5.0-rc - with updates.md`

Preserve the leading HTML comment, the `## What's Changed` heading, the `## New Contributors` section, and the `**Full Changelog**` line exactly. Only the `## Upgrade Notes` section (from step 6) and the `### <category>` groupings and their bullets change.

### 8. Report

Give a concise summary:

- Count of PRs added (with their numbers), and which categories they landed in.
- Notable recategorizations (PRs moved out of the catch-all Bug Fixes into Features/Performance/Testing/etc.).
- Every entry removed, with the one-line reason.
- Any borderline calls the user may want to override.
- The security-related dependency updates found, and any vulnerability fixes left out because they don't ship (dev/build/test only), with the reason.
- The other upgrade points you drafted, with a reminder that the Upgrade Notes section is a draft that needs a human review before publishing.
- The output file path.

## Verification

Before reporting done, confirm:

- Every PR number from step 2 is present in the output (except any you deliberately removed in step 5 — and those must be in the removal list).
- No PR appears under more than one heading.
- Notable and Breaking sections are byte-for-byte unchanged from the input.
- The header comment, New Contributors, and Full Changelog lines are intact.
- Every advisory listed under Upgrade Notes was confirmed for the actual from/to versions, either by the Advisory Database lookup or by the PR naming it. Never list one from the package name alone.
