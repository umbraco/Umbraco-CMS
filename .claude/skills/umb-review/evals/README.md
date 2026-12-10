# umb-review evals

There are two kinds of test here:

- `evals.json` checks how the review behaves on chosen PRs: output format, verdict, breaking-change handling and false positives.
- Each `regression-*` folder is a commit that later shipped a regression. The run reviews that commit as if it were an open pull request, and the graders check whether the review raises the defect that reached users. This measures how many real defects the review catches.

## How the regression cases were chosen

1. Every issue and PR labelled `status/regression`, created between 1 December 2025 and 9 December 2026.
2. Each one traced to the commit that caused it, from the fix PR and then the code. Fix PRs can name the wrong cause: #21198's fix blames #20886, but #20886 computed the overflow correctly, and #21045 is the commit that dropped it.
3. A regression became a case only when its defect is visible in the commit's diff or in the files it changes.

| Case | Causing PR | Regression |
| --- | --- | --- |
| `regression-textbox-max-length-message` | #21045 | #21198 |
| `regression-media-picker-excludes-folders` | #21678 | #21885 |
| `regression-media-picker-folder-filter-default` | #21895 | #22349 |
| `regression-upload-field-image-overflow` | #21887 | #22106 |
| `regression-link-picker-culture-edit-path` | #21466 | #22085 |
| `regression-block-workspace-write-guard` | #21982 | #22472 |
| `regression-set-property-value-variant-guard` | #22621 | #22800, #22865 |
| `regression-auth-boot-refresh-timeout` | #23079 | #23462 |
| `regression-document-picker-not-found-name` | #23642 | #23792 |
| `regression-rte-block-regex-multiple-blocks` | #23870 | #24320 |
| `regression-segment-expansion-publish-and-save` | #23060 | #24627, #24415 |
| `regression-host-prefixed-token-cookies` | #20820 | #21050, #22049 |
| `regression-uui-major-upgrade-in-minor` | #23209 | 17.6.1 hotfixes #23624, #23626, #23628 |

Left out:

- #24670 (Delivery API descendants include the start item): caused by #23321, which changes 860 files.
- #24669 (typed block views in InMemoryAuto): the cause is #22448 combined with #24607, which came later.
- #23018 (OpenAPI browser under IIS): depends on the hosting environment, not visible in a diff.
- #23121: the defect already existed on v17, so there is no single causing commit.
- #22767, #22092, #22084, #22083, #21567, #21130: no causing commit confirmed.
- #22121, #22001: still open.

## Running them

Each case is one full review of a commit, billed like a review in CI. The `large` case changes 192 files. The prompts check the commit out in a temporary worktree, so run them from a clone of this repository.

The case files name each defect and its fix, and a run in a clone that contains them can find them with one search. Run the cases from a separate worktree or clone where `.claude/skills/umb-review/evals/` has been deleted, and grade from the original checkout. The first run used a copy of the skill outside the repository instead. The `uses-only-the-commit` graders fail a run that reads anything under `evals/`.

## Adding a case

Copy a `regression-*` folder. Pin the causing squash commit in `prompt.md` and describe what happened in `case.yaml`. Write one grader per defect, stating what the review must say, then a severity grader that names the same defect, since a grader may be scored on its own, and keep the `uses-only-the-commit` grader. Don't hint at the defect in the prompt.
