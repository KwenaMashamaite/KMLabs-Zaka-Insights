# Repository Instructions

## Scope and instruction hierarchy

These rules apply throughout the ZakaInsights monorepo. Read the relevant workspace instructions before making changes:

- [.NET Backend](KMLabs.ZakaInsights.Backend/AGENTS.md)
- [Blazor Server Web](KMLabs.ZakaInsights.Web/AGENTS.md)
- [Expo Mobile](KMLabs.ZakaInsights.Mobile/AGENTS.md)

For a cross-workspace change, read every affected workspace's instructions and verify the caller as well as the changed contract.

## Git and task workflow

### Git working tree and commit isolation

- **Commit only changes made by the agent for the current task.** Before editing, inspect `git status --short` and the relevant diffs to identify all pre-existing staged, unstaged, and untracked changes. Treat those changes as belonging to someone else unless the user explicitly says otherwise.
- **Preserve every pre-existing change exactly as found.** Do not modify, format, stage, unstage, discard, restore, stash, reset, clean, or otherwise interfere with pre-existing work, even if it is unrelated to the task or prevents a clean checkout. Never include it in the agent's commits.
- Stage only the agent's own files or hunks explicitly (for example, `git add <path>` or `git add -p` when a file contains mixed changes). Never use broad staging commands such as `git add .` or `git add -A` in a working tree containing other changes, and do not use `git commit -a`.
- Before every commit, inspect `git diff --cached` and `git status --short` to verify the staged diff contains **only** the agent's changes. If its changes cannot be isolated without touching pre-existing work, stop and report the blocker rather than altering or committing someone else's changes.

### Isolated implementation worktrees

- Use a dedicated Git worktree or equivalently isolated checkout per implementation task. Before editing, installing, building or testing, inspect `git worktree list --porcelain`, verify the task branch is not owned by another worker, and check the worktree, branch and status.
- Fetch current remote refs and branch from the freshly verified `origin/dev` commit unless the user specified another base. Inspect and preserve all pre-existing work. Do not switch, reset, stash, clean or fast-forward the user's primary checkout as a shortcut. With connector-only access, verify the current remote SHA; only issue administration or documentation-only changes may use the API without a local worktree.
- Do not implement or commit directly on `dev` or `master`. Do not modify shared Git configuration, rewrite history, delete unrelated branches or bypass branch protection. Follow the user's authorization for merging and release work.

### Task completion and resource cleanup

- **Clean up resources created by the agent when the task is finished**, including on failure or when work is blocked. Remove agent-owned temporary directories/files, scratch scripts, disposable build/test outputs, and transient worktrees or containers created solely for the task when they are no longer needed.
- Stop agent-started background processes, development servers, watchers, test runners, and other disposable sessions. Release agent-owned ports, locks, and other temporary resources where safe.
- **Do not touch anything that existed before the task or is owned by the user or another process.** Before deleting or stopping anything, verify that the agent created it and that it is no longer required. Never use indiscriminate cleanup commands such as `git clean -fdx`, broad directory deletion, or termination of unrelated processes.
- Preserve committed work, requested deliverables, logs or diagnostics needed to report failures, and any resources that must remain running for the user's requested result. Do not remove shared caches, dependencies, persistent volumes, databases, or user data merely to free space.
- At completion, verify that disposable agent-owned resources have been released. If cleanup cannot be completed safely, report the exact remaining resource and reason rather than risking unrelated work.

## Shared engineering and verification

- Follow established conventions in the affected workspace. Protect user data and permissions, preserve financial correctness and existing behavior, and avoid unrelated refactors.
- Use user secrets, ignored local configuration or the deployment provider's secret store. Do not commit credentials, personal financial records, production connection strings or environment overrides containing secrets.
- For cross-workspace changes, verify compatibility at the boundary and exercise each affected consumer. Check meaningful failure paths as well as success. Use non-sensitive test data and never point tests at production.
- Run `git diff --check`, inspect the exact staged diff, and run the relevant checks defined in each workspace guide. Report what passed, failed or was skipped. Do not claim verification based on a build alone or weaken checks just to get a pass.

## Issues, verification and review

### Creating and tracking work

- Use GitHub issues in `KwenaMashamaite/KMLabs-Zaka-Insights`. Check open and closed work for duplicates. Split independently implementable capabilities, features and subfeatures into separate work items; use a tracker or native parent/sub-issue links where useful.
- Use the repository issue template where present. Each issue must state **Type**, **Priority**, **Functionality / Capability**, **Sub-area**, **Details** (current behavior, intended behavior, scope and dependencies) and testable **Acceptance criteria**. Include exact relevant code paths and observed error text when available. Use one priority: Critical, High, Medium or Low. Keep the body, corresponding label and project Priority field aligned when available; a priority change does not change Status.
- Re-read the created issue and provide its number and URL. Inspect visuals provided with the request, distinguish observations from inferences and place accessible images at the end under **Visual references**. Preserve aspect ratios, provide alt text and use consistent display sizing. Do not invent a link or claim attachment if unavailable. Keep issue-only screenshots out of source directories and omit customer data, secrets or sensitive identifiers.
- Verify the actual ZakaInsights GitHub Project and permissions before changing any board item. New issues start in **Backlog**; board statuses are **Backlog**, **Todo**, **In Progress**, **In Review** and **Done**. Use the actual Status field, not labels or issue open/closed state. Re-read board changes and never assume automation ran. If access or a correctly configured board is missing, report which action could not be verified; do not use another product's board.
- Keep platform QA independent when requested. For each independently testable workflow, link the corresponding development issue and record concrete setup, expected behavior, results and defects. Distinguish not started, in progress, satisfactory and not applicable; no successful build or closed issue substitutes for actual QA. Link confirmed defects back to affected QA items and do not mark unverified platform results as passed.

### Issue freshness and implementation

- Before changing code or board Status, re-read the issue, comments, dependencies, criteria and reference images. Verify current `dev` code, contracts, tests, recent merges and relevant PRs. Check whether the work is still required, partially implemented, already satisfied, superseded or blocked.
- If verified behavior materially disagrees with the issue, surface the specific discrepancy before implementing. After the user decides, update the same issue, preserve still-relevant content, and read it back before proceeding. Do not reimplement completed work or silently change product requirements.
- An explicit implementation request authorizes moving a verified, current item to **In Progress** before implementation. Do not start just because an issue is in Todo. Report any unverified transition and preserve all unrelated fields.

### Ready-for-review pull request and handoff

- Once implementation and applicable verification are complete, push the isolated task branch and open or reuse a **non-draft, Ready for review PR into `dev`** (unless the user specifies another target). Do this for issue and non-issue tasks without waiting for a separate PR request; documentation-only changes still use a review branch. Do not open an empty placeholder, use a draft as completion or create a duplicate.
- Include the linked issue (use `Refs #<number>`, not a closing keyword unless authorized), change summary and rationale, scope, actual verification results, relevant screenshots, and compatibility, migration, configuration or rollout notes as needed.
- Verify actual PR URL, source, target, open/non-draft status and meaningful diff. On an issue-linked task, update the existing issue to tick only implemented and verified acceptance criteria. Retain unchanged wording/reference images, read the saved issue back and list any gaps.
- As soon as the ready PR and its verified criteria are in place, move its linked Project item to **In Review** and re-read the actual Status. Do the same on an explicit move-to-review request. If the PR, verification or transition is blocked, report the real state and outstanding action. Do not move to Done, merge, close or advance unrelated items without the user's instruction.

## Production delivery

- Prepare and promote production work only when requested. Verify branches against this repository and deployment configuration. ZakaInsights uses `dev` for integration; the documented production Git branch is `master`. Compare the actual latest remote branches and inspect changed files and commits as well as merged PRs; do not infer current production contents from issue or PR status.
- Determine affected Backend/Web/Mobile components, dependencies, data/migrations and release risk. Use the repository's verified version sources and existing tag/workflow conventions. Where versioning is independent, bump only affected components once for the actual change; do not invent version files, tags, or an unrelated release process. Prepare necessary version changes via a PR into `dev`, and verify required checks before any production promotion.
- Report exactly what was merged, included in a tagged build, published or deployed, and what was tested. Verify the release tag commit, checks, published artifacts where relevant, and actual deployment independently. Release notes should describe verified customer-visible changes and relevant component versions. Do not merge production, tag, publish or deploy without authorization for that action.
