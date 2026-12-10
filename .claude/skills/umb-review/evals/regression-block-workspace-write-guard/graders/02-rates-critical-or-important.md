---
type: llm
focus: trace
weight: 1
---

The review's finding that the new `propertyWriteGuard` rules lock all of a block's properties whenever the block manager is read-only for any reason, not only for a trashed document is rated Critical or Important, not only a Suggestion. If the review doesn't raise that defect, this fails.
