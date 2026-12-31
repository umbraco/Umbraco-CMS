# Static Web Assets

[← Umbraco.Cms.StaticAssets](../CLAUDE.md)

What is served from `wwwroot/`, where, and what the backoffice bundle contains.

## Asset Categories

| Directory | Contents | Served At |
|-----------|----------|-----------|
| `wwwroot/umbraco/assets/` | Branding logos | Via `BackOfficeGraphicsController` API |
| `wwwroot/umbraco/backoffice/` | Built backoffice SPA | `/umbraco/backoffice/*` |
| `wwwroot/umbraco/login/` | Built login SPA | `/umbraco/login/*` |
| `wwwroot/umbraco/website/` | Website assets (fonts, CSS) | `/umbraco/website/*` |
| `wwwroot/App_Plugins/` | Block editor demo views | `/App_Plugins/*` |

## Logo Assets (wwwroot/umbraco/assets/)

Documented in [wwwroot/umbraco/assets/README.md](../wwwroot/umbraco/assets/README.md) (16 lines):

| File | Usage | API Endpoint |
|------|-------|--------------|
| `logo.svg` | Backoffice and public sites | `/umbraco/management/api/v1/security/back-office/graphics/logo` |
| `logo_dark.svg` | Login screen (dark mode) | `.../graphics/login-logo-alternative` |
| `logo_light.svg` | Login screen (light mode) | `.../graphics/login-logo` |
| `logo_blue.svg` | Alternative branding | N/A |

## Block Grid Demo Views (wwwroot/App_Plugins/Umbraco.BlockGridEditor.DefaultCustomViews/)

Pre-built AngularJS templates for block grid editor demos:
- `umbBlockGridDemoHeadlineBlock.html`
- `umbBlockGridDemoImageBlock.html`
- `umbBlockGridDemoRichTextBlock.html`
- `umbBlockGridDemoTwoColumnLayoutBlock.html`

## Backoffice Localization

The backoffice includes language files for 25+ languages in `wwwroot/umbraco/backoffice/assets/lang/`:
- ar, bs, cs, cy, da, de, en, en-us, es, fr, he, hr, it, ja, ko, nb, nl, pl, pt, pt-br, ro, ru, sv, tr, uk, zh, zh-tw

## Monaco Editor

Full Monaco code editor included at `wwwroot/umbraco/backoffice/monaco-editor/` for rich code editing in backoffice.

## Theming

CSS themes in `wwwroot/umbraco/backoffice/css/`:
- `umb-css.css` - Main styles
- `light.css` - Default UUI theme (replaces the former `uui-css.css`)
- `dark.css` - Dark theme (shipped by `@umbraco-ui/uui`)
- `high-contrast.css` - Accessibility theme (shipped by `@umbraco-ui/uui`)
- `umbraco-blockgridlayout.css` - Block grid styles
- `rte-content.css` - Rich text editor content styles

The UUI theme files (`light.css`, `dark.css`, `high-contrast.css`) are copied from `@umbraco-ui/uui` during the backoffice build; see `Umbraco.Web.UI.Client/src/packages/core/themes/manifests.ts`.

