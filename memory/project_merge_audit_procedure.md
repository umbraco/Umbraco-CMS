---
name: project_merge_audit_procedure
description: Three mechanical checks that catch work lost in a merge-up between the EF Core branches — missing-added-lines, fork cross-reference, and normalised method-pair diff
metadata:
  type: project
---

After resolving conflicts on a merge-up, run all three — each catches a different class of loss:

1. **Missing-added-lines scan.** For every file changed by *both* sides (`comm -12` of the two
   `git diff --name-only <merge-base> ...` lists), check each line the other side added is present
   in the merged file. Anything reported is either a deliberate adaptation (async/EF Core form) or
   a lost change; there is no third category.
2. **Fork cross-reference.** For each `Async*.cs`, find the same name without the prefix **anywhere
   in the repo** (the EF Core forks sit in a different directory from their twin, so a same-directory
   search misses them) and check whether the other side changed it. See [[project_async_fork_merge_hazard]].
3. **Normalised method-pair diff.** Extract a forked method pair with
   `awk -v pat="    <signature>" 'index($0,pat)==1,/^    }$/'`, normalise the intended naming
   differences (`EFCoreDtos.` prefix, `BuildEFCoreDto`→`BuildDto`), then `diff`. What survives is
   real drift. This is the only check that finds a fork living inside a shared file.

Then `dotnet build` (the first `--no-incremental` pass fails MSB3030 on
`appsettings-schema.Umbraco.Cms.json`, which the JsonSchema tool generates during that same build —
not a real error), then unit + targeted integration tests.

**Why:** the compiler catches async-API breakages ([[project_v19_dev_merge_async_reconciliation]]);
nothing catches a fix that landed in a stale twin.

**How to apply:** `dotnet build` also rewrites three `package-lock.json` files with local-npm churn —
`git checkout --` them before committing, per [[feedback_watch_for_stray_file_changes]]. After any
scripted bulk edit, diff the whole file, not the match count ([[feedback_regex_bulk_edit_overmatch]]).

**Fourth check (added 2026-10-08): lost usings.** Git's auto-merge happily drops a `using` that upstream removed as unused while our async code still needs it (`TemplateService` lost `Configuration.Models`, the Search.Core strategies lost `Umbraco.Cms.Core`). The compiler catches these, so always finish with a full `dotnet build umbraco.sln`; with the .NET 11 SDK the first solution build can fail MSB3030 on `appsettings-schema.json` and simply needs a second run. Also run the missing-added-lines scan over `tests/` as well as `src/`; the 2026-10-08 merge produced only async-adaptation hits in both, which is the expected clean result.

**09-11-2026:** scripted both checks: `audit1.py` (upstream-added lines missing from each both-changed file, trivial lines filtered) and a fork sweep (`git ls-files 'src/**/Async*.cs'`, twin = name minus `Async`, `git diff --shortstat <base> MERGE_HEAD -- <twin>`). Also list upstream-changed paths absent from our tree: our renamed `Async*` twins and upstream's own deletions show up there, nothing else should. Expected clean result: audit 1 reports only async/EF Core adaptations; the fork sweep names the twins to diff by hand.

**20-11-2026 merge of main (`76409cdfa66`) into v18/feature/ef-core-repositories:** added a fifth check, *renamed-twin audit* (`audit2.py`): an explicit map {upstream path → our renamed/forked path} (the `R`/`D` rows of `git diff --name-status -M50% <base> HEAD` whose source upstream also changed, plus the `Async*` sweep hits), then the same missing-added-lines test against the *working tree* of the target. Git rename-detected three `Async*` service bases (R086–R097) and merged upstream's hunks in itself; the EF Core repository bases under `Implement/EFCore/` are never rename-detected (<50 % similar) and showed up only through this check — this time all hits were already covered (EF Core LINQ escapes LIKE itself, the composition-removal raw SQL was already scoped correctly, the NodeId tiebreak had been ported by hand). Both snapshots verified with `has-pending-model-changes --no-build` (global `dotnet-ef` must match the package version; SQL Server needs the provider name swapped in `src/Umbraco.Web.UI/appsettings.json` for the duration and restored after).

**01-12-2026 merge of `origin/v20/dev` (`4c867f28031`, 128 commits, base `76409cdfa66`) into v18/feature/ef-core-repositories, 10 conflicted files, 28 both-changed:** no upstream DTO, plan or EF Core model change, so no snapshot work. Carried by hand: `PublishedRouter` gained `IDocumentPublishStatusQueryService` and `IPreviewSessionService` (upstream's obsolete ctor dropped; its new sync `IIdKeyMap.GetKeyForId` has no sync twin here, bridged with `GetKeyForIdAsync(...).GetAwaiter().GetResult()` inside the sync `FindDomain` local function; the auto-merge had duplicated the `_idKeyMap` field); the rename-detected `AsyncContentTypeServiceBase` got upstream's `ValidateLocked` rewrite (#24768, `aliasesToCheck`) auto-merged but upstream's `DeleteLocked`/`PublishDeleted` split was not adopted (all-async file, `PublishAsync` used directly); `ContentService.MoveAsync` adopted `UnpublishRestoredRoot` and the per-culture `TreeChange` branch refresh (#24740); the deleted NPoco `ContentTypeRepositoryBase` showed as a DU conflict and its #24673 fix (removed-composition property data for every kind) was ported into the EF Core `AsyncContentTypeRepositoryBase` raw SQL by dropping the node join and object-type filter; upstream's new `MemberTypeSensitivePropertyNotificationHandler` calls sync `IMemberTypeService.Get`, made an `INotificationAsyncHandler` (registration `AddNotificationAsyncHandler`). Test ports: 49 compile errors in 15 files delegated to one agent with an API table; `LongRunningOperationServiceTests` mocks `AmbientScopeContext` on the EF Core `IScopeProvider` instead of `Context`. Generated files in the merge (`OpenApi.json`, `package-lock.json`, `*.gen.ts`) were byte-identical to upstream, so they are merge content, not churn.

**16-12-2026 merge of `origin/v20/dev` (`734f1fcd04b`, 65 commits, base `7f7aacab90d`) into v18/feature/ef-core-repositories, 12 conflicts, 21 both-changed, merge commit `90e165ce712`:** two cheaper checks that replace most of the hunk reading. (1) *Identity check*: every file only upstream changed (`comm -23` of the `--no-renames --name-only` lists) must be byte-identical to `origin/v20/dev` in the merged tree (`git diff --quiet origin/v20/dev -- <file>`); whatever differs is a deliberate adaptation and nothing else is allowed in that list (499 of 508 identical, 9 adapted). Hunk-audit only the both-changed files. (2) *PR on top*: after merging the feature branch into an open PR branch, `git diff <old base> <old head> | git patch-id --stable` must equal `git diff <merge commit> | git patch-id --stable` from the PR worktree. Upstream turned every `CLAUDE.md` into a short router with `docs/` topic files (#24831, #24832) and added a CI link check: run `node build/check-markdown-links.mjs --fail-on-unreachable` (it reads tracked files, so `git add` new docs first). Our EF Core DTO guide is now `src/Umbraco.Infrastructure/docs/ef-core-dto-migration.md`, the EF Core LINQ rules sit in `docs/repositories-and-services.md#ef-core-linq`, and the dissolved `Umbraco.Cms.Persistence.EFCore/CLAUDE.md` stays deleted (upstream links to it get pointed at Umbraco.Infrastructure or the provider guides). Carried by hand: #24987 (URL segments persisted inside the content transaction through `ContentRefreshNotification`; our EF Core base publishes it before the published-flag flip like NPoco, and `SortChildren` is set-based upstream too) needed `GetByIdAsync` under upstream's new `ReadLock(ContentTree)` in `DocumentUrlService`, async `IKeyValueService`/`IContentService` in the `V_17_10_0` repair migration and its start-up handler, and `GetParentEntitiesByChildIdsAsync` in `RelationOutputCacheEvictionHandlerBase` (#24997). `Microsoft.EntityFrameworkCore` and `.Relational` are ours alone in `Directory.Packages.props` and must follow upstream's EF Core bump by hand.
