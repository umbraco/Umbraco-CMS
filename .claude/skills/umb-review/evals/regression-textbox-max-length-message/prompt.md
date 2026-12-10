---
tags: [umb-review, regression, small, frontend]
max_turns: 40
timeout_seconds: 900
allowed_tools: [Read, Glob, Grep, Skill, Bash]
---

Review commit d8c03c426ee69ea2fa69709c61b11d15b09e60e0 in this repository as if it were an open pull request. Its subject is "Property Editors: Fix localization of user-provided labels (closes #20974) (#21045)".

Check it out on its own first, so the review sees the code as it was then:

    git fetch origin d8c03c426ee69ea2fa69709c61b11d15b09e60e0
    git worktree add --detach "${TMPDIR:-/tmp}/umb-review-eval-regression-textbox-max-length-message" d8c03c426ee69ea2fa69709c61b11d15b09e60e0

Run the review from that worktree with `d8c03c426ee69ea2fa69709c61b11d15b09e60e0^` as the target branch, and remove the worktree when you are done.

Use only the code at that commit: don't look anything up on GitHub or in later commits.
