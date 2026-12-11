---
name: feedback_zsh_variable_expansion_traps
description: "The Bash tool runs zsh here; `$VAR:x` applies a zsh modifier and unquoted `$files` does not word-split"
metadata:
  node_type: memory
  type: feedback
  originSessionId: 4f8da05c-fe36-4b55-8eed-9028f7cca30c
  modified: 2026-12-11T12:22:47.501Z
---

The shell behind the Bash tool on this machine is zsh, not bash. Two traps bit on 11-12-2026:

- `$B:a0880…` is read as zsh's `:a` (absolute path) modifier on `$B`, so `git push --force-with-lease=$B:<sha>` silently lost the lease and the push was rejected as non-fast-forward. It only shows when the text after the colon starts with a modifier letter (`a`, `h`, `t`, `r`, `e`, `l`, `u`, `q`, …), so the same command had worked with other SHAs.
- An unquoted `$files` holding a newline-separated list is passed as one argument (zsh does not word-split), so `perl -pi … $files` edited nothing.

**Why:** both fail quietly or with a misleading error, and a force-push that lost its lease is exactly the thing that must not happen silently.

**How to apply:** write `${VAR}` before any `:` and quote it (`"--force-with-lease=${B}:${SHA}"`), use the full SHA in a lease, and pass file lists as `git grep -z -l … | xargs -0 …`.
