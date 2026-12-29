# Edge Cases
[← Umbraco Backoffice](../CLAUDE.md) | [← Monorepo Root](../../../CLAUDE.md)

Pitfalls specific to the backoffice: the date library to use, and auth and cross-tab coordination.

---

## Dates

Use Luxon from `@umbraco-cms/backoffice/external/luxon` rather than `Date`, and store dates in UTC (`DateTime.toUTC().toISO()`).

---

## Auth & Cross-tab Coordination

Auth state is coordinated across tabs on the `umb:auth` BroadcastChannel (`authorized` / `sessionCleared` / `signedOut`, in `auth.context.ts`):

- **A BroadcastChannel does not deliver to the sender's own tab** — the sending tab must also apply the state locally, not just post it.
- **Don't re-broadcast from a message handler** — the sender already reached every tab; echoing loops forever.
- **`window.opener` is set for any `window.open()` target**, not just auth popups — scope opener guards to the pathname too.
- **A page must not close its own window** unless the window that opened it claims it. A script may close any tab that another page opened (a `target="_blank"` link, `window.open()`, even with `noopener`), so a self-close also hits a full-page sign-in in such a tab. The window that opened a popup closes it, through the reference `window.open()` returned. An identity provider can cut the popup off from its opener (Cross-Origin-Opener-Policy), which leaves that reference closed, so the opener also claims its sign-in popup over a channel the popup inherits in sessionStorage, and the sign-in lander closes itself only then.
- **A session that may come from a sign-in is held until its user is confirmed** — once the app shell has bound the page to the user it loaded (`bindUser()`), an `authorized` message, a `sessionUpdate` that arrives while this tab holds no session, and a session this tab gets back from the server after its own ended all wait until `/user/current` confirms the same user, so the same user keeps their unsaved work. A different user, or one that cannot be determined, emits `userChanged` instead, and from then on no session is applied to the page: the app shell starts it over with a full page load, which no `beforeunload` guard can stop. Apply any new way of establishing a session through `#applySession()`.
