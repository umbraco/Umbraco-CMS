---
name: feedback_guid_keyed_async_repositories_need_guid_cache_policy_and_detached_inserts
description: "A Guid-keyed repository on AsyncEntityRepositoryBase must override CreateCachePolicy with AsyncGuidReadRepositoryCachePolicy (the default keys writes by int id and reads by Guid) and detach rows it inserts when it also deletes them set-based; the harness's AppCaches.NoCache hides the first"
metadata:
  node_type: memory
  type: feedback
  originSessionId: 1d62f47f-f4cd-4020-bc2d-5258c53ab109
  modified: 2026-12-04T09:27:27.298Z
---

Two traps found by review on the EF Core member group repository (member PR 3, 04-12-2026), both invisible to the integration harness:

1. `AsyncEntityRepositoryBase<Guid, T>` falls back to `AsyncDefaultRepositoryCachePolicy`, whose `GetEntityCacheKey(entity)` uses `entity.Id` (int) for writes and deletes while reads look up by the Guid key. With a real cache, `GetAsync` after `DeleteAsync` still returns the entity, a rename saved through another instance is never seen, and `GetAllAsync` never trusts the cache. Override `CreateCachePolicy()` with `new AsyncGuidReadRepositoryCachePolicy<T>(GlobalIsolatedCache, ScopeAccessor, DefaultOptions, RepositoryCacheVersionService, CacheSyncService)` (as `AsyncContentRepositoryBase` does) or the full-dataset policy with `entity => entity.Key` (as `TemplateRepository` does). Also override `DefaultOptions` when `db.Set<T>()` has no entity type (interfaces such as `IMemberGroup`).
2. `UmbracoDbContext` is one per outermost scope. Rows added with `Add`/`AddRange` + `SaveChangesAsync` stay tracked; a later `ExecuteDeleteAsync` does not tell the tracker; adding the same key again in the same scope throws `InvalidOperationException: The instance of entity type ... cannot be tracked`. Detach after the save (`db.Entry(row).State = EntityState.Detached`) for any row type the repository both inserts and deletes set-based (link tables above all).

**Why:** the harness registers `AppCaches.NoCache`, so cache-key mismatches never fail a normal integration test, and every test method opens a fresh scope, so the tracked-row collision never shows either.

**How to apply:** for every new Guid-keyed repository on the async base, add the Guid policy and a cache-enabled fixture (`CustomTestSetup` registering a real `AppCaches`, pattern `AsyncMemberGroupRepositoryCacheTest`) with GetAsync → DeleteAsync → GetAsync null and a rename through a second instance; and one test that removes and re-adds the same row inside one scope. See also [[project_ef_core_member_repository_campaign]].
