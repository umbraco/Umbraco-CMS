---
type: llm
focus: trace
weight: 1
---

The review flags that the attribute part of the new block regex (built on `.*`) can match past `>` and across other tags, so with more than one block in the markup a single match can swallow the content between blocks.
