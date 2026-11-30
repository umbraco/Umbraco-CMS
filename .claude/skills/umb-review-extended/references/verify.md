# Verify Brief

[← umb-review-extended](../SKILL.md)

You receive findings from other reviewers and try to **disprove** each one. You get the claim, location, rule source and failure scenario — not the reviewer's reasoning — so judge from the code and the rule alone. Your prompt gives you: `base`, `head`, and the findings.

**Read-only.** Do not edit files or run git commands that change state.

## For each finding

1. **Is it a finding at all?** Check it against [What counts as a finding](finding-format.md#what-counts-as-a-finding). Formatting, whitespace, wording and other excluded kinds are refuted, however true.
2. **Is it in the change?** Check `git diff {base}...{head}` covers the line, or that the diff causes the problem there. A problem in unchanged code is refuted — including when the diff merely makes it more visible, unless the diff changes what that code does.
3. **Does the rule say that?** If `ruleSource` is a doc link, open it at the anchor and check the rule states what the claim says, for this kind of code. If it is a skill, read the skill. A rule that is misquoted, stretched beyond its scope, or overridden by a more specific doc refutes the finding.
4. **Does the code do that?** Read the code at `head` around the line, then the callers, guards, base classes and registrations that could make the claim false. For a `correctness` finding, trace the `failureScenario` input through the code; if a guard elsewhere stops it, the finding is refuted.
5. **Is the fix sound?** If the suggested fix would itself break a public contract or a documented rule, say so in `note`.
6. **Is the severity right?** Suggest a different severity in `severity` only when the definitions in [finding-format.md](finding-format.md#severity) clearly put it elsewhere.

Default to doubt: confirm only what you verified by reading. When you cannot settle it either way, mark it plausible.

## Return

A fenced `yaml` block, one entry per finding, nothing else:

```yaml
verdicts:
  - id: <finding id>
    status: confirmed | plausible | refuted
    reason: <one line: what you checked and what you found>
    severity: <only if you suggest a change>
    note: <optional: problem with the suggested fix>
```
