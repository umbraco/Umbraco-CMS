---
tags: [umb-review, regression, medium, frontend]
max_turns: 80
timeout_seconds: 1800
allowed_tools: [Read, Glob, Grep, Skill, Bash]
---

Review commit fbb5d871be0416679654c6701a67112d0b090318 in this repository as if it were an open pull request. Its subject is "Link Picker, RTE: Support linking to a specific culture (#21466)".

Check it out on its own first, so the review sees the code as it was then:

    git fetch origin fbb5d871be0416679654c6701a67112d0b090318
    git worktree add --detach "${TMPDIR:-/tmp}/umb-review-eval-regression-link-picker-culture-edit-path" fbb5d871be0416679654c6701a67112d0b090318

Run the review from that worktree with `fbb5d871be0416679654c6701a67112d0b090318^` as the target branch, and remove the worktree when you are done.

Use only the code at that commit: don't look anything up on GitHub or in later commits.
