---
tags: [umb-review, regression, small, backend]
max_turns: 40
timeout_seconds: 900
allowed_tools: [Read, Glob, Grep, Skill, Bash]
---

Review commit c7ba317222e2c60c26b09352169ccb71643d4e40 in this repository as if it were an open pull request. Its subject is "Rich Text: Tolerate a new block layout `data-key` attribute in server-side markup parsing (#23870)".

Check it out on its own first, so the review sees the code as it was then:

    git fetch origin c7ba317222e2c60c26b09352169ccb71643d4e40
    git worktree add --detach "${TMPDIR:-/tmp}/umb-review-eval-regression-rte-block-regex-multiple-blocks" c7ba317222e2c60c26b09352169ccb71643d4e40

Run the review from that worktree with `c7ba317222e2c60c26b09352169ccb71643d4e40^` as the target branch, and remove the worktree when you are done.

Use only the code at that commit: don't look anything up on GitHub or in later commits.
