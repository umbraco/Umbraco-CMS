# Umbraco CMS - Multi-Project Repository

Enterprise-grade CMS built on .NET 10.0, organized in a layered architecture with clear separation of concerns.

**Repository**: https://github.com/umbraco/Umbraco-CMS
**License**: MIT
**Main Branch**: `main`

This file is the entry point to the repository's agent documentation. It holds the rules that apply to every change, and routes everything else: topic docs live in [`docs/`](docs/), and each project has its own `CLAUDE.md` (see [Project Guides](#project-guides)).

---

## Read Before Acting

**Before performing any of these actions, read the linked doc or use the linked skill first:**

| Before you... | Read or use |
|---|---|
| Change a public C# type, constructor, method or interface | [docs/breaking-changes.md](docs/breaking-changes.md) |
| Deprecate or remove a public backoffice (TypeScript) API | [Backoffice: deprecation](src/Umbraco.Web.UI.Client/docs/deprecation.md) and the `general-deprecate-api` skill |
| Add a service, or decide which project new code belongs in | [docs/architecture.md](docs/architecture.md) |
| Create a branch, write a commit message, or open a PR | [docs/git-workflow.md](docs/git-workflow.md) |
| Change Management API controllers, endpoints or models | [Management API: updating OpenApi.json](src/Umbraco.Cms.Api.Management/CLAUDE.md#updating-openapijson) and the `umb-update-openapi` skill |
| Build a `WHERE IN` from a collection whose size depends on data | [Infrastructure: the 2100-parameter limit](src/Umbraco.Infrastructure/CLAUDE.md#avoiding-the-sql-server-2100-parameter-limit) |
| Work on authentication, tokens or cookies | [Api.Common: OpenIddict authentication](src/Umbraco.Cms.Api.Common/docs/openiddict-authentication.md) , [Backoffice: security](src/Umbraco.Web.UI.Client/docs/security.md#authentication--authorization) and [Backoffice: auth and cross-tab coordination](src/Umbraco.Web.UI.Client/docs/edge-cases.md#auth--cross-tab-coordination) |
| Run tests, or switch the integration-test database | [docs/testing.md](docs/testing.md) |
| Write an integration test that touches caching | [tests/Umbraco.Tests.Integration/CLAUDE.md](tests/Umbraco.Tests.Integration/CLAUDE.md) |
| Change the build pipeline, SBOM steps, package versions or the Claude GitHub workflows | [docs/build-and-ci.md](docs/build-and-ci.md) |
| Work on backoffice client code (`src/Umbraco.Web.UI.Client/`) | [Backoffice CLAUDE.md](src/Umbraco.Web.UI.Client/CLAUDE.md) |
| Review a branch or PR | the `umb-review` skill; for a deliberate deep, multi-agent review, the `umb-review-extended` skill |
| Bump the version number | the `umb-bump-version` skill |
| Tidy up release notes | the `umb-release-notes` skill |
| Update NuGet dependencies for a minor release | the `umb-update-server-dependencies-for-minor` skill |
| Edit any `CLAUDE.md`, doc or skill | [Editing These Docs](#editing-these-docs) |

---

## General-Purpose by Default

This repository is a product platform, not an application. Every layer is consumed by code that does not live here — implementors, package developers, and other parts of the CMS. A change is finished when it serves the use case that prompted it *and* the use cases nobody has described yet.

**Design to the contract.** When you change shared code, work out the rule the layer must uphold for *any* implementation of it, and make that rule hold there. Name a concrete implementation freely in the code that owns it — a specific service, package, or project; a shared or generic layer implements only the contract. A specific editor alias, content type alias, or class name appearing in generic code is the signal that a fix has been fitted to one caller — express it instead as a capability the contract exposes.

**Describe the contract.** Comments and public docs use the vocabulary of the layer they sit in. In public XML doc / JSDoc a concrete illustration is welcome where it reads as one possible implementation ("for example, an editor that emits several groups may…"), never as the definition of the behaviour.

---

## Layer Dependencies

**Dependency Flow** (unidirectional, always flows inward):

```
Api.Management ─┐
                ├→ Api.Common → Web.Common → Infrastructure → Core
Api.Delivery ───┘                   ↑
                                  Web.UI
```

**Key Principle**: Core has NO dependencies (pure contracts). Infrastructure implements Core. Web/APIs depend on Infrastructure.

Project-by-project dependencies, where service implementations live, and the patterns each layer uses are in [docs/architecture.md](docs/architecture.md).

---

## Code Comment Policy

**Default to no comment.** Applies to all code in this repository — C#, TypeScript, Razor, build scripts. Identifiers, small functions, and recognized idioms (a guard clause, a null check, an early return) carry their own meaning, even when some other layer has a reason to trigger them redundantly — that reason belongs to that layer, not to a comment here. Write one only for what *this* code genuinely can't say on its own: a non-obvious *why*, an invariant the types don't enforce, or an edge case it deliberately handles. Public members get XML doc / JSDoc, kept concise.

**When a comment is justified, pitch it at the altitude of the code it sits in** — the vocabulary of the layer it lives in, not the incident that prompted it. [General-Purpose by Default](#general-purpose-by-default) shows what that looks like in practice.

**Comments aren't a changelog.** An issue link (`#21996`) earns its place inline only while it's explaining a live *why* — a guard, a workaround, a regression test. It does not belong there as provenance (`// Fix for X`, `// Used by Y`, `// See PR #1234`); which task or PR produced a change lives in the commit message and PR description, where it stays accurate.

### TODOs

The one exception to "default to no comment" — deleted once the TODO is done, so it can't rot. Keep them short and trackable, anchored to an author or a version trigger: `// TODO (V19): remove once obsolete overload is gone`, `// TODO: pagination [NL]`.

---

## Testing Practices

A test for shared code asserts the general rule from [General-Purpose by Default](#general-purpose-by-default), not the scenario that reported it, and is named for the rule.

### Tests for a bug fix must fail before the fix

Verify any test you add for a bug fix actually catches the bug: either write the failing test first (TDD), or temporarily revert the production change and confirm the test fails before re-applying. A test that passes both ways proves nothing. Watch for coincidental passes — default seed/sort orders can make a buggy path produce the right answer for the test's specific inputs; construct inputs so the broken and fixed behaviours give visibly different results.

For integration tests that exercise caching or cache refreshers, see [tests/Umbraco.Tests.Integration/CLAUDE.md](tests/Umbraco.Tests.Integration/CLAUDE.md) — the harness disables caching by default, which can produce false greens.

---

## Verification Discipline

- **Fresh build before trusting a green.** Never treat `--no-build` or cached/incremental output as proof a change compiles or passes — a stale run can mask a compile error. Rebuild before reporting build or test state. (Integration tests have a related false-green trap — see [tests/Umbraco.Tests.Integration/CLAUDE.md](tests/Umbraco.Tests.Integration/CLAUDE.md).)
- **Grep the branch you think you're on.** A search only supports a claim against the branch actually checked out, so confirm HEAD is where you expect before drawing a conclusion from a grep. Easy to get wrong whenever the tree moves under you — reviewing a PR head, switching worktrees, or mid merge-up/rebase.
- **Remove unused usings — touched files only.** Before handing back C# changes, remove unused `using` directives (IDE0005) from the `.cs` files the change adds or modifies, and never sweep other files (unrelated churn causes merge-up conflicts). Run it per affected project, not the solution, which is slow to load: `dotnet format style <project>.csproj --diagnostics IDE0005 --severity info --include <files>`, then rebuild (a using may only be needed under an `#if` symbol).

Build, test and format commands are in [docs/build-and-ci.md](docs/build-and-ci.md#essential-commands).

---

## Repository Docs

| Doc | Covers |
|---|---|
| [docs/architecture.md](docs/architecture.md) | Projects, repository structure, project dependencies, architecture patterns, persistence layers, API versioning, known limitations |
| [docs/breaking-changes.md](docs/breaking-changes.md) | Obsolete constructors and methods, default interface implementations, removal schedule |
| [docs/git-workflow.md](docs/git-workflow.md) | Branch naming, PR process and naming, commit messages |
| [docs/build-and-ci.md](docs/build-and-ci.md) | Commands, package management, build configuration, SBOM pipeline, Claude GitHub workflows and labels |
| [docs/testing.md](docs/testing.md) | Running tests, integration-test database configuration |

---

## Project Guides

Each project's `CLAUDE.md` covers what is specific to that project and links back here for shared rules.

**Core and infrastructure**
- [Umbraco.Core](src/Umbraco.Core/CLAUDE.md) - Domain contracts, notifications, composers, scoping, property editors, cache refreshers
- [Umbraco.Infrastructure](src/Umbraco.Infrastructure/CLAUDE.md) - Service implementations, NPoco persistence, migrations, background jobs
- [Umbraco.PublishedCache.HybridCache](src/Umbraco.PublishedCache.HybridCache/CLAUDE.md) - Published content cache: seeding, serialization, invalidation
- [Umbraco.PublishedCache.HybridCache.Bounded](src/Umbraco.PublishedCache.HybridCache.Bounded/CLAUDE.md) - Opt-in bounded in-memory published-content cache
- [Umbraco.Examine.Lucene](src/Umbraco.Examine.Lucene/CLAUDE.md) - Full-text indexing and search

**Persistence providers**
- [Umbraco.Cms.Persistence.Sqlite](src/Umbraco.Cms.Persistence.Sqlite/CLAUDE.md) and [Umbraco.Cms.Persistence.SqlServer](src/Umbraco.Cms.Persistence.SqlServer/CLAUDE.md) - NPoco database providers
- [Umbraco.Cms.Persistence.EFCore](src/Umbraco.Cms.Persistence.EFCore/CLAUDE.md) - EF Core scoping, locking and migrations, with providers [EFCore.Sqlite](src/Umbraco.Cms.Persistence.EFCore.Sqlite/CLAUDE.md) and [EFCore.SqlServer](src/Umbraco.Cms.Persistence.EFCore.SqlServer/CLAUDE.md)

**Packages**
- [Umbraco.Cms](src/Umbraco.Cms/CLAUDE.md) - Meta-package for a default install
- [Umbraco.Cms.Targets](src/Umbraco.Cms.Targets/CLAUDE.md) - Minimal-install package: build props and targets shipped to every site, generated JSON schemas

**APIs**
- [Umbraco.Cms.Api.Common](src/Umbraco.Cms.Api.Common/CLAUDE.md) - OpenAPI handlers, serialization, OpenIddict authentication
- [Umbraco.Cms.Api.Management](src/Umbraco.Cms.Api.Management/CLAUDE.md) - Backoffice Management API
- [Umbraco.Cms.Api.Delivery](src/Umbraco.Cms.Api.Delivery/CLAUDE.md) - Headless Content Delivery API

**Web**
- [Umbraco.Web.Common](src/Umbraco.Web.Common/CLAUDE.md) - Web pipeline, routing, middleware
- [Umbraco.Web.Website](src/Umbraco.Web.Website/CLAUDE.md) - Surface controllers, members, view engine
- [Umbraco.Web.UI](src/Umbraco.Web.UI/CLAUDE.md) - The development web application
- [Umbraco.Web.UI.Client](src/Umbraco.Web.UI.Client/CLAUDE.md) - Backoffice frontend (`@umbraco-cms/backoffice`), with its own docs and skills
- [Umbraco.Web.UI.Login](src/Umbraco.Web.UI.Login/CLAUDE.md) - Login single-page app
- [Umbraco.Cms.StaticAssets](src/Umbraco.Cms.StaticAssets/CLAUDE.md) - Razor Class Library that packages the backoffice, login and website assets
- [Umbraco.Cms.DevelopmentMode.Backoffice](src/Umbraco.Cms.DevelopmentMode.Backoffice/CLAUDE.md) - In-memory ModelsBuilder compilation

**Imaging**
- [Umbraco.Cms.Imaging.ImageSharp](src/Umbraco.Cms.Imaging.ImageSharp/CLAUDE.md) and [Umbraco.Cms.Imaging.ImageSharp2](src/Umbraco.Cms.Imaging.ImageSharp2/CLAUDE.md) - Image processing

**Tests**
- [Umbraco.Tests.Integration](tests/Umbraco.Tests.Integration/CLAUDE.md) - Harness defaults that cause false greens
- [Umbraco.Tests.AcceptanceTest](tests/Umbraco.Tests.AcceptanceTest/CLAUDE.md) - Playwright end-to-end tests

---

## Editing These Docs

Agent knowledge is organized as a graph: this file routes to topic docs and project guides, and each of those links back up.

- **One home per fact.** Before adding a rule, search for where it already lives and link to it. A one-line summary beside the link is fine; a second copy of the rule is not.
- **Routers stay short.** A `CLAUDE.md` holds what the folder is, the rules that must always be in context, and a table of what to read before acting. Detail goes in a `docs/` file beside it.
- **Link, don't describe a path.** Use relative Markdown links with heading anchors (`[Scoping](docs/patterns.md#scoping)`), not bare paths or section numbers. Name skills by their exact `name`.
- **Check before you push.** `node build/check-markdown-links.mjs --fail-on-unreachable` reports broken links, anchors, paths, skill names, unclosed code fences, and files no link reaches from this one. It also runs in CI.

---

## Getting Help

- **Official Docs**: https://docs.umbraco.com/
- **Contributing Guide**: [.github/CONTRIBUTING.md](.github/CONTRIBUTING.md)
- **Issues**: https://github.com/umbraco/Umbraco-CMS/issues
- **Community**: https://forum.umbraco.com/
- **Releases**: https://releases.umbraco.com/
