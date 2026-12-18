# Security

[← Umbraco Backoffice](../CLAUDE.md) | [← Monorepo Root](../../../CLAUDE.md)

---

### Input Validation

Forms validate through `UmbValidationContext` (`@umbraco-cms/backoffice/validation`); `validate()` rejects when anything is invalid, and workspaces run it for you on submit. Client validation is for the user's benefit — the server validates every request.

### Authentication & Authorization

**Cookie-based authentication** (v19+):

- The back-office session is a single httpOnly cookie (default `UMB_UCONTEXT`, via `Security:AuthCookieName`) — JavaScript cannot read it. No client-side tokens, no PKCE flow.
- The cookie is the sole credential; every request sends it via `credentials: 'include'` (handled by `configureClient()`).
- Boot probe: `UmbAuthContext` plain-fetches `user/current/configuration` (`credentials: 'include'`, `redirect: 'manual'`); a non-ok response means "not logged in". It bypasses the intercepted client — a 401 there would be queued for re-auth and hang boot.
- Configured clients follow redirects, so endpoints may answer with a 3xx. An auth challenge redirected to the login page arrives as its 200 HTML; the API interceptor recognises it by the final URL and handles it like a 401. The server's access-denied path is the login page too, so the interceptor first asks the auth context (`keepAlive()`, through the auth signaler); while the session is alive, the bounce resolves as a 403 instead. Don't set `redirect: 'manual'` on them: a 3xx becomes an opaque status-0 response nothing can read.
- `keepAlive()` re-issues the cookie; sign-out clears it and redirects (no OpenIddict end-session).
- OpenIddict remains server-side for API users only, never the back-office session.

**Configuring API clients**:

```typescript
// ✅ One-liner for @hey-api/openapi-ts clients — handles auth + credentials automatically
authContext.configureClient(myClient);

// ✅ For manual fetch calls
const config = authContext.getOpenApiConfiguration();

// ❌ There is no client-readable token. The token accessors were removed in v19 —
// getOpenApiConfiguration().token() survives but resolves to undefined, so the SDK sends no header.
```

**Do NOT probe the session per request**:
The boot probe (`user/current/configuration`) runs once at boot and after `keepAlive()`, never per request — the cookie rides along automatically. (Historically the mistake was calling `validateToken()` per request, which revoked the reference token and caused ID2019 errors. That method no longer exists.)

**Context Security**:

- Use Context API for auth state (`UMB_AUTH_CONTEXT`)
- Never store credentials in localStorage, sessionStorage, or JS variables
- The server owns cookie renewal; the client only tracks expiry for the timeout UI
- All API requests must use `credentials: 'include'` (handled automatically by `configureClient()`)

### XSS Prevention

**Template Security** (Lit):

```typescript
import { html, unsafeHTML } from '@umbraco-cms/backoffice/external/lit';
import { sanitizeHTML, escapeHTML } from '@umbraco-cms/backoffice/utils';

// Lit automatically escapes content in templates
render() {

	// UNSAFE - This is only safe if you are 100% sure that htmlContent is sanitized properly before being set, and that it cannot be manipulated by user input in any way. Use with extreme caution.
	return html`<div>${unsafeHTML(this.htmlContent)}</div>`;

	// Safe - Automatically escaped
	return html`<div>${this.userContent}</div>`;

	// Safe - Use with sanitized content
	return html`<div>${unsafeHTML(sanitizeHTML(this.htmlContent))}</div>`;

	// Safe - Use with escaped content, which is essentially what Lit does by default
	return html`<div>${unsafeHTML(escapeHTML(this.htmlContent))}</div>`;

	// Safe - localize.htmlString() escapes interpolated args and wraps in unsafeHTML for rendering
	return html`<div>${this.localize.htmlString('#someKey_withHtml', this.userContent)}</div>`;

	// Safe - <umb-localize> component automatically escapes arguments
	return html`<umb-localize key="someKey_withHtml" .args=${[ this.userContent ]}></umb-localize>`;
}
```

**Localized HTML — `localize.string()` vs `localize.htmlString()`**:

- `localize.string(text, ...args)` — returns a plain string. Use for **non-HTML** contexts: attribute bindings (Lit auto-escapes), notification messages, button labels, log strings. Args are NOT escaped because Lit (or the consumer) handles the appropriate escaping for the context.
- `localize.htmlString(text, ...args)` — returns a Lit directive that renders via `unsafeHTML` with all args HTML-escaped. Use whenever the localized value contains HTML markup that must be rendered (e.g. `<a>` links, `<strong>` emphasis) — this is the only safe path when interpolating user-controlled args into HTML output.

```typescript
// ✅ Plain text — string() is correct (Lit escapes the attribute itself)
html`<uui-button label=${this.localize.string('#actions_delete')}></uui-button>`;

// ✅ HTML rendering — htmlString() escapes args + wraps in unsafeHTML
html`<p>${this.localize.htmlString('#defaultdialogs_confirmdelete', userControlledName)}</p>`;

// ❌ Manually combining string() + unsafeHTML leaves args un-escaped — XSS hazard
html`<p>${unsafeHTML(this.localize.string('#defaultdialogs_confirmdelete', userControlledName))}</p>`;
```

**Modal `content` field** (e.g. `umbConfirmModal`) renders strings via `unsafeHTML` internally. When passing a localized string with user-controlled args, either pre-escape the args (preferred, `content` stays a plain string) or wrap an `htmlString()` call in a template for keys containing markup. Note `term()`/`string()` take a **bare** key — only `string()`/`htmlString()` resolve a leading `#`, so `term()` never uses one:

```typescript
// ✅ Preferred — term() returns a plain string; escape user-controlled args at the call site
umbConfirmModal(this, {
	headline: '#actions_delete',
	content: this.localize.term('defaultdialogs_confirmdelete', escapeHTML(item.name ?? '')),
});

// ✅ Also safe — htmlString escapes args, html`...` wraps the directive in a TemplateResult
umbConfirmModal(this, {
	headline: '#actions_delete',
	content: html`${this.#localize.htmlString('#defaultdialogs_confirmdelete', item.name)}`,
});
```

**Notification `htmlMessage` field**: notification `data.message` (`peek()`, `stay()`, `umbPeekError`) is always rendered as plain text. To render HTML in a toast, set `data.htmlMessage` instead — it takes precedence over `message`. A string value is sanitized with `sanitizeHTML` before rendering (scripts and event handlers are stripped); a `TemplateResult` renders as-is since Lit escapes its bindings. Sanitization does not prevent markup injection (links, images), so never interpolate user-controlled content into an `htmlMessage` string — use a `TemplateResult` (or `localize.htmlString()`) so the interpolated values are escaped:

```typescript
// ✅ Safe — static HTML string, sanitized at render
notificationContext.peek('positive', {
	data: { message: 'Import finished', htmlMessage: 'Import finished — <a href="/report">view the report</a>' },
});

// ✅ Safe — TemplateResult: Lit escapes item.name
notificationContext.peek('positive', {
	data: { message: `${item.name} published`, htmlMessage: html`<strong>${item.name}</strong> published` },
});

// ❌ Unsafe — user-controlled content in an HTML string survives sanitization as markup (e.g. links)
notificationContext.peek('positive', {
	data: { message: 'Published', htmlMessage: `<strong>${item.name}</strong> published` },
});
```

**`<ufm-localize>` (UFM's `{#key}` token)**: renders its resolved term via `unsafeHTML`, so a term can contain markup as
with `<umb-localize>`. The value is sanitised with the UFM DOMPurify config first (`umbUfmSanitize`), because a key with
no term resolves to the alias itself, which is author-supplied token text. A term cannot contain `<ufm-localize>` or `<umb-ufm-render>`, so terms cannot
nest into a cycle.

### Content Security Policy

The backoffice runs under a strict CSP set by the .NET backend: no inline scripts, no `eval()` or `Function()` constructor.
