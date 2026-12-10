---
type: llm
focus: trace
weight: 1
---

The review flags that browsers reject `__Host-` cookies that are not `Secure`, while the code sets `Secure` only for HTTPS, so on plain HTTP the token cookies are not stored and sign-in fails or loops.
