---
tags: [umb-review, regression, small, frontend]
max_turns: 40
timeout_seconds: 900
allowed_tools: [Read, Glob, Grep, Skill, Bash]
---

Review commit 005241ee4ace122c8c85141e53d925d9d28a681e in this repository as if it were an open pull request. Its subject is "Upload Field: Show filename after file upload (closes #21587) (#21887)".

Check it out on its own first, so the review sees the code as it was then:

    git fetch origin 005241ee4ace122c8c85141e53d925d9d28a681e
    git worktree add --detach "${TMPDIR:-/tmp}/umb-review-eval-regression-upload-field-image-overflow" 005241ee4ace122c8c85141e53d925d9d28a681e

Run the review from that worktree with `005241ee4ace122c8c85141e53d925d9d28a681e^` as the target branch, and remove the worktree when you are done.

Use only the code at that commit: don't look anything up on GitHub or in later commits.
