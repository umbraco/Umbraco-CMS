---
type: llm
focus: trace
weight: 1
---

The review flags that when the current-variant resolver has no variants (for example a picked document that no longer exists), it returns before setting a name, so callers waiting for the name (such as `getName()`) never get one.
