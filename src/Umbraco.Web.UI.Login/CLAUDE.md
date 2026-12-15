# Umbraco.Web.UI.Login

[← Repository root](../../CLAUDE.md)

TypeScript/Lit login SPA for Umbraco CMS backoffice authentication. Provides the `<umb-auth>` web component used in the login page, supporting local login, MFA, password reset, and user invitation flows.

**Project Type**: TypeScript Library (Vite)
**Runtime**: Node.js >= 24.13, npm >= 11
**Output**: ES Module library → `../Umbraco.Cms.StaticAssets/wwwroot/umbraco/login/`
**Dependencies**: Lit, Vite, MSW (Login does **not** declare an npm dep on `@umbraco-cms/backoffice` — see below)

This project builds the login single-page application:

1. **Web Component** - `<umb-auth>` custom element for authentication
2. **Authentication Flows** - Login, MFA, password reset, user invitation
3. **Localization** - Multi-language support (en, de, da, nb, nl, sv)
4. **API Integration** - Direct `fetch()` for login/MFA; `SecurityService`/`UserService` from `@umbraco-cms/backoffice/external/backend-api` for other operations

---

## Docs

| Doc | Covers |
|---|---|
| [docs/architecture.md](docs/architecture.md) | Folder structure, `<umb-auth>` attributes and authentication flows, `UmbAuthContext` and return-path security, localization, MSW mocks |

## Read Before Acting

| Before you... | Read |
|---|---|
| Import from `@umbraco-cms/backoffice`, or change the Client's `exports` map | [Type resolution against the sibling Umbraco.Web.UI.Client](#type-resolution-against-the-sibling-umbracowebuiclient) |
| Change the login form markup | [Shadow DOM Limitation](#shadow-dom-limitation) |
| Change authentication flows or the return URL handling | [docs/architecture.md](docs/architecture.md#umbauthcontext-srccontextsauthcontextts) |
| Change OAuth popups, token handling or cross-tab logout | [Backoffice: auth and cross-tab coordination](../Umbraco.Web.UI.Client/docs/edge-cases.md#auth--cross-tab-coordination), [Backoffice: security](../Umbraco.Web.UI.Client/docs/security.md#authentication--authorization) and [Api.Common: OpenIddict authentication](../Umbraco.Cms.Api.Common/docs/openiddict-authentication.md) |
| Change how the built output is picked up by the CMS | [Umbraco.Cms.StaticAssets build system](../Umbraco.Cms.StaticAssets/docs/build-system.md) |

---

## Type resolution against the sibling Umbraco.Web.UI.Client

Login uses the in-repo Client's TypeScript source for types via **generated `tsconfig.json` path aliases**, not via an npm dependency. This keeps Login's types aligned with the in-repo backoffice of whichever branch it sits on (UUI 2.x etc.) without waiting for an npm release.

**The three layers:**

| Concern                 | Mechanism                                                                                                       |
| ----------------------- | --------------------------------------------------------------------------------------------------------------- |
| Types at `tsc` time     | `tsconfig.json` `paths` map every `@umbraco-cms/backoffice/<sub>` → `../Umbraco.Web.UI.Client/src/.../index.ts` |
| Bundling at `vite` time | `vite.config.ts` externalises `/^@umbraco-cms/` — none of Client's code ends up in `login.js`                   |
| JS at runtime           | The host page's importmap resolves `@umbraco-cms/backoffice/*` to the served backoffice bundle                  |

**The generator** (`devops/tsconfig/index.js`) reads Client's `package.json` `exports` and emits a fresh `tsconfig.json` covering every subpath. The output is committed so fresh checkouts work before any script runs — **do not edit it by hand**. If Client's `exports` map changes, regenerate with `npm run generate:tsconfig` and commit the result.

If you change Client's `exports` map and want to preview the result without re-installing, run `npm run generate:tsconfig`.

### Prerequisite: Client must be `npm install`-ed first

`tsc` walks Client source through the path aliases. When it hits an import like `lit` inside Client's `src/external/lit/index.ts`, Node module resolution walks up to Client's `node_modules` to find it. So Client needs its own `node_modules` populated:

```bash
cd ../Umbraco.Web.UI.Client && npm install
cd ../Umbraco.Web.UI.Login && npm install
```

Client does **not** need to be **built** — only installed. CI's `backoffice-install.yml` template handles this automatically; for local dev, do it once after a fresh clone.

---

## Commands

### Development

```bash
cd src/Umbraco.Web.UI.Login

# Install dependencies
npm install

# Run development server with hot reload
npm run dev

# Build for production (outputs to StaticAssets)
npm run build

# Watch mode build
npm run watch

# Preview production build
npm run preview
```

## Build Output

Built assets are output to `Umbraco.Cms.StaticAssets`:

```
../Umbraco.Cms.StaticAssets/wwwroot/umbraco/login/
├── login.js         # Main ES module
└── login.js.map     # Source map
```

---

## Project-Specific Notes

### Shadow DOM Limitation

Chrome doesn't support autofill in shadow DOM inputs. The login form is created in light DOM via `#initializeForm()` and inserted with `insertAdjacentElement()`. See Chromium intent-to-ship discussion linked in code.

### Theming

The login screen mirrors the theme picked in the backoffice (`localStorage` key `umb-theme-alias`, written by the backoffice theme context), so the two never disagree. The page loads the UUI `light.css`, plus `dark.css` and `high-contrast.css` with `media="not all"`. An inline script in `<head>` switches on the stored theme's stylesheet and sets `data-umb-color-scheme` on `<html>` (`dark`, `light` or `auto`), which the layout reads to pick the logo. Nothing stored means Auto, as in the backoffice. A stored Light, or a stored theme the page doesn't know (from a package, say), means light. The Auto theme (`umb-auto-theme`) puts `dark.css` behind `(prefers-color-scheme: dark)`. The script lives in `Umbraco.Cms.StaticAssets/umbraco/UmbracoLogin/Index.cshtml` and is mirrored in `index.html` for the dev server. Component styles use UUI colour tokens, not hard-coded colours.

### Slim Backoffice Controller

`UmbSlimBackofficeController` provides minimal backoffice utilities (extension registry, localization, context API) without loading the full app.

### Localization Wait Pattern

Form waits for localization availability before rendering. Retries 40 times with 50ms interval (2 second max wait).

### External Dependencies

- `vite` - Build tooling
- `typescript` - Type checking
- `msw` - API mocking (dev only)

`@umbraco-cms/backoffice` is **not** an npm dependency — its types resolve from the sibling Client's source via generated tsconfig path aliases. It supplies the UI components, the Lit element base, and the backoffice API services (`SecurityService`, `UserService`) that replaced the generated client.

### Known Technical Debt

1. **UUI Color Variable** - Multiple files use `--uui-color-text-alt` with TODO to change when UUI adds muted text variable:
    - `back-to-login-button.element.ts:35`
    - `confirmation-layout.element.ts:41`
    - `error-layout.element.ts:42`
    - `login.page.element.ts:203,226`
    - `new-password-layout.element.ts:221`
    - `reset-password.page.element.ts:110`

### TypeScript Configuration

Key settings in `tsconfig.json`:

- `target`: ES2022
- `experimentalDecorators`: true (for Lit decorators)
- `useDefineForClassFields`: false (Lit compatibility)
- `moduleResolution`: bundler (Vite)
- `strict`: true

---

## Quick Reference

### Key Files

| File                              | Purpose                     |
| --------------------------------- | --------------------------- |
| `src/auth.element.ts`             | Main `<umb-auth>` component |
| `src/contexts/auth.context.ts`    | Auth state management       |
| `src/contexts/auth.repository.ts` | API calls                   |
| `vite.config.ts`                  | Build configuration         |
| `package.json`                    | Dependencies and scripts    |

### Related Projects

| Project                    | Relationship                          |
| -------------------------- | ------------------------------------- |
| [Umbraco.Cms.StaticAssets](../Umbraco.Cms.StaticAssets/CLAUDE.md) | Receives built output                 |
| [Umbraco.Web.UI.Client](../Umbraco.Web.UI.Client/CLAUDE.md)    | Backoffice SPA (similar architecture) |
| `@umbraco-cms/backoffice`  | Type source via tsconfig path aliases (not an npm dep) |
