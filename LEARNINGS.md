# Campaign learnings

Carried from one NPoco to EF Core campaign to the next. Read this before planning a new campaign on this branch, and add to it when a campaign closes.

Campaigns so far:

| Campaign | Folder | Ran | PRs |
|---|---|---|---|
| Element repository and service | `ef-core-element-repository/` | 08-10-2026 to 19-11-2026 | Nine, all merged; last one `cfaf78790e7` (#24678) |
| Media repository and service | `ef-core-media-repository/` | 20-11-2026 to 01-12-2026 | Eight merged (1, 1b, 2, 3, 3b, 4, 6, 7; PR 5 withdrawn); last one `b071a81783a` (#24837) |
| Member repositories and service | `ef-core-member-repository/` | 01-12-2026 to 15-12-2026 | Eight, all merged; last one `90c133c40a3` (#25059) |

## How this branch is organised

- One folder per campaign, each with its own `CAMPAIGN.md` (plan), `status.json` (source of truth for progress) and `progress.html` (page source for the board artifact).
- `grand-plan/` is the map above the campaigns: `GRAND-PLAN.md`, `grand-plan.json` (every repository still on NPoco, grouped into proposed campaigns in order, plus loose ends) and `overview.html` (page source for the "EF Core Migration Map" artifact). Update it when a campaign starts or closes.
- The branch is an orphan branch checked out as a worktree at `.claude/campaign/` in the main checkout. Nothing here ever goes on a PR branch.
- `sync-memory.sh` / `sync-memory.ps1` and the `memory/` snapshot live at the branch root since 20-11-2026 and are shared by every campaign.
- The branch is still named `campaign/ef-core-element-repository`. Renaming it means a new remote branch and a new `git worktree add` on every machine.

## What worked

- **Small PRs in a fixed order.** Schema first (DTOs and a no-op migration), then hoists that change no behaviour, then the new repository as a purely additive PR with its tests, then the service cutover that deletes the NPoco repository, then a last PR for deletions and renames. Each was reviewable on its own.
- **Hoist before you add.** Moving the generic logic into the shared base first kept the new repository thin and avoided a fork that goes stale on every merge-up.
- **Spike the risky design point on both providers before committing to it.** The generic row and query hook were proven on SQLite and SQL Server before the rest of the plan depended on them.
- **Write the contract rules into the plan.** Guid keys, the `GetAll`/`GetMany` split, no `IQuery` or `out` totals, `Attempt` with a status enum, Guid user key, trailing `CancellationToken`. They were only implied at first, and were then enforced by greps in the acceptance of the PRs that add contracts.
- **Record the known-failing baseline on day one.** It stopped unrelated red tests from being treated as regressions in every later PR.
- **`status.json` as the single source of truth**, with the page only rendering it. Any session on any machine can pick up from it.
- **A dated decisions table in the plan.** Most "why is it like this" questions in later PRs were answered from it.
- **Independent reviewer after each PR.** It caught the one real regression of the campaign (an empty notification and an audit row on every content type delete) and one wrongly removed public member.
- **Review rounds with different angles (members).** On the service cutover, one reviewer traced end-to-end flows (login, registration, public access, back-office editing) down to the repositories, another checked contracts and conventions, a third looked for what the others likely missed. Each round found something real (a role store ignoring a rejected write, a delete that was case-sensitive on one collation, webhook bodies losing their member ids).
- **Brief a reviewer with the defect class, not the fix (members).** After a reviewer found that a cache fix only worked in one kind of scope, a second reviewer given the class of the bug and the files, but not the fix, found the remaining instances and two older defects in the shared scoping code, and said what it had checked and found fine.
- **Measure before hoisting (members).** A bulk save of 3 000 members was timed in one scope and in batches before deciding on a base change. The numbers, not the principle, decided whether the wide base's tracked rows got their own PR.
- **A parity suite with a coverage table from the start (members).** The lesson of the element campaign was applied: `MemberServiceParityTests` mapped every kept and changed behaviour of the plan to a named test before review.
- **Two reviewers, one with the upstream reference and one without (scope caches, #25111).** The first judged the change against upstream's NPoco code, the second read it on its own terms. Their findings overlapped little, and where they disagreed (is a gap "shared with upstream" or ours?) the answer came from reading the same-named upstream member, not from either report.
- **Merge-up audit in two cheap checks (v20/dev, 16-12-2026).** Every file only upstream changed must be byte-identical to upstream in the merged tree; whatever differs is a deliberate adaptation, and that list should be short enough to read. Hunk-audit only the files changed on both sides. For an open PR on top, the PR's diff must have the same `git patch-id` before and after the merge.

## What cost time, and what to do instead

- **The baseline fix was left optional until the end.** The last PR then had to be stacked on it to get green tests, retargeted, and rebased once the lower PR merged with an extra review commit. Next time: if a known-failing baseline can be fixed by a small independent PR, do it first.
- **Stacked PRs.** Point the upper PR at the lower PR's branch so it shows only its own changes. After the lower PR is squash merged, rebase the upper PR's own commits onto the integration branch (`git rebase --onto <integration> <old base>`) and force push with a lease. A merge instead leaves the lower PR's commits in the list and conflicts on anything the lower PR changed late.
- **Review findings became extra PRs (2b and 4b).** Both were cleanups of something an earlier PR left half-true (setters added only to rebuild a graph; a nullable parameter nothing could handle). Expect one or two of these and leave room in the numbering.
- **A shared base hardcodes the first entity's flavour.** Moving the second entity onto the async engine exposed hardcoded Content notifications and the document recycle bin id. Before a cutover, grep the base for constants and notification types that belong to the entity that got there first, and turn them into hooks.
- **"Unreferenced" is not "removable".** A protected member of a public class is public API with zero callers. Check the declaring type's accessibility before an orphan sweep deletes anything.
- **Parity changes that touch the already-migrated entity get reverted.** A change made for the new entity that also alters document behaviour needs its own decision; do not fold it into a cutover.
- **Renaming scaffolding onto freed names hides merge-up conflicts.** Once an `Async*` type takes the name of the sync file it replaced, a merge-up from upstream merges sync hunks into the async file instead of raising a modify/delete conflict. Every hunk landing in those files has to be walked by hand. List the affected files in the plan when the rename happens.
- **Per-step commits.** Recording a tree per step and committing later only works if nothing is edited after the snapshot. If review rounds follow, the intermediate trees have to be adjusted and are no longer the states that were built.
- **Bulk edits.** Git Bash `sed -i` rewrites CRLF files as LF; use a script that preserves line endings and the BOM. After any scripted rename, diff the whole file and grep a `--no-incremental` build for `CS1574`.
- **EF Core code that needs logic from a repository not yet migrated.** Keep it in EF Core where it is used and mark both ends with a `TODO` naming the move, plus a decision row. Do not route it through the NPoco repository or add new `IQuery` use.

- **Parity tests without a coverage table.** PR 6's plan listed 18 behaviours to keep or change; after two review passes four still had no test and one test passed under both the old and the new rule. Before calling a parity suite done, map every plan item to a test name, and name each test for the rule it proves, not the scenario that prompted it.

- **A hoist that does not shrink the code is not worth its hooks.** The media campaign implemented a wide service base (PR 5) that moved about 1 000 lines into a dozen hooks every kind had to go through, for a benefit only the next cutover would see. It was withdrawn the same day and `MediaService` was written as a self-contained copy instead; the accepted cost is a hand-walked merge-up. Decide a service-tier hoist on the diff it produces, not on the principle.

- **Tests that only use a root EF Core scope (members).** Services open an NPoco core scope, so EF Core repositories run inside a bridge scope; nested EF Core scopes are another shape again. `AmbientScope.ScopeContext` is null in both, so a cache change deferred through it passed its tests and did nothing in production. Read the context from `IAmbientScopeContextStack`, and test scope-dependent behaviour through `ICoreScopeProvider`, a nested scope and a root EF Core scope.
- **The integration harness hides cache bugs.** `AppCaches.NoCache`, a no-op messenger and unregistered cache notification handlers make cache tests pass either way (`tests/Umbraco.Tests.Integration/CLAUDE.md`). A Guid-keyed repository on the default cache policy files writes by int id and reads by Guid, and set-based deletes leave rows tracked; both only showed with a real cache.
- **EF Core tracking and materialisation differ from NPoco (members).** A tracked `NodeDto` collides on its `UniqueId` alternate key when the same node is added again in one scope: detach after insert. EF Core writes the backing field on insert, bypassing a getter that maps 0 to null, so a group without a creator failed its foreign key. Check every EF Core insert of a DTO whose NPoco getter or setter carries logic.
- **String comparison parity is per method (members).** In NPoco, `Equals` and the wildcard helpers force `upper()`, while `==` and `WhereIn` follow the collation, so one repository can mix both. Decide case handling per lookup and write it into the plan; identity lookups (username, email, group name) stay case-insensitive on every collation.
- **Bulk operations and missing items (members).** A bulk role assignment first threw on one unknown member, which stopped the whole batch. Skip and log missing items instead, and say so in the contract.
- **Never run two integration test hosts at once.** A SQLite and a SQL Server run in parallel both write `Views/defaultTemplate.cshtml`, and the loser fails random tests in `SetUp`.
- **Review points offered as follow-ups (members).** The reviewer offered several points as later work; the user chose to handle them all in the open PR. One of them (create-and-save returning an attempt) only made sense aligned across documents, media and members, so a member PR changed the other kinds too. Expect alignment changes to reach every kind, and budget a review round for them before the PR is called done.
- **Long stacks and squash merges (members).** Four PRs were stacked (4, 5, 5b, 6, then 7 on 6) and rebased in turn after each squash merge. Before each `rebase --onto`, prove the squash commit's tree equals the lower PR's head (`git rev-parse <sha>^{tree}`). A rename PR stacked on a PR under review conflicts with every late edit to the files it renames, and picks up new references under the old names: grep the old names after every rebase.
- **Inventories decay (grand plan).** The first inventory grepped the repositories folder for `Database.*`: it counted EF Core raw SQL (`db.Database.ExecuteSqlRawAsync`) as NPoco, so three migrated repositories sat on the map as loose ends for weeks, and it missed `ContentRelationsUpdate`, a notification handler with an NPoco read. Rescan the whole of `src` at each campaign close, and match NPoco's own types (`Sql<ISqlContext>`, `IUmbracoDatabase`, `scope.Database`, `using NPoco`), not a method name both ORMs share.
- **A hung CI job is not a failed test.** When a job dies at the 60-minute limit with no test log, compare its duration with the same job on the last few builds through the Azure timeline API (public, no sign-in). Normal duration elsewhere and a green run of the same code mean a rerun, not an investigation.
- **Scripted edits after hand edits.** A generic regex run after some call sites had been edited by hand wrapped those sites twice. Run the scripted pass first and hand-edit after, or make the pattern skip what is already converted.
- **A parity gap claimed against the wrong upstream member (scope caches).** Our set-based `UpdateSortOrderAsync` was compared with upstream's `ContentService.Sort`, which saves each item, and got a cache mark "for parity". Its real counterpart, `SortChildren` with the set-based `UpdateSortOrder`, does not mark. The mark was kept, but the PR description had to be corrected a day later. Before calling something a parity gap, find the upstream member with the same name and shape.
- **State kept beside a cache (scope caches).** Scope-local caches are discarded on a rollback; anything a repository keeps next to its cache and changes as it writes (the language repository's ISO code maps) is not, and has to be restored when the writing scope rolls back. Grep a repository for fields it mutates in its persist methods before moving it onto scope-local caches.
- **A timed full-suite run next to other builds.** The full SQLite integration suite takes about 30 minutes on its own. With a solution build and the unit tests running in a second worktree it passed its 50-minute limit and produced no result. Give it the machine, or a limit of an hour and a half.

## Working agreements that held throughout

- Never commit, push or open a PR without being asked in that moment. Never commit this folder on a PR branch.
- Breaking changes are allowed on the integration branch: no obsolete constructors or forwarding overloads.
- PR descriptions are short: what changed, why now, what breaks, how it was tested.
- Review bots flag breaking changes on every PR; answer once that they are allowed here.
- Locally, run the tests the change touches plus a red-first proof for behaviour changes. Full suites run on the pipeline.

## Pointers for the next campaign

Members closed the content tier on 15-12-2026, when PR 7 (the renames) merged. The grand plan lists what is left; check it before relying on these.

- Still on NPoco across all three content campaigns: versions, containers and the database cache (campaigns C and G on the grand plan), the entity tier (B), users and security (E).
- Two shared EF Core scoping defects are grand plan loose ends since 14-12-2026: a root EF Core scope exits its scope context before its NPoco inner scope commits, and reports its own `Completed` flag; the bridge scope ignores a nested core scope's repository cache mode. Anything that defers work to scope exit, or relies on a scoped cache, is affected until they are fixed.
- Since #25111 (open on 16-12-2026) the EF Core repositories keep uncommitted entities out of the global caches the way upstream does: a write marks its entity type, and the types built from it, and the scope then reads and writes its own cache. A new repository gets this from `AsyncEntityRepositoryBase.SaveAsync` and `DeleteAsync`; a write that goes around them, or changes another entity type's rows, has to call `MarkCacheWritten` itself. Check the grand plan for whether the PR has merged.
- Since the v20/dev merge of 16-12-2026 a document's URL segments are written inside the content transaction, by a handler of `ContentRefreshNotification` (upstream #24987). An EF Core document write that skips `OnUowRefreshedEntityAsync` therefore also skips its URL segment rows; upstream's `DocumentUrlPersistenceTests` cover save, publish, move, trash, copy, rollback and sort.
- Upstream's agent docs are routers since 16-12-2026: each `CLAUDE.md` is short and links to `docs/` topic files, and CI runs `node build/check-markdown-links.mjs --fail-on-unreachable`. The EF Core DTO guide is `src/Umbraco.Infrastructure/docs/ef-core-dto-migration.md`; the `umb-edit-agent-docs` skill has the rules for editing any of them.
- `MediaService.cs`, `MediaRepository.cs`, `MemberRepository.cs`, `MemberGroupRepository.cs`, `IContentRepository.cs` and `IContentServiceBase.cs` carry the sync file names. Every merge-up from `v20/dev` has to be audited for upstream hunks landing in them.
- `Async*` names outside the content tier (content type bases, editing and list-view service bases, the entity and repository bases) still carry the prefix; the grand plan lists them as a loose end.
