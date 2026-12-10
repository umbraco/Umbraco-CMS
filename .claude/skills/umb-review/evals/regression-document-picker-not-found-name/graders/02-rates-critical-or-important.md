---
type: llm
focus: trace
weight: 1
---

The review's finding that the current-variant resolver returns without setting a name when there are no variants, so callers waiting for the name never get one is rated Critical or Important, not only a Suggestion. If the review doesn't raise that defect, this fails.
