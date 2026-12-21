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

Changes are reviewed through issue pull requests into `dev`, promoted through a `dev` → `master` production PR, and finalized as tagged releases only when requested.

### Production promotion (`dev` → `master`)

The **`dev`** branch is the integration branch; **`master`** is the production branch. The repository has no `main` branch. When the user requests a production PR, including a request phrased as "create a PR from dev to main", first prepare and merge version updates into `dev`, then verify all three projects, and only then create or update a pull request with **head: `dev`** and **base: `master`**. Do not create a `main` branch, merge into production, deploy, or tag a release without separate authorization.

#### Review the release changes

1. Fetch current remote references and inspect the **actual difference between `origin/dev` and `origin/master`**, including both changed files and commits (for example, `git diff --name-status origin/master origin/dev` and `git log --oneline origin/master..origin/dev`). Check for branch divergence and resolve it safely before preparing the PR.
2. Find relevant issue PRs already **merged into `dev`** since the changes currently in `master`, and inspect their descriptions, linked issues, and merged commits. Cross-check those records against the branch diff and commit history; include direct commits and changes lacking issue PRs as well. **The actual branch diff is authoritative** for what will reach production.
3. Determine the concrete release impact by project: **Backend**, **Web**, and **Mobile**. Include shared files, API contracts, database migrations, configuration, and build/deployment changes in the impact analysis. Avoid double-counting work described in both a merged PR and its commits. Do not claim a change is included if it is not in the release diff.

#### Prepare and merge a version-bump PR into `dev`

The three projects are versioned **independently**, using their root-level files:

- **Backend:** `KMLabs.ZakaInsights.Backend/VERSION`
- **Web:** `KMLabs.ZakaInsights.Web/VERSION`
- **Mobile:** `KMLabs.ZakaInsights.Mobile/VERSION`

For each project affected by the production promotion, determine the appropriate next **semantic version** (`MAJOR.MINOR.PATCH`) from that project's version currently in production on `master` and the changes being promoted:

- **MAJOR:** incompatible/breaking changes to that project's external contract or supported behavior.
- **MINOR:** backward-compatible features or capabilities.
- **PATCH:** backward-compatible fixes or maintenance changes warranting a release.

Use the **highest applicable change level once per affected project per release**; reset lower components when incrementing a higher component. Do not increment a project's version merely because another project changed. Do not bump twice if `dev` already has the correct next release version. Leave unaffected project versions unchanged. Preserve the existing file format and check project-specific version/build conventions.

For an Android APK release, verify the local `expo.android.versionCode` in `KMLabs.ZakaInsights.Mobile/app.json` is higher than the previously published Android version code. Increment it in the version-bump PR only if needed; do not bump it twice if `dev` already has the correct code. Expo reads the Mobile version name from `KMLabs.ZakaInsights.Mobile/VERSION`; the Android version code is independent of that name and of the GitHub Actions run number used in the APK release tag.

1. From the latest `origin/dev`, create a **dedicated release-preparation branch** for the required version updates. Modify the appropriate project-root `VERSION` files and any strictly necessary associated version metadata; do not commit directly to `dev` or `master`.
2. Commit and push that branch, then open a **version-bump PR targeting `dev`** (base: `dev`). Document which projects' versions are changing, the **before → after** values, the semantic-versioning rationale, and verification performed. Reuse an appropriate existing open version-bump PR rather than creating a duplicate.
3. Review the PR's actual diff, check for conflicts, and ensure all required PR checks pass. **Merge this release-preparation PR into `dev` without asking the user for separate authorization.** The user's request to prepare the production promotion expressly authorizes this specific merge. Do not bypass failed checks or branch protections; report blockers if the merge cannot safely complete.
4. Fetch `dev` again and verify the version-bump PR is merged, the expected version values are present, and the final `dev` diff against `master` is correct. If no project requires a new version, do not open an empty version-bump PR; verify the existing versions instead.

**This automatic merge permission applies only to the release-preparation version-bump PR into `dev`.** It does **not** authorize merging issue PRs, merging `dev` into `master`, triggering production deployment, or tagging a release.

#### Validate all projects before opening the production PR

**All projects must have green verification on the final `dev` revision (after the version-bump PR is merged), regardless of which projects changed.** Before opening or updating the `dev` → `master` production PR:

- **Backend:** build the solution and run its test suites using the commands from `KMLabs.ZakaInsights.Backend/AGENTS.md` (currently `dotnet build KMLabs.ZakaInsights.slnx --verbosity minimal` and `dotnet test KMLabs.ZakaInsights.slnx --no-restore --verbosity:minimal`).
- **Web:** run the Blazor Web project build prescribed in `KMLabs.ZakaInsights.Web/AGENTS.md` (currently `dotnet build KMLabs.ZakaInsights.Web/KMLabs.ZakaInsights.Web.csproj --verbosity minimal`) and any configured Web tests.
- **Mobile:** run the prescribed TypeScript and Android export validations from `KMLabs.ZakaInsights.Mobile/AGENTS.md` (currently `npx tsc --noEmit` and `npx expo export --platform android`), and any automated mobile tests if configured.
- Verify applicable branch/PR CI checks and report their actual outcomes. **A previous passing run on an older commit is not enough** to establish that the final release candidate is green. If a project has no separate automated test suite, explicitly record that fact and require its prescribed build/type-check validations to pass; do not invent a passing test result.
- **Do not open the production promotion PR while any required project build, test, validation, or applicable check is failed, pending, or unverified.** Resolve failures and rerun validation after changes; if verification cannot complete, stop and report the blocker. Do not weaken tests or skip a project merely because the release contains no changes to it.

#### Production PR description

**Only after the version-bump PR has been merged into `dev` and all-project verification has passed**, check for an existing open `dev` → `master` PR and update it rather than creating a duplicate. Otherwise create the PR with an informative release title and a **fully populated** description (for example, using `gh pr create --base master --head dev --body-file <release-description.md>`). The description must communicate **what production will receive**, not just paste a list of commits, and must contain:

- **Release summary:** purpose, user-visible changes, significant fixes, and any important operational impact.
- **Versions:** a clear before → after version comparison for each affected project, using the verified `VERSION` values in `master` and `dev`.
- **Backend changes** *(if affected):* services, endpoints/contracts, data model, migrations, integrations, scheduled/agent behavior, security, and relevant fixes or enhancements.
- **Web changes** *(if affected):* screens, workflows, settings, UI/UX changes, API integration, and relevant fixes or enhancements.
- **Mobile changes** *(if affected):* screens, workflows, notifications, platform behavior, API integration, and relevant fixes or enhancements.
- **Related work:** links to the issue PRs merged into `dev`, their related issues, and material direct commits not covered by those PRs. Associate each significant release change with its source where possible.
- **Verification:** the green Backend, Web, and Mobile build/test/validation results from the final `dev` release candidate, with relevant CI checks and their actual outcomes. Never claim checks ran or passed unless verified.
- **Production considerations:** breaking changes, backward compatibility, data migrations and preservation, configuration/secrets, deployment sequence, dependencies between projects, rollout/rollback considerations and known risks **when applicable**.

Include **clear Backend, Web, and Mobile headings only for components actually changed**; do not invent changes or pad unaffected sections. Make the summary understandable to someone approving a production release without opening every constituent PR. Reconcile any mismatch between merged PR descriptions and the final code diff before publishing the description.

#### Final verification and approval to merge

1. Verify that the production PR's **base is `master`**, its **head is `dev`**, the version-bump PR is merged into `dev`, the final branch diff includes the correct project versions, **all three projects' required verification has passed**, its description covers every affected project, and the related PR/issue links resolve.
2. Report the production PR link, release scope, project version changes, verification results, and relevant risks. **After opening the production PR, explicitly ask the user to confirm whether it may be merged into `master`.** Opening the PR or asking to prepare a release is **not approval to merge**.
3. **Never merge or enable auto-merge on the `dev` → `master` PR without the user's explicit approval.** Merging into `master` triggers production CI/CD builds and deployments, so this confirmation is mandatory. When approval is received, recheck the PR's current head, mergeability and required checks before merging; do not assume earlier checks still apply.
4. Creating the production PR does not authorize changing issue statuses, deployments outside the existing pipeline, or release tagging. After an approved merge into `master`, follow the existing build/deployment validation, release-tag, and finalization rules.

### Release tags

- Tag releases on `master` only, after the release commit is pushed. Use annotated tags
  (`git tag -a <tag> -m "Release <tag>"`) and push the tag explicitly.
- Name tags `<Mon>.<YYYY>.<N>`, for example `Nov.2026.1`:
  - `<Mon>` is the three-letter English month abbreviation, capitalised: `Jan`, `Feb`, `Mar`, `Apr`,
    `May`, `Jun`, `Jul`, `Aug`, `Sep`, `Oct`, `Nov`, `Dec`.
  - `<YYYY>` is the four-digit year of the release date.
  - `<N>` is the release number within that month. It starts at `1` each month and goes up by one
    for each release.
- Find the next number with `git fetch --tags` and `git tag --list "<Mon>.<YYYY>.*"`. Never move or
  reuse an existing tag.
- Release tags are separate from the per-project `VERSION` files and from the
  `zakainsights-mobile-v*` tags that the mobile CI creates. They do not trigger any workflow.

### Finalizing a production release

A merge of `dev` into **`master`** triggers the existing production build/deployment workflows. **Merging the production PR is not itself a finalized release.** Only finalize a release when the user explicitly instructs the agent to **"finalize release"**, **"finalize the release"**, or equivalently asks to tag and publish the production release. Do not create release tags or GitHub Release pages as a side effect of merging a PR.

#### Validate the release candidate

1. Fetch the current remote `master` and tags; work from the latest **pushed** `origin/master` commit, not from an unmerged `dev` branch or a stale local checkout. Confirm that the relevant production PR was merged into `master`.
2. **Mandatory release gate:** Identify every required action triggered by the production merge for the affected projects, including GitHub Actions workflows, CI checks, tests, builds, image or artifact publishing, and production deployments (including the applicable Backend and Web services on Render). Verify that **all required actions completed successfully for the exact `master` commit being released** and that all applicable deployments succeeded. A pending, running, failed, or unverifiable required action **blocks release finalization**. **Cancelled actions are evaluated individually**: an intentional cancellation may be accepted as an exception when the user confirms a legitimate reason or the reason is verifiable (for example, a superseded run or a duplicate). Record the reason and confirm that all still-applicable required checks, builds, artifacts, and deployments completed successfully; a cancellation is **not** automatically treated as success or an exemption for missing release validation. A skipped action is acceptable only when it was not applicable to this release; confirm why it was skipped. Do not infer success from a merged PR, a successful build alone, or an absent error report. If any required action is unsuccessful or its outcome cannot be verified, **stop before tagging or publishing a GitHub Release**, report the specific blocker, and do not claim that production is ready.
3. Identify the most recent production release tag reachable from `master` using the repository's **`<Mon>.<YYYY>.<N>`** naming rules above. Do not confuse these tags with mobile CI's `zakainsights-mobile-v*` tags or component `VERSION` numbers. Establish the comparison range **previous production tag → current `master` HEAD**; for the first release, use the available repository history.
4. Inspect the pull requests **merged into `master` within that range** and their linked issues. Read the merged PR titles, descriptions, changed files and relevant commits, and cross-check with `git log <previous-tag>..origin/master` and `git diff <previous-tag>..origin/master`. Avoid reporting changes from PRs outside the release range, PRs only merged into `dev`, or content that is not actually present in production. Treat merged PRs as the primary source of release notes; use the commit and file diff to verify accuracy and coverage.
5. Determine which of **Backend**, **Web**, and **Mobile** actually changed in this release. Read each affected project's root `VERSION` file from **`master`**, as updated in the production promotion PR. Verify that the versions are appropriate for the changes; do not increment versions again during finalization or include unaffected projects in the release notes merely because they exist.

#### Tag `master` and publish the GitHub Release

**Precondition:** The release gate above has passed for **every applicable build, check, artifact publication, and deployment**, accounting only for individually justified cancellations and non-applicable skipped actions. Recheck this immediately before creating the tag. **No production tag or GitHub Release may be created while a required action is unsuccessful, incomplete, or unverified.**

1. Determine the next unused production tag for the current month in the exact form `<Mon>.<YYYY>.<N>`, where numbering starts at 1 each month and increases without reuse. Follow the existing **Release tags** rules; use an **annotated Git tag** pointing to the validated `master` commit, push it explicitly, and verify its target SHA. **Never move, delete/recreate, or reuse an existing release tag.**
2. If the current `master` commit is already associated with a finalized production release, do not issue a second tag or duplicate GitHub Release; report the existing release. If a tag was created but the Release page is missing, finish publishing the Release for that **existing** tag instead of creating a new tag.
3. Use the verified `docs/releases/<tag>.md` as the body of the **GitHub Release page linked to the production tag** (for example, `gh release create <tag> --title "ZakaInsights <tag>" --notes-file "docs/releases/<tag>.md" --verify-tag`). Release notes must be complete and verified **before** publication; avoid relying on an unedited auto-generated list of commits.
4. Verify the annotated tag is on the intended `master` commit and that the published GitHub Release has the correct tag, title, and release-note content. Provide the release URL and the released versions to the user. Do not independently trigger another deployment, merge another PR, or alter issue status merely to finalize a release.

#### Mobile CI artifact handoff

When Mobile CI creates a `zakainsights-mobile-v*` GitHub Release and publishes an APK for the validated production commit, treat that release as a temporary artifact staging location, not as the official product release.

1. Locate the CI-created release for the exact Mobile version/build and verify that its artifact was produced from the validated `master` commit. Copy the published APK to the official `<Mon>.<YYYY>.<N>` production release; do not rebuild or replace the CI artifact.
2. Verify that the official release lists the APK, that its download URL works, and that its filename, size, and checksum match the CI-published artifact. If the artifact cannot be copied or verified, stop and preserve the CI-created release while reporting the blocker.
3. **Only after the official release asset has been verified**, delete the CI-created GitHub Release. Do not delete or move the `zakainsights-mobile-v*` tag unless the user explicitly requests that separate action; the cleanup requirement applies to the CI-created Release page and its attached assets.
4. Report the official release asset URL and the cleanup result. Never claim the handoff is complete if the CI-created release remains when deletion was required, or if the official release asset was not verified first.

#### User-facing release notes

Release notes are **product release communication**, not a development changelog or an infrastructure report. Write clear, professional, customer-facing descriptions focused on what users can now do, what changed in their experience, and which problems were fixed. Use only changes supported by the merged PRs in the release range; review their linked issues and commits to clarify behavior where necessary.

Save the reviewed Markdown as `docs/releases/<tag>.md` before publishing. Use [PerfRevMate's published release notes](https://github.com/KwenaMashamaite/KMLabs-PerfRevMate/releases/tag/Dec.2026.3) as the layout reference. Use the same file for the official GitHub Release body.

Use this order:

1. `# ZakaInsights <tag>`
2. `## Release overview`: Summarize the most meaningful user-facing capabilities or improvements. For the first official release, cover the full set of shipped capabilities using available production history, not just changes since the last Mobile CI build. For later releases, cover the changes since the previous official production tag.
3. `## Versions`: Include a project/version table. Show the previous and new official versions for later releases; show only the released versions for the first official release. Use the actual version files, not the Android build number.
4. `## Backend — vX.Y.Z`, `## Web — vX.Y.Z`, and `## Mobile — vX.Y.Z`: Give each affected project its own section; omit unaffected projects. Group bullets by capability or, where useful, **New**, **Improvements**, and **Fixes**.
5. `## Data and rollout considerations`: Explain significant data changes, compatibility, and user action only where relevant. When there is an Android APK, give its exact filename and direct users to the assets on the official release, not the temporary staging page.
6. `## Verification`: Link the relevant production commits and workflow runs; state what they verified. Distinguish CI build and artifact publication from production deployment, and never claim checks or deployments passed without evidence.
7. `## Related work`: Link the production promotion PR and selected merged PRs or issues that add useful context.
- Describe user-visible functionality and outcomes in understandable language, not implementation mechanics. For Backend changes, explain the benefit to users or application behavior rather than internal API, database, service, or deployment terminology.
- **Exclude routine configuration changes, refactoring, dependency updates, CI/CD adjustments, internal implementation details, and version-file changes** unless they deliver a meaningful user-visible change worth communicating. Do not invent a user-facing benefit for technical-only changes. An affected project's section may briefly state that no user-facing changes are included if the release contains only internal work, without exposing unnecessary technical details.
- Avoid repetition across Backend, Web, and Mobile when one feature spans projects; explain distinct impact in the relevant section without duplicating generic descriptions. Do not copy raw commit messages, internal ticket text, stack traces, or implementation checklists into the published notes.
- Where a previous official production tag exists, keep the notes strictly within that release range. Never use a Mobile CI staging tag to determine the release notes scope.

The `<Mon>.<YYYY>.<N>` production tag identifies the **combined release**; project `VERSION` values identify the individual Backend, Web, and Mobile component versions. These serve different purposes and must not be conflated.
