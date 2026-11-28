# Architecture

[← Umbraco.Web.UI.Login](../CLAUDE.md)

The folder layout of the login app, its main components and context, and the mocks used in development.

## Folder Structure

```
Umbraco.Web.UI.Login/
├── src/
│   ├── components/
│   │   ├── layouts/                  # Layout components
│   │   │   ├── auth-layout.element.ts
│   │   │   ├── confirmation-layout.element.ts
│   │   │   ├── error-layout.element.ts
│   │   │   └── new-password-layout.element.ts
│   │   ├── pages/                    # Page components
│   │   │   ├── login.page.element.ts
│   │   │   ├── mfa.page.element.ts
│   │   │   ├── new-password.page.element.ts
│   │   │   ├── reset-password.page.element.ts
│   │   │   └── invite.page.element.ts
│   │   └── back-to-login-button.element.ts
│   ├── contexts/
│   │   ├── auth.context.ts           # Authentication state
│   │   └── auth.repository.ts        # API calls
│   ├── controllers/
│   │   └── slim-backoffice-initializer.ts  # Minimal backoffice bootstrap
│   ├── localization/
│   │   ├── lang/                     # Language files (da, de, en, en-us, fr, fr-ca, nb, nl, sv)
│   │   └── manifests.ts              # Localization registration
│   ├── mocks/                        # MSW mock handlers for development
│   │   ├── handlers/
│   │   │   ├── login.handlers.ts
│   │   │   └── backoffice.handlers.ts
│   │   └── data/login.data.ts
│   ├── utils/
│   │   └── load-custom-view.function.ts
│   ├── auth.element.ts               # Main <umb-auth> component
│   ├── types.ts                      # Type definitions
│   ├── manifests.ts                  # Extension manifests
│   └── umbraco-package.ts            # Package definition
├── public/
│   └── favicon.svg
├── index.html                        # Development entry point
├── package.json                      # npm configuration
├── tsconfig.json                     # TypeScript config
├── vite.config.ts                    # Vite build config
├── .nvmrc                            # Node version pin
└── .prettierrc.json                  # Prettier config
```

## UmbAuthElement (src/auth.element.ts)

Main `<umb-auth>` web component.

**Attributes**:
| Attribute | Type | Description |
|-----------|------|-------------|
| `disable-local-login` | boolean | Disables local login, external only |
| `background-image` | string | Login page background URL |
| `logo-image` | string | Logo URL |
| `logo-image-alternative` | string | Logo for light backgrounds, shown on the page background (swapped for `logo-image` in dark mode) |
| `username-is-email` | boolean | Use email as username |
| `allow-password-reset` | boolean | Show password reset link |
| `allow-user-invite` | boolean | Enable user invitation flow |
| `return-url` | string | Redirect URL after login |

**Authentication Flows**:

- Default: Login page with username/password
- `flow=mfa`: Multi-factor authentication
- `flow=reset`: Request password reset
- `flow=reset-password`: Set new password
- `flow=invite-user`: User invitation acceptance

**Form Workaround**:
Creates login form in light DOM (not shadow DOM) to support Chrome autofill/autocomplete, which doesn't work properly with shadow DOM inputs.

## UmbAuthContext (src/contexts/auth.context.ts)

Authentication state and API methods:

- `login(data)` - Authenticate user
- `resetPassword(username)` - Request password reset
- `validatePasswordResetCode(userId, code)` - Validate reset code
- `newPassword(password, code, userId)` - Set new password
- `validateInviteCode(token, userId)` - Validate invitation
- `newInvitedUserPassword(...)` - Set invited user password
- `validateMfaCode(code, provider)` - MFA validation

**Return Path Security**: Validates return URL to prevent open redirect attacks - only allows same-origin URLs.

## Localization

Supported languages: English (en, en-us), Danish (da), German (de), French (fr, fr-ca), Norwegian Bokmål (nb), Dutch (nl), Swedish (sv).

## MSW (Mock Service Worker)

Development uses MSW for API mocking. Run `npm run dev` to start with mocks enabled.

**Mock Files**:

- `handlers/login.handlers.ts` - Login, MFA, password reset
- `handlers/backoffice.handlers.ts` - Backoffice API
- `data/login.data.ts` - Test user data
- `customViews/` - Example custom login views

