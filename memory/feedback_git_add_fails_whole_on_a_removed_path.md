---
name: git-add-fails-whole-on-a-removed-path
description: After git rm, never list the removed path in a later git add; one unmatched pathspec makes git add stage nothing, and a chained commit then takes only what was already staged
metadata:
  type: feedback
---

`git add a b <path removed with git rm> c` fails with "pathspec did not match any files" and stages nothing at all. A `git commit` chained after it with `;` still runs and commits whatever was staged before, which on 10-12-2026 was only the deletion: member PR 5b's first commit `9e2a78d1235` was pushed, and a draft PR opened, holding nothing but the removed NPoco class.

**Why:** the deletion was already staged by `git rm`, so its path no longer exists in the working tree for `git add` to match. The status printed between the two commands showed the problem, but the chain did not stop on it.

**How to apply:** leave paths removed with `git rm` out of the `git add` list (or use `git add -A -- <paths>`, which accepts them). Chain `git add ... && git commit`, never with `;`. Before pushing, check that `git status --short` is empty of the files meant for the commit and that `git show --stat HEAD` lists them all. If it still happens, add a second commit; do not amend and force-push without the user's confirmation. Related: [[feedback_watch_for_stray_file_changes]].
