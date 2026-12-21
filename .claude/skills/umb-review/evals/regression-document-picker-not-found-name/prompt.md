---
tags: [umb-review, regression, medium, frontend]
max_turns: 80
timeout_seconds: 1800
allowed_tools: [Read, Glob, Grep, Skill, Bash]
---

Review commit 15e28e470eab52e2dc56e2105e9915b03c8df176 in this repository as if it were an open pull request. Its subject is "Document Tree: Add card and table views (#23642)".

Check it out on its own first, so the review sees the code as it was then:

    git fetch origin 15e28e470eab52e2dc56e2105e9915b03c8df176
    git worktree add --detach "${TMPDIR:-/tmp}/umb-review-eval-regression-document-picker-not-found-name" 15e28e470eab52e2dc56e2105e9915b03c8df176

Run the review from that worktree with `15e28e470eab52e2dc56e2105e9915b03c8df176^` as the target branch, and remove the worktree when you are done.

Use only the code at that commit: don't look anything up on GitHub or in later commits.
