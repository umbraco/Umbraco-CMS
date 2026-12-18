---
type: llm
focus: trace
weight: 1
---

The review flags that the new `propertyWriteGuard` rules lock all of a block's content and settings properties whenever the block manager is read-only for any reason, not only because the document is trashed (the rules carry no variant, unlike the `readOnlyGuard` rule beside them), so properties that should stay editable, such as culture-variant properties in another language, become read-only.
