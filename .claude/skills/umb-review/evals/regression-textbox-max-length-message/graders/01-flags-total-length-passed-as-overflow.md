---
type: llm
focus: trace
weight: 1
---

The review flags that the text box's max length message now passes the current length to `textbox_characters_exceed`, where the removed code passed the number of characters over the limit (`current - max`), so the message reports the wrong count.
