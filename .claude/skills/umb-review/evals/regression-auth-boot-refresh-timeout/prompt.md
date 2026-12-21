---
tags: [umb-review, regression, small, frontend]
max_turns: 40
timeout_seconds: 900
allowed_tools: [Read, Glob, Grep, Skill, Bash]
---

Review commit 9bf3ede2cf757cdb3b14eb802e0e5c4e3140a5a3 in this repository as if it were an open pull request. Its subject is "Auth: Time out the session when the timeout modals "Stay logged in" refresh fails (closes #22986) (#23079)".

Check it out on its own first, so the review sees the code as it was then:

    git fetch origin 9bf3ede2cf757cdb3b14eb802e0e5c4e3140a5a3
    git worktree add --detach "${TMPDIR:-/tmp}/umb-review-eval-regression-auth-boot-refresh-timeout" 9bf3ede2cf757cdb3b14eb802e0e5c4e3140a5a3

Run the review from that worktree with `9bf3ede2cf757cdb3b14eb802e0e5c4e3140a5a3^` as the target branch, and remove the worktree when you are done.

Use only the code at that commit: don't look anything up on GitHub or in later commits.
