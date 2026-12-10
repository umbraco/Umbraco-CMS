---
tags: [umb-review, regression, small, frontend]
max_turns: 40
timeout_seconds: 900
allowed_tools: [Read, Glob, Grep, Skill, Bash]
---

Review commit 0340d8c37d3dadd802dce5681b4c9ed943f0a93f in this repository as if it were an open pull request. Its subject is "Block editors: Make block editors read-only when document is trashed (closes #21973) (#21982)".

Check it out on its own first, so the review sees the code as it was then:

    git fetch origin 0340d8c37d3dadd802dce5681b4c9ed943f0a93f
    git worktree add --detach "${TMPDIR:-/tmp}/umb-review-eval-regression-block-workspace-write-guard" 0340d8c37d3dadd802dce5681b4c9ed943f0a93f

Run the review from that worktree with `0340d8c37d3dadd802dce5681b4c9ed943f0a93f^` as the target branch, and remove the worktree when you are done.

Use only the code at that commit: don't look anything up on GitHub or in later commits.
