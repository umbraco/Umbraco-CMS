---
name: bulk-operations-skip-and-log-missing-items
description: A bulk write over many members must not throw because one member is missing; log a warning and carry on with the rest
metadata:
  type: feedback
---

A repository write that takes many member keys logs the keys it cannot find and continues with the members that exist. It does not throw.

**Why:** the user's words on 07-12-2026, about `AsyncMemberGroupRepository.AssignRolesCoreAsync` in PR #24935, which threw `InvalidOperationException` for a key no member has: "I don't think we should throw, instead I think we should log this and continue, someone could potentially change the role of hundres or thousands of members, if a single member isn't found we shouldn't abandon the whole opertaion".

**How to apply:** assign and replace roles now skip unknown member keys with one `Logger.LogWarning` and write for the rest. This supersedes the member campaign plan's decision row of 04-12-2026 ("assign and replace throw ... for a key no member has"), so do not restore the throw to match the plan. The user said nothing about unknown role names; those still throw, which was my call to leave alone. Reading this as a rule for other bulk writes over many entities (members PR 4 to PR 6) is my interpretation: propose skip-and-log there, and check with the user before applying it where a caller needs to know what was skipped. Related: [[project_ef_core_member_repository_campaign]].
