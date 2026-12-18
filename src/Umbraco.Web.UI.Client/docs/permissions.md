# Permissions

[← Umbraco Backoffice](../CLAUDE.md) | [← Monorepo Root](../../../CLAUDE.md)

**Module**: `@umbraco-cms/backoffice/permission`
**Location**: `src/packages/core/permission/`

---

One registry, `umbPermissionRegistry`, decides whether **permission verbs** such as `Umb.Document.Update` are permitted where they are checked. Sources push permissions into it, evaluators interpret scoped ones, and consumers ask it. A consumer never learns which source or type answered, so a new reason to allow or deny a verb needs no change where the verb is checked.

## Model

| Term | What it is |
|---|---|
| Verb | A string named like an alias, such as `My.HeaderApp.Open`. When it guards a server operation, it matches the server's verb exactly. |
| Permission | `UmbPermission`: `{ type, meta?, allow?, deny?, denyReason? }`. |
| Type | Defines a permission's `meta` and which evaluator reads it. `'global'` (`UMB_GLOBAL_PERMISSION_TYPE`) applies everywhere and needs no evaluator. |
| Source | Code that calls `umbPermissionRegistry.setSource(key, permissions)`. |
| Evaluator | A `permissionTypeEvaluator` extension for one type. Created for each check whose verbs its type's permissions mention, on the checking host, so it reads that host's contexts. |

Some sources always run. The `globalPermission` manifests, the server's environment permissions (as `'global'` denies) and the current user's defaults (as a `'global'` allow) already reach the registry; a package declares, allows and gates its verbs, but never pushes these again.

## How the registry decides

Deny by default, so a verb nobody grants stays hidden. Per verb: a `'global'` deny blocks it. Otherwise the evaluators whose type's permissions mention the verb decide: a `false` from any of them blocks, and a `true` permits without needing a `'global'` allow. An evaluator that leaves the verb out has no say, and one that fails to load denies. If no evaluator gives a result, a `'global'` allow decides. Then `allOf` needs every verb, `oneOf` at least one.

### `permitted` is three-valued

`UmbPermissionDecision.permitted` is `undefined` until decided. Show or enable on `permitted === true`; react to a denial (read-only, forbidden) on `permitted === false`. Decide on `permitted`, never on `denyReasons`.

## Scope

A check names only verbs. Where it applies comes from the contexts on the checking host: evaluators read them there, so the same verb can be permitted on one host and denied on another, and a source never needs to know every entity. A part without its own entity context follows the entity around it. An evaluator decides only from the contexts the checking host provides, so every host that gates a verb must provide what its evaluators read.

## Choosing an approach

Pick by what decides whether the verb is permitted:

| Decided by | Approach | Skill |
|---|---|---|
| Nothing: on for everyone unless something denies it | A `globalPermission` manifest | `general-add-permission` |
| State available app-wide that an existing condition expresses, such as the server's runtime mode (`Umb.Condition.Server.IsProductionMode`) | A `globalPermission` manifest with that condition; it allows or denies the verbs while the condition is met. Its conditions run on an app-wide host, so conditions that need an entity or workspace are never met. | `general-add-permission` |
| What admins assign to user groups | An `entityUserPermission` for the entity type. The group's defaults reach the registry as a `'global'` allow; per-entity assignments need an owner type, see [Types assigned per entity](#types-assigned-per-entity) | `general-add-user-permission` |
| State the package owns or loads, such as a license or feature flag | A source pushing `'global'` permissions | `general-create-permission-source` |
| Where it is checked: which entity, its ancestors, its content type | A type with an evaluator, and a source for its permissions | `general-create-permission-source` |

When the task doesn't make this clear, ask the user: who decides (nobody, admins per user group, admins per entity, or the package from state), whether the answer changes with what is open, and whether the server enforces the operation.

## Types assigned per entity

When the server stores user-group permissions per entity, the entity type has an **owner type**. `'document'` is the reference: `src/packages/documents/documents/permissions/`.

- **Owner source.** One source turns the current user into permissions of the type: one without `meta` from `fallbackPermissions` (the defaults), and one per entity that has its own permissions in `user.permissions` (matched by the server's `$type`). Each `allow` keeps only the verbs an `entityUserPermission` registers for the entity type. Other sources push only denies of the type's verbs.
- **Evaluator.** Grants come from the nearest permission on the entity's path (the entity and its ancestors) that has an `allow` list, even an empty one; without one, from the defaults. A deny on the path, or without `meta`, blocks. It denies every verb it doesn't grant, because the defaults also reach the registry as a `'global'` allow and would otherwise permit what the entity's permissions withhold.
- **Start nodes.** When users have start nodes for the entity type, the evaluator grants nothing outside them and answers `undefined` until they are known. At a root the path is empty, so only root access passes.
- **Hosts.** On a host without an entity context the evaluator denies every verb, so the type's verbs are never permitted in, for example, a header app or dashboard. List the entity types whose hosts gate the verbs: the entity itself, and its folders, root or recycle bin root wherever a verb such as Create is checked there. Each of those hosts, tree and collection items included, must provide the entity and its ancestors; without ancestors, a permission on a parent doesn't reach what is below it. The evaluator may also deny on entity types outside the list, where it can't check the path or start nodes.
- **One type per entity type.** When the server stores per-entity permissions for more than one entity type, such as items and their folders, each gets its own type, `meta` key, verbs and evaluator. One owner source may push all of them, and shared path logic can live in a base class.

## Consuming

- Manifests: `Umb.Condition.Permission` (`UMB_PERMISSION_CONDITION_ALIAS`) with `allOf`/`oneOf`.
- Code: `umbPermissionRegistry.permissionDecision(host, config)` (observable) or `getPermissionDecision(host, config)` (once). The promise doesn't settle while the decision is undetermined or after the host is destroyed.
- Entity-detail workspaces: `UmbEntityDetailWorkspacePermissionBridgeController` maps the create and update verbs to `readOnlyGuard` and `forbidden`.

## Rules

- When a verb guards a server operation, the server must enforce it too: a client-side deny only hides UI.
- Don't write a new condition for permission verbs, and don't use conditions deprecated in favour of `Umb.Condition.Permission`.
- A source allows only the verbs it owns; to restrict another owner's verbs, it pushes denies. Into another owner's type it pushes only denies of that type's verbs: any other verb it mentions there brings that type's evaluator in, which then denies the verb wherever it doesn't grant it. Never pick verbs by prefix: a verb belongs to the entity type an `entityUserPermission` registers it for, whatever its name starts with.
- Never push a broad `'global'` allow to make a check pass: it grants the verb wherever no evaluator gives a result.
