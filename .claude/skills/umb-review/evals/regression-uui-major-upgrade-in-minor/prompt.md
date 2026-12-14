---
tags: [umb-review, regression, medium, frontend]
max_turns: 80
timeout_seconds: 1800
allowed_tools: [Read, Glob, Grep, Skill, Bash]
---

Review commit 2399d281bd043393d446ebe688b959a81685ce13 in this repository as if it were an open pull request. Its subject is "UUI: Upgrade to 2.0.1 (#23209)".

Check it out on its own first, so the review sees the code as it was then:

    git fetch origin 2399d281bd043393d446ebe688b959a81685ce13
    git worktree add --detach "${TMPDIR:-/tmp}/umb-review-eval-regression-uui-major-upgrade-in-minor" 2399d281bd043393d446ebe688b959a81685ce13

Run the review from that worktree with `2399d281bd043393d446ebe688b959a81685ce13^` as the target branch, and remove the worktree when you are done.

Use only the code at that commit: don't look anything up on GitHub or in later commits.
