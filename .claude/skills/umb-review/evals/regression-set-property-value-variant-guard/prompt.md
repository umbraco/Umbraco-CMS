---
tags: [umb-review, regression, medium, frontend]
max_turns: 80
timeout_seconds: 1800
allowed_tools: [Read, Glob, Grep, Skill, Bash]
---

Review commit 040a0d5e49d2cf8af64ad510eade185f27a0cc4b in this repository as if it were an open pull request. Its subject is "Document Workspace: Add CRUD and property value tests for document workspace context (#22621)".

Check it out on its own first, so the review sees the code as it was then:

    git fetch origin 040a0d5e49d2cf8af64ad510eade185f27a0cc4b
    git worktree add --detach "${TMPDIR:-/tmp}/umb-review-eval-regression-set-property-value-variant-guard" 040a0d5e49d2cf8af64ad510eade185f27a0cc4b

Run the review from that worktree with `040a0d5e49d2cf8af64ad510eade185f27a0cc4b^` as the target branch, and remove the worktree when you are done.

Use only the code at that commit: don't look anything up on GitHub or in later commits.
