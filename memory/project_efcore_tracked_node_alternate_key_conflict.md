---
name: efcore-tracked-node-alternate-key-conflict
description: A NodeDto left tracked after its insert collides on UniqueId (an alternate key in the EF model) when a node with the same key is added again in the same scope; detach after the insert
metadata:
  type: project
---

`NodeDto.UniqueId` is an alternate key in the EF Core model: several configurations point a foreign key at it with `HasPrincipalKey(x => x.UniqueId)` (`RedirectUrlDtoConfiguration`, `DocumentUrlDtoConfiguration`, and others). The DbContext lives for the whole scope. Repositories insert a node with `db.Nodes.Add` + `SaveChangesAsync` and delete with `ExecuteDeleteAsync`, so the inserted node stays tracked after its row is gone. Adding a node with the same key later in that scope throws `InvalidOperationException`: "cannot be tracked because another instance with the same key value for {'UniqueId'} is already being tracked".

Verified on 07-12-2026 in an isolated EF Core 11.0.0 console app and then against `AsyncMemberGroupRepository`: a test that saves, deletes and saves a group again with the same key in one scope failed with this exception. Fixed there in PR #24935 (commit `a546ab53974`) by detaching the node in a `finally` after the insert. `TemplateRepository.PersistNewItemAsync` still leaves its node tracked; that is not reproduced and is recorded as a loose end on the grand plan. The wide base `AsyncContentRepositoryBase.PersistNewNodeAsync` has the same defect: on 07-12-2026 the save, delete, save-again sequence failed there for members and, through a temporary probe, for media. `AsyncMemberRepository` detaches its node and member rows itself (PR #24977); the base is not fixed.

**Why:** set-based deletes and updates bypass the change tracker, so its view goes stale. Composite-key link rows hit the same thing and are already detached in `AsyncMemberGroupRepository.AssignRolesCoreAsync`.

**How to apply:** when writing or reviewing an EF Core repository that adds a `NodeDto` (member campaign PR 4 and PR 5), detach the node after the last `SaveChangesAsync` of the insert, or at least test save, delete, save with the same key in one scope. Related: [[efcore-notracking-requires-astracking]], [[project_ef_core_member_repository_campaign]].
