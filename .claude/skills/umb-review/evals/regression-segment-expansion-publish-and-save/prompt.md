---
tags: [umb-review, regression, large, frontend]
max_turns: 150
timeout_seconds: 3600
allowed_tools: [Read, Glob, Grep, Skill, Bash]
---

Review commit cfb7b37c453a4e40290a10cae0bb574b06ba7d83 in this repository as if it were an open pull request. Its subject is "Variation: Rethink the segment model (#23060)".

Check it out on its own first, so the review sees the code as it was then:

    git fetch origin cfb7b37c453a4e40290a10cae0bb574b06ba7d83
    git worktree add --detach "${TMPDIR:-/tmp}/umb-review-eval-regression-segment-expansion-publish-and-save" cfb7b37c453a4e40290a10cae0bb574b06ba7d83

Run the review from that worktree with `cfb7b37c453a4e40290a10cae0bb574b06ba7d83^` as the target branch, and remove the worktree when you are done.

Use only the code at that commit: don't look anything up on GitHub or in later commits.
