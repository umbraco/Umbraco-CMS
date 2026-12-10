---
name: npoco-string-comparison-parity-is-per-method
description: "NPoco forces case-insensitive matching only where Equals/Contains/StartsWith/EndsWith/SqlWildcard are used in an IQuery or Where<TDto>; == and WhereIn follow the collation. Check each ported method, and keep identity lookups case-insensitive with EF.Parameter(value).ToUpper()"
metadata:
  type: feedback
---

When porting an NPoco repository, do not describe its string matching as one rule. `ExpressionVisitorBase.HandleStringComparison` turns `Equals`, `InvariantEquals`, `SqlEquals`, `Contains`, `StartsWith`, `EndsWith` and `SqlWildcard` into `upper(col) = upper(@p)` or the LIKE form, on purpose ("no matter what the db setting"). A plain `==` and `WhereIn` emit a plain comparison and follow the column's collation. One repository mixes both: in the member repository `GetByUsername` and the service's `GetByEmail` were forced, `Exists(username)` and `GetMemberIds` were not; in the member group repository `GetByName` and `CreateIfNotExists` were forced, assign, dissociate and the username lookup were not.

**Why:** on 08-12-2026 I approved "matching follows the column's collation" for the EF Core member repository (#24977) on the PR description's word that NPoco used `upper()` everywhere. The user asked whether that was a good idea. It was not: member login and the ASP.NET Identity duplicate check reach the repository through `MemberUserStore.FindByNameAsync` and `FindByEmailAsync` with a no-op lookup normaliser, so on a case-sensitive database both would have become case-sensitive. Fixed in `095f33ff596`.

**How to apply:**
- Before accepting or writing a parity claim about matching, grep the NPoco method for `Equals(`, `==`, `WhereIn` and the wildcard helpers, one method at a time.
- Lookups that identify an account (username, email, and role or group names behind an identity store) keep NPoco's forced case-insensitivity. In EF Core write `column.ToUpper() == EF.Parameter(value).ToUpper()`; for a list, `list.Any(item => item.ToUpper() == column.ToUpper())`. Both keep the upper-casing of the value in SQL on SQLite and SQL Server.
- Never upper-case the value in .NET: under a Turkish collation the database upper-cases `i` to a dotted capital and the comparison fails.
- Test it on SQL Server by altering the column to `Latin1_General_100_CS_AS` (drop an index on the column first); SQLite cannot change a column's collation, so `Assert.Ignore` there.
- The member group repository had the same gap after #24935; closed on 10-12-2026 in #24977 for all four of its comparisons, the role calls included, so a name means the same group in a lookup and in an assignment. See [[project_ef_core_member_repository_campaign]].
- A column that indexes include cannot change collation, and an index a foreign key relies on cannot be dropped: recreate it on its key columns `WITH (DROP_EXISTING = ON)`. `AsyncMemberGroupRepositoryTest.MakeNamesAndUsernamesCaseSensitiveAsync` does it for `umbracoNode.text`.
