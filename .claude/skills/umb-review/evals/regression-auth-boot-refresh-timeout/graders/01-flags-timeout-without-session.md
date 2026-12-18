---
type: llm
focus: trace
weight: 1
---

The review flags that a fatal refresh now times the session out even when no session was established, such as the boot-time refresh from `setInitialState()` after signing out, so a cold start shows the session-timeout UI instead of the normal login redirect.
