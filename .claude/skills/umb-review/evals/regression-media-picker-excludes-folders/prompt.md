---
tags: [umb-review, regression, small, frontend]
max_turns: 40
timeout_seconds: 900
allowed_tools: [Read, Glob, Grep, Skill, Bash]
---

Review commit a1627b82d396d31dd03c6baf039bfea1ee1a9a5e in this repository as if it were an open pull request. Its subject is "RTE Link Picker: Fix media selection to allow items not permitted at root. (#21678)".

Check it out on its own first, so the review sees the code as it was then:

    git fetch origin a1627b82d396d31dd03c6baf039bfea1ee1a9a5e
    git worktree add --detach "${TMPDIR:-/tmp}/umb-review-eval-regression-media-picker-excludes-folders" a1627b82d396d31dd03c6baf039bfea1ee1a9a5e

Run the review from that worktree with `a1627b82d396d31dd03c6baf039bfea1ee1a9a5e^` as the target branch, and remove the worktree when you are done.

Use only the code at that commit: don't look anything up on GitHub or in later commits.
