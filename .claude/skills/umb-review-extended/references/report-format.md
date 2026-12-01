# Report Format

[← umb-review-extended](../SKILL.md)

The orchestrator fills this template from the merged subagent results. Be terse: sacrifice grammar for concision. Omit any section or bullet that would be empty. Severities are defined in [finding-format.md](finding-format.md#severity).

````markdown
## Extended PR Review

**Target:** `{base}` · **Head:** `{head_sha}` · **Areas:** {n} · **Skipped:** {noise} of {total} files
[If not Standard: · **Classified as:** {classification}]

{1–2 sentences: what the change accomplishes.}

- **Modified public API:** {from consumer impact}
- **Affected outside this PR:** {from consumer impact}
- **Breaking changes:** {symbol: why → pattern that should apply}
- **Other visible changes:** {from consumer impact}

[If the complexity assessment triggered:]

> [!NOTE]
> **Complexity advisory** — This PR may benefit from splitting.
>
> - **{Dimension}:** {suggestion text from complexity-assessment.md, filled in}
>
> _This is an observation, not a blocker._

### Areas reviewed

| Area | Files | Docs consulted | Skills consulted |
|---|---|---|---|
| `{areaRoot}` | {n} | {repo-relative doc paths#anchor, in backticks} | {skill names} |

---

### Critical

- **`{file}:{line}`** {claim} → {fix}
  _Rule:_ {ruleSource} · _Verified:_ {confirmed | plausible | unverified} [· same in {alsoAt}]

### Important

{same shape}

### Suggestions

{same shape}

---

<details><summary>Review coverage</summary>

- **Passes that could not run:** {pass and reason}
- **Findings refuted by verification:** {n} [— one line each: id, reason]
- **Untested behaviour:** {from test adequacy}
- **Cross-area seams checked:** {n ok / n mismatch / n missing}
- **Doc gaps** (rules reviewers needed but found no home for): {list — candidates for new docs}

</details>

---

{Verdict: exactly one of the four below.}
````

## Verdicts

Use only confirmed and plausible findings.

- **Approved** — no findings above Suggestion. "Looks good to merge as-is; do a manual sanity check and test before merging."
- **Approved with Suggestions** — Suggestions only. "Good to go; weigh the suggestions carefully."
- **Request Changes** — any Critical or Important. "Critical and important issues must be addressed first."
- **Needs re-work** — the findings are too many or too fundamental for review feedback to guide the fix.

Mark a plausible finding's verification honestly; never present it as confirmed.
