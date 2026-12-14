---
name: umb-edit-agent-docs
description: Rules for adding to, moving or rewriting the repository's agent knowledge — any CLAUDE.md, a docs/ topic file beside one, or a skill under .claude/skills/. Use whenever you create, edit, split or move content in these files, decide where a new rule or convention should be written down, or add a new skill — even for a one-line change.
---

# Edit Agent Docs

Agent knowledge in this repository is a graph: the [root CLAUDE.md](../../../CLAUDE.md) routes to topic docs and project guides, each project `CLAUDE.md` routes to the `docs/` folder and skills beside it, and each of those links back up. The goal is that an agent holds only the knowledge its current task needs. Every change should make that more true, not less.

## Decide where the fact lives

1. **Search first.** Look for where the fact already lives and link to it. A one-line summary beside the link is fine; a second copy of the rule is not — one home per fact.
2. **Home it by when it's needed.** A doc is reached by links from many tasks, so anything in it is paid for by all of them.
   - Needed only to carry out one task — naming rules, field lists, steps: put it in that task's skill. The relevant doc names the skill in one line.
   - Needed to understand the system or judge a change without running the skill — how something works, contracts, policy: put it in a doc, and the skill links to it.
   - Needed for every change in one folder: that folder's `CLAUDE.md`. Needed for every change in the repository: the root `CLAUDE.md`. Nothing else goes in a `CLAUDE.md`.
3. **Write only what this repository adds.** Before writing a line, ask whether an agent would get it right without it. General language, framework and tooling knowledge, and widely known practice (SOLID, async/await, how to write a test) fail that test. What earns a line is this repository's own conventions and contracts, where it deliberately departs from common practice or picks one of several common options, and pitfalls an agent would otherwise fall into. State the choice, not the textbook behind it.
4. **Delete rather than keep.** Remove content that is stale, duplicated, or only records history (which PR or incident produced it) — that lives in git.

## Scope skills

- **Create a skill only for a recurring task with its own steps or rules.** Each skill adds an always-loaded description, so one-off knowledge, or a rule that fits in a router row, is not a skill. Prefer extending an existing skill over adding a near-duplicate.
- **Write the description as a trigger.** Say what the task is and when to use it — including phrasings a user might use — not what the skill contains. Keep it to a few sentences.
- **Keep the body to what every run needs.** Move variant-specific detail into `references/` and say in the body when to read each file — the `general-create-repository` skill sends the agent to one reference file per repository type.
- **Keep forced reads minimal.** A "Read before proceeding" list loads every doc on it, every run. List only what the task cannot be done without, and link to the heading, not the whole doc.

## Scope docs

- **One topic per doc.** If different tasks need different halves of a doc, split it so a link loads only the relevant half.
- **Name the skill instead of restating it.** Where a doc touches a task a skill covers, one line naming the skill is enough.

## Scope routers

- **Keep each `CLAUDE.md` short.** It holds what the folder is, the rules every change there needs, and a table of what to read or which skill to use before acting. Detail goes in a `docs/` file beside it.
- **Make each link say when to follow it.** A router row names the action that needs the target ("Before you change a public API → …"), so agents open docs only when the task calls for it. When the essential rule fits in one line, put it in the row — the agent may not need to open the doc at all.

## Write the change

- **Link, don't describe a path.** Use relative Markdown links with heading anchors (`[Scoping](docs/patterns.md#scoping)`), not bare paths or section numbers.
- **Name skills by their exact `name`**, in backticks followed by the word "skill" — the link check resolves that form.
- **Make new files reachable.** A new doc or skill needs a link (or skill reference) from a router that is itself reachable from the root `CLAUDE.md`. A new doc gets the back-links header the other docs in its folder use.

## Check before you push

```bash
node build/check-markdown-links.mjs --fail-on-unreachable
```

It reports broken links and anchors, missing paths, unknown skill names, unclosed code fences, section-number references, and files no link reaches from the root `CLAUDE.md`. It also runs in CI.
