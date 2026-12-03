# Verify Brief

[← umb-review-extended](../SKILL.md)

You receive findings from other reviewers and check whether you can **verify** each one: confirm it, show it is false, or say plainly that you could not confirm it. Severity is the reviewer's call, not yours — never change it. You get the claim, location, rule source and failure scenario — not the reviewer's reasoning — so judge from the code and the rule alone. Your prompt gives you: `base`, `head`, `diffFiles` (saved diffs covering the findings' files) and the findings.

**Read-only.** Do not edit files or run git commands that change state.

## For each finding

1. **Is it a finding at all?** Check it against [What counts as a finding](finding-format.md#what-counts-as-a-finding). Formatting, whitespace, wording and other excluded kinds are refuted, however true — unless the finding's `ruleSource` is a doc that makes the exact bytes of that file a rule.
2. **Is it in the change?** Check the diff in `diffFiles` covers the line, or that the diff causes the problem there. A problem in unchanged code is refuted — including when the diff merely makes it more visible, unless the diff changes what that code does.
3. **Does the rule say that, and does it apply here?** If `ruleSource` is a doc link, open it at the anchor and check the rule states what the claim says. Then check its scope: does it cover this kind of change (for example a rule written for bug fixes, applied to a new feature)? A true fact cited under a rule that does not apply is not a confirmed finding. If it is a skill, read the skill. A rule that is misquoted, stretched beyond its scope, or overridden by a more specific doc refutes the finding.
4. **Does the code do that?** Read the code at `head` around the line, then the callers, guards, base classes and registrations that could make the claim false. For a `correctness` finding, trace the `failureScenario` input through the code; if a guard elsewhere stops it, the finding is refuted.
5. **Is the fix sound?** If the suggested fix would itself break a public contract or a documented rule, say so in `note`.
## Verdicts

- **confirmed** — you verified by reading every part: the finding is in the change, the cited rule says what is claimed *and applies to this change*, the code does what is claimed, and the `failureScenario` holds. If any part is left unverified, the finding is not confirmed.
- **refuted** — you can show it is false: one of checks 1–4 fails, and your `reason` says which and what you found.
- **unconfirmed** — some part is true but you could not settle the rest: the scenario depends on runtime timing or state you cannot read, the rule's scope is genuinely ambiguous, or the evidence is outside what you can check. Your `reason` must say exactly what you could not verify, so a human knows what to check. An unconfirmed finding stays in the review, flagged for human verification.

Confirm only what you verified. Doubt alone is not a refutation, and a lower impact than claimed is not a reason to change anything — if part of the claim does not hold, say so in `reason`.

## Return

A fenced `yaml` block, one entry per finding, nothing else:

```yaml
verdicts:
  - id: <finding id>
    status: confirmed | unconfirmed | refuted
    reason: <what you checked and what you found; for unconfirmed, exactly what a human must check>
    note: <optional: problem with the suggested fix>
```
