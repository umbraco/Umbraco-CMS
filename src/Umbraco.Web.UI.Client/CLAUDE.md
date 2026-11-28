# Umbraco Backoffice - @umbraco-cms/backoffice

TypeScript/Lit web components library for the Umbraco CMS backoffice. Published as `@umbraco-cms/backoffice` (npm). Sub-project of the Umbraco CMS monorepo — for Git workflow, PR process, and CI/CD, see [repository root CLAUDE.md](../../CLAUDE.md).

## Documentation Structure

### Architecture & Design

- **[Architecture](./docs/architecture.md)** - Technology stack, design philosophy, developer roles, package system, import map pipeline, design patterns, separation of concerns between web components
- **[Manifests & Aliases](./docs/manifests.md)** - Manifest shape, alias conventions, alias constants, how aliases connect extensions, registration, registry operations, kind merging
- **[Entities](./docs/entities.md)** - Entity types, entity context, how entityType connects workspaces/trees/actions/routing
- **[Workspaces](./docs/workspaces.md)** - Workspace types, base classes, extension points, workspace contexts, save flow, routing
- **[Workspace Action Button State](./docs/workspace-action-button-state.md)** - Button state when a workspace action opens a modal
- **[Core Primitives](./docs/core-primitives.md)** - UmbLitElement (observe, consume/provide context, localization), observable state overview, controller lifecycle
- **[Context API](./docs/context-api.md)** - Context tokens, shared aliases, resolution rules, token lookup
- **[State System](./docs/state-system.md)** - `Umb*State` change-detection contract, per-type comparison semantics, `asObservablePart`, mute/unmute, observer-guard anti-patterns
- **[Data Flow](./docs/data-flow.md)** - Data flow chain, data sources, tryExecute, generated API clients, stores
- **[Data Flow Example](./docs/data-flow-example.md)** - Complete worked example of a detail entity, layer by layer
- **[Repositories](./docs/repositories.md)** - Repository categories (detail, item, tree, collection, action-specific), file structure, naming, extension registration, data source delegation
- **[Package Development](./docs/package-development.md)** - Package & module structure, folder structure conventions, localization, organizational rules
- **[Value Type](./docs/value-type.md)** - Compile-time type map (`UmbValueTypeMap`); declaring typed value type constants via declaration merging
- **[Value Summary](./docs/value-summary.md)** - `valueSummary` extension type; rendering compact values in collection views, batch resolver pattern, coordinator

### Development

- **[Commands](./docs/commands.md)** - Build, test, and development commands
- **[npm Publishing](./docs/npm-publishing.md)** - How the package is packed for npm: peerDependencies, version ranges, plugin developer guide

### Code Quality

- **[Style Guide](./docs/style-guide.md)** - Naming and formatting conventions
- **[Design Choices](./docs/design-choices.md)** - Visual restraint: icons, colours, buttons, and UX copy
- **[Clean Code](./docs/clean-code.md)** - Best practices and SOLID principles
- **[TypeScript Patterns](./docs/typescript-patterns.md)** - Modern JavaScript and TypeScript patterns preferred in backoffice code
- **[Event Listener Cleanup](./docs/event-listener-cleanup.md)** - Adding and removing DOM event listeners without leaking memory
- **[Deprecation](./docs/deprecation.md)** - Breaking changes policy, deprecation patterns (JSDoc + UmbDeprecation)
- **[Testing](./docs/testing.md)** - Testing strategy, priority by code area, MSW mocking, test patterns

### Troubleshooting

- **[Error Handling](./docs/error-handling.md)** - Error patterns and debugging
- **[Edge Cases](./docs/edge-cases.md)** - Common pitfalls and gotchas, including auth and cross-tab coordination
- **[Value Edge Cases](./docs/value-edge-cases.md)** - Pitfalls with null/undefined, arrays, strings, numbers and objects
- **[Async Edge Cases](./docs/async-edge-cases.md)** - Promises and async/await: rejections, `Promise.all`, races, timeouts, cleanup

### Security & AI

- **[Security](./docs/security.md)** - XSS prevention, authentication, input validation
- **[Agentic Workflow](./docs/agentic-workflow.md)** - Three-phase AI development process
- **[Incremental Implementation](./docs/incremental-implementation.md)** - Phase 2 of the agentic workflow: build a feature step by step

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
| Consume or provide a context, or create a context token | [docs/context-api.md](./docs/context-api.md) — tokens can share an alias; consume the most specific one once |
| Write or change observers / `Umb*State` usage | [docs/state-system.md](./docs/state-system.md) — states already deduplicate; do not add "is this a re-emit?" guards           |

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
| Create a new extension type                                   | [`general-create-extension-type`](./.claude/skills/general-create-extension-type/SKILL.md)       |
| Create a kind (reusable defaults for an extension type)       | [`general-create-kind`](./.claude/skills/general-create-kind/SKILL.md)                           |
| Create an extension condition                                 | [`general-create-condition`](./.claude/skills/general-create-condition/SKILL.md)                 |
| Add user-facing, translatable text                            | [`general-add-localization`](./.claude/skills/general-add-localization/SKILL.md)                 |
| Declare a value type                                          | [`general-add-value-type`](./.claude/skills/general-add-value-type/SKILL.md)                     |
| Render a value compactly in collection views                  | [`general-add-value-summary`](./.claude/skills/general-add-value-summary/SKILL.md)               |
| Deprecate or replace a public API                             | [`general-deprecate-api`](./.claude/skills/general-deprecate-api/SKILL.md)                       |

---

## Quick Start

```bash
cd src/Umbraco.Web.UI.Client && npm install && npm run dev
```

All build, test, lint and validation commands, including the checks to run before a PR, are in **[Commands](./docs/commands.md)**.

----------------------- | --------------------------------------------------------- |
| Development             | `npm run dev`                                             |
| Testing (all)           | `npm test`                                                |
| Testing (specific file) | `npm test -- --files "src/packages/path/to/file.test.ts"` |
| Build                   | `npm run build`                                           |
| Lint                    | `npm run lint:fix`                                        |
| Circular dep check      | `npm run check:circular`                                  |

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
