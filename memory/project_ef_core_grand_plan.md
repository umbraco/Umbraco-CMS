---
name: project_ef_core_grand_plan
description: "The map of every repository still on NPoco and the proposed order of the remaining EF Core campaigns (content tier done 15-12-2026; B to G proposed, next not chosen) — where it lives on the campaign branch, its artifact, and how to update it"
metadata:
  node_type: memory
  type: project
  originSessionId: 1d62f47f-f4cd-4020-bc2d-5258c53ab109
  modified: 2026-11-26T12:03:15.006Z
---

Created 20-11-2026, right after main was merged into `v18/feature/ef-core-repositories` (merge commit `450b951b298`).

**Where:** `.claude/campaign/grand-plan/` on the orphan branch `campaign/ef-core-element-repository` (worktree at
`.claude/campaign/`, see [[project_ef_core_element_repository_campaign]] for the branch mechanics).
- `grand-plan.json` — the only source of truth: done list, campaigns A–H with repositories/lines/notes, loose ends, log.
- `GRAND-PLAN.md` — how the inventory was made, the proposed order and why, decisions table.
- `overview.html` — renders the JSON; artifact "EF Core Migration Map" at https://claude.ai/artifact/Dnds6W162dYKDBjiZoYZgJ.
  Update = edit the JSON, then Artifact publish with `url`, `file_path` = overview.html, `root` = `.claude/campaign/grand-plan`,
  `files` = {"grand-plan.json": "grand-plan.json"}. From a new session, `Artifact read` the URL first.

**State on 20-11-2026:** 25 concrete repositories on EF Core, 36 repositories/bases still on NPoco (~17k lines).
Proposed order (user has not yet chosen): A media+members on the content tier (retires NPoco `ContentRepositoryBase`,
frees the `Async*` names) · B entity tier · C versions+containers · D data types · E users+security ·
F infrastructure · G `DatabaseCacheRepository`/`IndexDocumentRepository`/`UserIdKeyResolver` · H retire NPoco bases (last).

**Why:** the user asked for a second area beside the campaign folders holding the "grand plan" of repositories, plus an artifact overview, so the next campaign can be picked and planned from it.

**How to apply:** when a campaign starts, set its status in the JSON to `planned`/`in-progress`, add a log row and republish; when it closes, move its repositories to `done` and add the campaign to `done.campaigns`. Refresh line counts from the two greps described in GRAND-PLAN.md rather than guessing.

**20-11-2026 (later):** campaign A split in the JSON: A = media (planned, plan in `ef-core-media-repository/`), A2 = members (proposed, depends on A, retires the NPoco bases and the `Async*` prefixes); H depends on A2 as well. Board for A: [[project_ef_core_media_repository_campaign]].

**20-11-2026 (later still):** campaign A set to `in-progress` on the map (PR 1 of the media campaign open as draft #24724, PR 1b added); the map's `why` text for A now says nine PRs.

**26-11-2026:** first easy win done outside a campaign plan: `DataTypeUsageRepository` and `PropertyTypeUsageRepository` moved to EF Core in #24780 (`186ab8c64de`); both are in `done.repositories`, removed from campaign D and the easy-wins list (D stays `proposed` with only `DataTypeRepository`). `done.lines` was bumped by the two new files (77) only, not recounted. The sibling-name loose end (#23447) is closed by media PR 3; the culture-aware published ordering TODO is still in `PublishableContentRepositoryBase`.

**04-12-2026:** members (A2) is `in-progress`: PR 1 (#24906) merged as 0f6b59c80a1, PR 2 (#24912) in review; the map's log has the row. Branch mechanics and PR state live in [[project_ef_core_member_repository_campaign]].

**01-12-2026:** media (A) is done and removed from the campaign list; `MediaRepository` is in `done.repositories`. Members (A2) are `planned`: plan and board in [[project_ef_core_member_repository_campaign]]. A2's `alsoCloses` was corrected (members free only the content tier's `Async` names; the entity and repository bases wait for H) and it has four known gaps with their planned answers. Two loose ends were added: the `V_18_0_0`/`V_19_0_0` namespaces of the EF Core plan block on a branch whose `version.json` now says 20, and `Async` names in other tiers that are already free. Publish detail that changed since this file was written: from the campaign worktree as working directory the `files` source is `grand-plan/grand-plan.json` (worktree-relative) and no `root` is passed. Upstream merges now come from `v20/dev`, not `main`.

**07-12-2026:** the map's A2 entry and log also carry PR 3 (#24935, the EF Core member group repository, open as a draft since 04-12-2026). Before publishing the map or a board from a machine that may be behind, read the live data file from the artifact and compare it with the committed one: on 07-12-2026 the member board was ahead of the campaign branch. Later that day two loose ends were added from the review of member PR 3, neither verified to fail: `RedirectUrlRepository` (Guid-keyed on the default cache policy) and `TemplateRepository.PersistNewItemAsync` (inserted node left tracked).

**15-12-2026:** members (A2) done and removed from the campaign list; the four member repositories are in `done.repositories`, the bases list says `ContentRepositoryBase` and `VersionedContentRepositoryBase`. A whole-`src` scan that day confirmed the content tier is fully on EF Core and that the map matches the code, with two corrections: `ContentRelationsUpdate` (an NPoco id-by-key read in a relations notification handler) added to G and to the easy wins, and the AuditEntry/Language/Webhook "NPoco leftovers" loose end removed (they were EF Core `db.Database.ExecuteSqlRawAsync`, a false positive of the `Database.*` grep). No campaign is marked next; B to G are `proposed`, the user picks.

**16-12-2026:** no campaign in flight; B to G still `proposed`. `v20/dev` was merged twice (15-12 as `f7106ebbef5` plus `9ad7a568e30`, 16-12 as `90e165ce712`, both pushed). One follow-up PR is open and ready for review: #25111, scope-local repository caches for the EF Core repositories (branch `v20/feature/ef-core-scope-local-repository-caches`, head `c73aa6b759b`, worktree `../wt-scope-caches` on the Linux machine only). The map's log has a dated "open at the end of the day" entry with what was left to the pipeline, and five loose ends were added: the language repository's shared lookup maps, `DictionaryRepository` cache keys (unverified), nine sync notification publishes in async code, upstream #24983 (seven DTOs will need EF Core index configuration and a no-op snapshot migration when it lands), and the upstream-broken `MalformedValue_IsNotIndexed` search test. The "Repository cache policies" loose end is marked as addressed by #25111 and goes when it merges.
