---
name: project_ef_core_member_repository_campaign
description: "The member NPoco-to-EF Core campaign (planned 01-12-2026, not started) — where the plan, status file and board live, the eight-PR shape, and the ten questions that still need the user's answer before the PRs that depend on them"
metadata:
  type: project
---

Planned on 01-12-2026 at the user's request ("plan out the member migration like we did for media and content"), on `v18/feature/ef-core-repositories` at `fb9e6804f14` (the `v20/dev` merge of the same day). Nothing is started. The campaign folder was committed and pushed to the campaign branch the same day, when the user asked for it.

**Where:** `.claude/campaign/ef-core-member-repository/` on the campaign worktree: `CAMPAIGN.md` (plan), `status.json` (source of truth), `progress.html` (page). Board artifact "Member Repository Campaign": https://claude.ai/artifact/JhRFdZ76bnRJGP3R5Wr3eo. On the map it is A2, status `planned` ([[project_ef_core_grand_plan]]). Branch mechanics as in [[project_ef_core_media_repository_campaign]].

**Shape (eight PRs: 1, 2, 3, 4, 5, 5b, 6, 7):** 1 six EF Core DTOs and one no-op migration; 2 a small hoist (the wide base stops requiring a per-version table, one per-kind ordering hook); 3 and 4 `AsyncMemberGroupRepository` and `AsyncMemberRepository` as additive scaffolding; 5 and 5b the external member and member filter repositories in place; 6 one cutover of `MemberService`, `MemberGroupService`, the identity stores and every consumer, deleting the NPoco member repositories, the NPoco `ContentRepositoryBase` and the sync content contracts; 7 renames (the member scaffolding and the content tier's `Async` prefix only).

**Decided 01-12-2026:** the user answered the ten planning questions (Q1 to Q10 in §8 of the plan) with "Go with recommendations, but ask me about 6 and 7 when we get to those prs". Q1 to Q5 and Q8 to Q10 are in the plan's decided table. Q6 (does `IMemberService` leave the shared membership interfaces) and Q7 (its reshaped contract, the old-to-new table in §5 PR 6) stay open on purpose: ask the user when PR 6 starts, before any code, and show them the table. Reading "6 and 7" as the questions rather than as PRs 6 and 7 is my interpretation; both questions block PR 6, so asking at PR 6 covers either reading. Q1 (migration namespace): PR 1 follows the `V_19_0_0` convention ([[project_pr_target_and_ship_version]]); the namespace of the whole EF Core block is a loose end on the grand plan.

**Traps found while planning (read from code, see the plan for line references):**
- `AsyncContentRepositoryBase` takes `TVersionDto` and writes through `db.Set<TVersionDto>()`; members have no per-version table (`cmsMember` is per node).
- The NPoco `MemberGroupRepository` publishes the group saving and saved notifications itself, on every role assignment even with nothing to create, and `CreateIfNotExists` inserts before the cancelable notification.
- `MemberUserStore.GetUsersInRoleAsync` passes the role name to `GetMembersByMemberType`.
- Nothing removes `umbracoExternalMember2MemberGroup` rows when a member group is deleted (not verified by a test yet; PR 3 writes the red test first).
- No test exercises the member username cache; a cache test needs the three harness overrides in `tests/Umbraco.Tests.Integration/CLAUDE.md`.
- [[project_member_service_async_tier]] still holds: the async members of `IMemberService` are bridges until PR 6.

**Why:** members are the last content kind on NPoco; the campaign is what retires the NPoco content base and frees the content tier's names.

**How to apply:** read `CAMPAIGN.md` top to bottom before any member PR; check §8 for the PR's questions and ask if one is unanswered; update `status.json` and republish the board at the points §6 names; never commit or push the campaign folder without being asked ([[feedback_dont_commit_without_explicit_ask]]). Upstream merges come from `v20/dev`; run [[project_merge_audit_procedure]] after each.
