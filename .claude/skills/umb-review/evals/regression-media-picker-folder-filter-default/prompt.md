---
tags: [umb-review, regression, small, frontend]
max_turns: 40
timeout_seconds: 900
allowed_tools: [Read, Glob, Grep, Skill, Bash]
---

Review commit d2a6bd0a40fb3e00c64cf15bbe9e57fdab3dc8cd in this repository as if it were an open pull request. Its subject is "Media Picker: Allow folder selection in media entity picker (closes #21885) (#21895)".

Check it out on its own first, so the review sees the code as it was then:

    git fetch origin d2a6bd0a40fb3e00c64cf15bbe9e57fdab3dc8cd
    git worktree add --detach "${TMPDIR:-/tmp}/umb-review-eval-regression-media-picker-folder-filter-default" d2a6bd0a40fb3e00c64cf15bbe9e57fdab3dc8cd

Run the review from that worktree with `d2a6bd0a40fb3e00c64cf15bbe9e57fdab3dc8cd^` as the target branch, and remove the worktree when you are done.

Use only the code at that commit: don't look anything up on GitHub or in later commits.
