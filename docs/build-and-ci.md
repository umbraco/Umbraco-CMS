# Build and CI

[← Repository root](../CLAUDE.md)

Commands, build configuration, package management, the build and release pipelines, pull request builds, the SBOM pipeline and the Claude GitHub workflows.

## Essential Commands

```bash
# Build solution
dotnet build

# Run all tests
dotnet test

# Run specific test category
dotnet test --filter "Category=Integration"

# Format code
dotnet format

# Pack all projects
dotnet pack -c Release

# Check links between CLAUDE.md files, their docs and skills (also runs in CI)
node build/check-markdown-links.mjs --fail-on-unreachable
```

## Important Files

- **Solution**: `umbraco.sln`
- **Build Config**: `Directory.Build.props`, `Directory.Packages.props`
- **Code Style**: `.editorconfig`, `.globalconfig`

## Centralized Package Management

**NuGet package versions** are centralized in `Directory.Packages.props`. There are two `Directory.Packages.props` files in the source tree, with multi-level merging enabled so the test file inherits from the root:

| File | Scope |
|------|-------|
| `Directory.Packages.props` (root) | Production source code packages — referenced by all `src/**` projects |
| `tests/Directory.Packages.props` | Test-only packages (NUnit, Moq, Bogus, BenchmarkDotNet, etc.) — adds entries on top of the inherited root file |

When updating dependencies, decide which file the package belongs in:
- A package used only by test projects → `tests/Directory.Packages.props`
- A package used by any production project (or by both production and tests) → root `Directory.Packages.props`

```xml
<!-- Individual projects reference WITHOUT version -->
<PackageReference Include="Microsoft.AspNetCore.OpenApi" />

<!-- Versions defined in Directory.Packages.props -->
<PackageVersion Include="Microsoft.AspNetCore.OpenApi" Version="10.0.0" />
```

**Opt-out**: `src/Umbraco.Web.UI/Umbraco.Web.UI.csproj` sets `<ManagePackageVersionsCentrally>false</ManagePackageVersionsCentrally>` and specifies versions inline (for `Microsoft.EntityFrameworkCore.Design`, `Microsoft.Build.Tasks.Core`, `Microsoft.ICU.ICU4C.Runtime`, etc.). Update those versions directly in that csproj when bumping. Two further `Directory.Packages.props` files exist under `templates/` for the project/extension templates and have their own version sets — keep `Microsoft.AspNetCore.OpenApi` aligned between the root file and `templates/UmbracoExtension/`.

## Build Configuration

- `Directory.Build.props` - Shared properties (target framework, company, copyright)
- `.editorconfig` - Code style rules
- `.globalconfig` - Roslyn analyzer rules

## Build and Release Pipelines

Building and publishing are separate Azure Pipelines. How to run, approve and retry a release is on the [Build and Release Pipeline](https://dev.azure.com/umbraco/D-Team%20Tracker/_wiki/wikis/D-Team-Tracker.wiki/3205/Build-and-Release-Pipeline) wiki page (Umbraco internal).

- **Build** ([build/azure-pipelines.yml](../build/azure-pipelines.yml)) builds, tests, and generates the API docs and BOMs, but publishes nothing. Its last stage, `Prepare_Release`, runs once Build and every test stage have succeeded, and only for a public release (a ref matching `publicReleaseRefSpec` in `version.json`) or an `isNightly` run. It tags the run `release` and publishes the `release-metadata` artifact (`kind`, `version`, `versionMajor`, `isPrerelease`).
- **Release** ([build/azure-pipelines-release.yml](../build/azure-pipelines-release.yml)) starts when a build run tagged `release` completes on a branch its `resources.pipelines` trigger includes. `Resolve_Release` validates the metadata. Then `Publish_Nightly` (kind `nightly`), `Publish_Prerelease` and `Publish_Public` (kind `public`) push through [build/templates/publish-to-feed.yml](../build/templates/publish-to-feed.yml), and `Upload_Dependency_Track` uploads the BOMs of a public release.

When editing them:

- **The metadata is a contract.** Fields written by `Prepare_Release` and read by `Resolve_Release` change together. `Resolve_Release` validates each value before it reaches a `##vso` logging command; validate any new field the same way.
- **Artifacts are fetched by name** from the `build` pipeline resource, at `$(Pipeline.Workspace)/build/<artifact>/`: `nupkg`, `npm`, `npm-testhelpers`, `csharp-docs`, `ui-docs`, `ui-api-docs` and `bom-*`. Renaming one in the build means renaming it in the release.
- **Deployment jobs download every artifact of every pipeline resource by default.** Start their steps with `- download: none`, then download only what the job needs.
- **Approvals are not in the YAML.** Each feed stage's jobs target an Azure DevOps environment (`Nightly Feed`, `Pre-release Feed`, `Public Feed`), and the approval checks and their timeouts are configured on those environments.
- **Trigger filters come from the release pipeline's default branch** ("Default branch for manual and scheduled builds"), while a triggered run uses the YAML at the build's commit. A filter change only takes effect once it reaches that branch.
- **Nightly parameters must exist in the build.** [build/nightly-build-trigger.yml](../build/nightly-build-trigger.yml) queues the build with `templateParameters`; a parameter removed from the build fails the nightly queue.
- **Configured only in Azure DevOps:** the environments and their checks, the release pipeline's default branch and `DT_API_URI` / `DT_API_KEY` variables, and the service connections.

## Pull Request Builds (Azure Pipelines)

[build/azure-pipelines.yml](../build/azure-pipelines.yml) runs less on a pull request (`Build.Reason` is `PullRequest`) than on branch, nightly and release builds. Only the pipeline-level check is required on GitHub, so skipped stages and jobs don't block merging.

- **macOS runs only outside pull requests.** The Unit and Integration matrices add their macOS entries with `${{ if ne(variables['Build.Reason'], 'PullRequest') }}`. A manual run on a PR branch has reason `Manual`, so it includes them.
- **Unit and Integration are skipped when no backend file changed.** The `changes` step in Build job `A` diffs the PR merge commit against its first parent and sets `backendChanged`. Both stages check it in their conditions. Files that don't count as backend are:
  - anything under `src/Umbraco.Web.UI.Client/`, `src/Umbraco.Web.UI.Login/`, `tests/Umbraco.Tests.AcceptanceTest/`, `.github/` or `.claude/`
  - `.md` files outside `tests/` and `EmbeddedResources/`

  When a .NET test or build step starts depending on files in one of those paths, take it out of the step's `$notBackend` regex.
- **The step fails open.** The stages compare `backendChanged` with `ne(…, 'False')`, and the step has `continueOnError`. An error or a missing value runs the tests. Keep both when changing it.
- **Pull requests leave out the `LongRunning` and `NonCritical` integration tests.** These are the `integrationNonReleaseTestFilter` and `nonWindowsIntegrationNonReleaseTestFilter` parameters. The release flag (`NBGV_PublicRelease`) and the agent OS aren't known when the template is compiled, so a `${{ if }}` can't choose the filter. [build/templates/integration-test-filter.yml](../build/templates/integration-test-filter.yml) works it out at runtime from the Integration stage's `isReleaseTestRun` variable and sets `fullTestFilter`, which `dotnet test` uses. Only an explicit `False` leaves tests out.
- **The integration test shards split the same tests differently.** Linux SQLite has two parts, macOS SQLite three and SQL Server three. In each matrix, every test except `ManagementApi` and `Umbraco.Search` runs exactly once. `ManagementApi` runs only in the nightly E2E pipeline, and `Umbraco.Search` has its own nightly job. A namespace change in one filter must be made in all three matrices.
- **E2E jobs check out shallow.** [build/nightly-E2E-setup-template.yml](../build/nightly-E2E-setup-template.yml) does the checkout (`fetchDepth: 1`) for every job that uses it, in this pipeline and in the nightly E2E pipeline. Don't add a step to those jobs that needs git history, such as nbgv.

## SBOM Generation & License Policy (Azure Pipelines)

`build/azure-pipelines.yml` generates a CycloneDX SBOM per project (Backend/NuGet, Login UI, Backoffice, E2E), each in its own job in the `Dependency_Track` stage, via **`umbraco-sbom`** (the `Umbraco.Internal.Sbom` .NET 10 global tool), not plain `dotnet CycloneDX` / `@cyclonedx/cyclonedx-npm`. It adds license-policy enforcement over CycloneDX. Repo (private): https://github.com/umbraco/Umbraco.Internal.Sbom — README has the full flag/exit-code/policy reference.

When editing those steps:

- **Output filenames and artifacts** (`bom-dotnet.xml`, `bom-login.xml`, `bom-backoffice.xml`, `bom-e2e.xml`) are mapped to Dependency-Track projects in the `Upload_Dependency_Track` stage of `build/azure-pipelines-release.yml` (which uses `build/templates/dependency-track.yml`) — keep them in step.
- **Usage**: `umbraco-sbom <path> --output-file <full-path> [policy flags]`. Only `--output-file` plus policy flags (`--allow-package`, `--allow-commercial`, `--allow-copyleft`, `--fail-on-unknown`, `--policy-allow-file`) exist.
- **Commercial packages** need `--allow-package`, else **exit 50**. Backend uses `nuget:SixLabors.*` (covers both `SixLabors.ImageSharp` and `.ImageSharp.Web`).
- **`isLatest`**: DT allows one latest version per project name, and projects are `Umbraco-CMS` (children `Umbraco-CMS-Backend` etc.) versioned by major. Only a stable public release of `main`'s major (read from `main`'s `version.json` at upload time) is marked latest; older-major releases upload with `false`.
- **Exit 10** = success-with-warnings (unresolved licenses; SBOM still written). Each step tolerates it: `if ($LASTEXITCODE -ne 0 -and $LASTEXITCODE -ne 10) { exit $LASTEXITCODE }; exit 0`.
- **Every BOM job** needs a `UseDotNet@2` (`useGlobalJson: true`) step before the tool install (the .NET 10 tool needs the SDK, including in the otherwise Node-only frontend jobs).
- **Backend** must restore before scanning: `umbraco-sbom` needs every project in the solution restored, including the two the solution restore skips (`Umbraco.Tests.AcceptanceTest.UmbracoProject`, `Umbraco.JsonSchema`).

## CI/CD — Claude AI Assistant

Two GitHub Actions workflows powered by `anthropics/claude-code-action@v1`. Advisory only — does not block merging.

### Workflows

| File | Trigger | Purpose |
|------|---------|---------|
| `claude-review.yml` | `pull_request: [opened, ready_for_review]` | Auto-review every non-draft PR using the `umb-review` skill |
| `claude.yml` | `@claude` comments, issue assign/label | Interactive assistant for PRs and issues |

### Auto-Review (`claude-review.yml`)

Runs the full [`umb-review`](../.claude/skills/umb-review/SKILL.md) procedure on every newly opened or un-drafted PR. Produces inline comments per finding and one summary comment with a verdict. Skips draft PRs. No turn limit.

### Interactive (`claude.yml`)

Responds to `@claude` mentions on PRs and issues. The trigger phrase is stripped before Claude sees the message, so:

- `@claude review` → light review using `gh pr diff` (not the umb-review skill)
- `@claude fix ...` → implements a fix on a new branch
- `@claude help` → answers questions about the codebase
- `@claude label` → applies labels
- `@claude` (empty) → defaults to `review` on PRs, `help` on issues

Also triggers on issue assignment to `claude` or adding the `claude` label. Gated: only runs when `@claude` appears in the comment/issue body. Max 50 turns.

**Allowed tools**:
- Auto-review: inline comments, `gh auth status`, `gh pr view/diff/comment/edit`, and `git diff/log/show/fetch`.
- Interactive: inline comments, `git`, `npm` and `dotnet`, file edits inside the checkout (`--permission-mode acceptEdits`), and the `gh` commands for PRs, issues and runs that the requests need (`gh pr view/diff/checks/comment/edit/create`, `gh issue view/comment/edit`, `gh search issues/prs`, `gh run view/list`). Node and .NET are set up from `.nvmrc` and `global.json`.

### Labels

Both workflows apply labels based on content:

**On PRs** (based on changed files):

| Label | Condition |
|-------|-----------|
| `area/frontend` | Files under `src/Umbraco.Web.UI.Client/` |
| `area/backend` | `.cs` files outside the frontend client |
| `area/test` | Only test files changed |
| `category/api` | Management or Delivery API files |
| `category/breaking` | Breaking changes detected |
| `category/localization` | Localization/language files |
| `category/test-automation` | Only test files changed |
| `category/refactor` | Pure refactoring, no new features |
| `category/performance` | Performance-related changes |
| `category/ux` | User-facing changes |
| `category/ui` | UI layer changes |

**On Issues** (based on content): same `area/*` and `category/*` labels, plus `affected/v14` through `affected/v17` and `affected/backoffice`.

Labels are only added, never removed. Claude applies only labels it is confident about.

### Key Implementation Notes

- **Checkout required** — the action internally runs `git fetch origin main` for trusted file restoration. Without `actions/checkout`, it fails with `fatal: not a git repository`.
- **`id-token: write` permission** — required for OIDC token exchange with the Claude GitHub App.
- **Workflow files must match `main`** — the action skips, with a warning, when the workflow file it runs from differs from the version on the default branch. A PR that changes `claude-review.yml` can't review itself, and reviews on other branches skip until the change has been merged up to `main`.
- **Mode decides the default tools** — `track_progress: true` runs the auto-review in tag mode, where the action adds read tools, file edits inside the checkout and its own commit tools. With a `prompt` and no progress tracking, the interactive and issue-deduplication workflows run in agent mode, where only `--allowedTools` applies: read-only tools always work, but file edits need `--permission-mode acceptEdits`.
- **Trigger phrase stripping** — the action strips `@claude` from comments before passing to Claude. Prompts must reference commands without the prefix (e.g., `review` not `@claude review`).
- **PR number injection** — the interactive workflow injects the PR/issue number into the prompt via `${{ github.event.issue.number }}` since Claude can't discover it from `gh pr view` when checked out on `main`.
