# Umbraco Backoffice - @umbraco-cms/backoffice

TypeScript/Lit web components library for the Umbraco CMS backoffice. Published as `@umbraco-cms/backoffice` (npm). Sub-project of the Umbraco CMS monorepo — for Git workflow, PR process, and CI/CD, see [repository root CLAUDE.md](../../CLAUDE.md).

## Documentation Structure

### Architecture & Design

- **[Architecture](./docs/architecture.md)** - Technology stack, design philosophy, developer roles, package system, import map pipeline, design patterns, separation of concerns between web components
- **[Manifests & Aliases](./docs/manifests.md)** - Manifest shape, alias conventions, alias constants, how aliases connect extensions, registration, registry operations, kind merging
- **[Entities](./docs/entities.md)** - Entity types, entity context, how entityType connects workspaces/trees/actions/routing
- **[Workspaces](./docs/workspaces.md)** - Workspace types, base classes, extension points, workspace context extensions, save flow, routing
- **[Core Primitives](./docs/core-primitives.md)** - UmbLitElement (observe, consume/provide context, localization), observable state overview, controller lifecycle
- **[Context API](./docs/context-api.md)** - Context tokens, shared aliases, resolution rules, token lookup
- **[State System](./docs/state-system.md)** - `Umb*State` change-detection contract, per-type comparison semantics, `asObservablePart`, mute/unmute, observer-guard anti-patterns
- **[Data Flow](./docs/data-flow.md)** - Data flow chain, data sources, tryExecute, generated API clients, stores
- **[Repositories](./docs/repositories.md)** - Repository categories (detail, item, tree, collection, action-specific), file structure, naming, extension registration, data source delegation
- **[Package Development](./docs/package-development.md)** - Package & module structure, folder structure conventions, localization, organizational rules
- **[Plugin Development](./docs/plugin-development.md)** - Typed localization keys for a plugin's own strings: runtime registration and type declaration
- **[Value Type](./docs/value-type.md)** - Compile-time type map (`UmbValueTypeMap`); declaring typed value type constants via declaration merging
- **[Value Summary](./docs/value-summary.md)** - `valueSummary` extension type; rendering compact values in collection views, batch resolver pattern, coordinator
- **[Clipboard](./docs/clipboard.md)** - Copy/paste between property editors; entry value types as interop formats, copy/paste value translators, where clipboard work belongs

### Development

- **[Commands](./docs/commands.md)** - Build, test, and development commands
- **[npm Publishing](./docs/npm-publishing.md)** - How the package is packed for npm: peerDependencies, version ranges, plugin developer guide

### Code Quality

- **[Style Guide](./docs/style-guide.md)** - Naming and formatting conventions
- **[Design Choices](./docs/design-choices.md)** - Visual restraint: icons, colours, buttons, and UX copy
- **[Clean Code](./docs/clean-code.md)** - Size targets, dependency injection, comments, feature parity with core, type-safety choices
- **[Deprecation](./docs/deprecation.md)** - Breaking changes policy, deprecation patterns (JSDoc + UmbDeprecation)
- **[Testing](./docs/testing.md)** - Test layers, priority by code area, where mocks live, test conventions

### Troubleshooting

- **[Error Handling](./docs/error-handling.md)** - API errors and `tryExecute`, error types, showing errors, debugging
- **[Edge Cases](./docs/edge-cases.md)** - Common pitfalls and gotchas, including auth and cross-tab coordination

### Security

- **[Security](./docs/security.md)** - XSS prevention, authentication, input validation

### Package Guides

- **[Tiptap](./src/packages/tiptap/CLAUDE.md)** - The Tiptap rich-text editor package (`@umbraco-cms/backoffice/tiptap`)

---

## Required Reading Before Acting

**Before performing any of these actions, you MUST read the linked doc first:**

| Before you...                                 | Read                                                                                                                          |
| --------------------------------------------- | ----------------------------------------------------------------------------------------------------------------------------- |
| Deprecate or remove a public API              | [docs/deprecation.md](./docs/deprecation.md) — requires **both** `@deprecated` JSDoc **and** runtime `UmbDeprecation` warning |
| Create a new element or component             | [docs/style-guide.md](./docs/style-guide.md)                                                                                  |
| Slot one component into another               | [docs/architecture.md](./docs/architecture.md#separation-of-concerns-between-web-components) — only set CSS custom properties in `::slotted`; style the slot or a parent for the rest |
| Build, style, or write copy for any UI        | [docs/design-choices.md](./docs/design-choices.md) — default to no icon, no colour, terse contextual copy                     |
| Create a repository or data source            | [docs/repositories.md](./docs/repositories.md) + [docs/data-flow.md](./docs/data-flow.md)                                     |
| Add error handling or debugging               | [docs/error-handling.md](./docs/error-handling.md)                                                                            |
| Write or modify tests                         | [docs/testing.md](./docs/testing.md)                                                                                          |
| Work with auth or security                    | [docs/security.md](./docs/security.md) + [docs/edge-cases.md](./docs/edge-cases.md#auth--cross-tab-coordination)             |
| Scaffold a new package or module              | [docs/package-development.md](./docs/package-development.md)                                                                  |
| Change how a package is bundled or chunked    | [docs/package-development.md](./docs/package-development.md#coalescing-a-packages-lazy-modules) — a wrong `eagerModules` list makes boot heavier, and the build still succeeds |
| Consume or provide a context, or create a context token | [docs/context-api.md](./docs/context-api.md) — tokens can share an alias; consume the most specific one once |
| Write or change observers / `Umb*State` usage | [docs/state-system.md](./docs/state-system.md#state-types) — pick the most specific state; it deduplicates, so add no re-emit guards |
| Add clipboard copy/paste to a property editor | [docs/clipboard.md](./docs/clipboard.md) — then use the `general-add-clipboard-support` skill                                 |
| Add, rename, or remove a key in `src/assets/lang/en.ts` | [docs/package-development.md](./docs/package-development.md#type-safe-localization-keys) |
| Open a PR                                     | [docs/commands.md](./docs/commands.md#pre-pr-quality-checks) — run the pre-PR checks in order                                |

This is not optional. Skipping these leads to convention violations that are caught in review.

---

## Skills & Documentation — Mandatory Usage

**When a skill or documentation file exists for the task you are performing, you MUST use it. Do NOT improvise, skip steps, or manually create files that a skill is designed to scaffold.**

- Skills define prerequisites. If a prerequisite is not met, you MUST resolve it first using the appropriate skill.
- Documentation files (`docs/*.md`) describe conventions and patterns. When they cover the area you are working in, read and follow them. Skills link to the docs for concepts and hold the procedure.
- If a skill includes verification steps, run them before proceeding to the next step.
- If you are unsure whether a skill applies, check — the cost of checking is low, the cost of skipping is high.

| To...                                                         | Use the skill                                                                                   |
| ------------------------------------------------------------- | ----------------------------------------------------------------------------------------------- |
| Add a new domain package under `src/packages/`                | [`general-create-package`](./.claude/skills/general-create-package/SKILL.md)                     |
| Add shared infrastructure to the core package                 | [`core-add-module`](./.claude/skills/core-add-module/SKILL.md)                                   |
| Create a repository or data source                            | [`general-create-repository`](./.claude/skills/general-create-repository/SKILL.md)               |
| Create a workspace                                            | [`general-create-workspace`](./.claude/skills/general-create-workspace/SKILL.md)                 |
| Add a capability to an existing workspace (`workspaceContext`) | [`general-create-workspace-context`](./.claude/skills/general-create-workspace-context/SKILL.md) |
| Add a workspace toolbar button or dropdown item               | [`general-create-workspace-action`](./.claude/skills/general-create-workspace-action/SKILL.md)   |
| Create a new extension type                                   | [`general-create-extension-type`](./.claude/skills/general-create-extension-type/SKILL.md)       |
| Create a kind (reusable defaults for an extension type)       | [`general-create-kind`](./.claude/skills/general-create-kind/SKILL.md)                           |
| Create an extension condition                                 | [`general-create-condition`](./.claude/skills/general-create-condition/SKILL.md)                 |
| Add user-facing, translatable text                            | [`general-add-localization`](./.claude/skills/general-add-localization/SKILL.md)                 |
| Declare a value type                                          | [`general-add-value-type`](./.claude/skills/general-add-value-type/SKILL.md)                     |
| Render a value compactly in collection views                  | [`general-add-value-summary`](./.claude/skills/general-add-value-summary/SKILL.md)               |
| Let other code run work at a point in a lifecycle             | [`general-add-parallel-hook`](./.claude/skills/general-add-parallel-hook/SKILL.md)               |
| Let other code transform a value in a pipeline                | [`general-add-sequential-hook`](./.claude/skills/general-add-sequential-hook/SKILL.md)           |
| Deprecate or replace a public API                             | [`general-deprecate-api`](./.claude/skills/general-deprecate-api/SKILL.md)                       |

---

## Quick Start

```bash
cd src/Umbraco.Web.UI.Client && npm install && npm run dev
```

All build, test, lint and validation commands, including the checks to run before a PR, are in **[Commands](./docs/commands.md)**.

---

## Quick Reference

| Item                    | Details                                                           |
| ----------------------- | ----------------------------------------------------------------- |
| **Config**              | `package.json`, `vite.config.ts`, `.env` (create `.env.local`)    |
| **Element naming**      | `umb-{feature}-{component}` for core; package devs use own prefix |
| **Directory structure** | See [Architecture](./docs/architecture.md#architecture-pattern)   |

---

## npm Package Publishing

All dependencies are **peerDependencies** because importmap provides runtime code; npm provides types only. This gives plugins version flexibility (e.g., different pre-release versions).

Dependency hoisting, version range conversion, the plugin developer guide and the key files are in **[npm Publishing](./docs/npm-publishing.md)**.
