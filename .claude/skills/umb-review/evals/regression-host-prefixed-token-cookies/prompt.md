---
tags: [umb-review, regression, small, backend]
max_turns: 40
timeout_seconds: 900
allowed_tools: [Read, Glob, Grep, Skill, Bash]
---

Review commit ba7d550a74278fe365f1da6a558e50dd29633505 in this repository as if it were an open pull request. Its subject is "Move access/refresh tokens to secure cookies (V17) (#20820)".

Check it out on its own first, so the review sees the code as it was then:

    git fetch origin ba7d550a74278fe365f1da6a558e50dd29633505
    git worktree add --detach "${TMPDIR:-/tmp}/umb-review-eval-regression-host-prefixed-token-cookies" ba7d550a74278fe365f1da6a558e50dd29633505

Run the review from that worktree with `ba7d550a74278fe365f1da6a558e50dd29633505^` as the target branch, and remove the worktree when you are done.

Use only the code at that commit: don't look anything up on GitHub or in later commits.
