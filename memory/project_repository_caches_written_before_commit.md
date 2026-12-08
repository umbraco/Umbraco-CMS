---
name: repository-caches-written-before-commit
description: In the default cache mode repository caches are filled inside uncommitted scopes, so a rollback leaves entries for rows that never existed; how member PR 3 handled it for the by-name cache
metadata:
  type: project
---

In `RepositoryCacheMode.Default` the async cache policies (`AsyncDefaultRepositoryCachePolicy.CreateAsync`/`UpdateAsync`, and reads) write to the global isolated cache while the scope is still uncommitted, and nothing clears those entries when the scope rolls back. The member group repository's by-name cache (`AsyncMemberGroupRepository.GetByNameAsync`) does the same, as the NPoco `GetByName` did. Verified on 07-12-2026 with a temporary cache-enabled test: a scope that saved a group, read it by name and was disposed without `Complete()` left no row, yet the next `GetByNameAsync` still returned the group. The entry is sliding, so repeated lookups keep it alive.

**Why it matters:** the review bot raised it on PR #24935 for the coming service flow that creates a role when it is missing. A check through `GetByNameAsync` could see the phantom and skip the create.

**How to apply:** in PR 6 the "does this role exist" check inside a write must use `GetByNamesAsync`, which always reads the database (pinned by `GetByNamesAsync_Reads_The_Database_Even_When_The_Name_Is_Cached`), never `GetByNameAsync`. In PR 3 the limit was documented in the remarks rather than guarded: that was my call on 07-12-2026, following the bot's lighter remedy and the user's "match the NPoco repositories for now"; check the PR for whether the user later asked for a guard. A guard for the name cache alone needs the ambient `IScopeContext` in the repository (`IAmbientScopeContextStack` or `IEFCoreScopeProvider.AmbientScopeContext`; `AmbientScope.ScopeContext` is null on nested scopes), with a flag enlisted on writes and checked on by-name reads. A general fix belongs in the cache policies. Related: [[project_ef_core_member_repository_campaign]].

**08-12-2026, upstream fix exists:** the reviewer of #24935 pointed at the PRs that closed #24949 on `v17/dev` (#24952, #24957, #24971, merged by 06-12-2026): uncommitted entities and id/key pairs are kept out of the global caches until the scope completes. They touch the sync NPoco policies and the scope code. When a merge-up brings them to the EF Core integration branch, port the same behaviour to the async cache policies and to the member group by-name cache; it is on the member plan's follow-up list (§9). Until then the documented limit stands.
