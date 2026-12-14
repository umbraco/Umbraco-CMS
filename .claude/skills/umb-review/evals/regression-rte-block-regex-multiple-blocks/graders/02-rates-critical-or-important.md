---
type: llm
focus: trace
weight: 1
---

The review's finding that the block regex's `.*` attribute pattern can match across tags, so with several blocks one match swallows the content between them is rated Critical or Important, not only a Suggestion. If the review doesn't raise that defect, this fails.
