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

- Use `git diff --check` and inspect the exact staged diff before committing. Finish the workspace's build/test and affected user-flow checks. Document actual results and explain any relevant checks not run.
- Use user secrets, ignored local configuration or the deployment provider's secret store. Do not commit credentials, personal financial records, production connection strings or environment overrides containing secrets.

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
- Report exactly what was merged, included in a tagged build, published or deployed, and what was tested. Verify release tag commit, checks, matching mobile artifacts where relevant, and real deployment independently. Release notes should describe verified customer-visible changes and relevant component versions. Do not merge production, tag, publish or deploy without authorization for that action.

## Shared frontend standards

- Build on existing components and tokens: preserve brand, assets, typography hierarchy, semantics and accessibility. Adopt shared interaction/layout patterns without importing another application's colours, terminology, or business logic. Reuse a component rather than copying it when a second feature needs it. Verify relevant themes, viewport sizes and keyboard/assistive-technology behavior.
- UI copy is for the person using the application, not the implementer. Do not reproduce ticket text, technical constraints, exception messages, hidden architecture or agent instructions. Preserve necessary consent, consequences and guidance; error feedback should be accurate and actionable.
- Preserve financial calculations, labels, precision, dates, currency, authorizations and existing workflows while restyling. Do not fabricate finance data or implement placeholder capabilities as a side effect of redesign work.

## Naming and project structure

These instructions describe the conventions already used in the ZakaInsights codebase. Follow the existing pattern in the area being changed before introducing a new name, suffix, prefix or folder.

### Projects and namespaces

- Keep namespaces aligned with the project and folder path, for example `KMLabs.ZakaInsights.Application.Services`, `KMLabs.ZakaInsights.DataAccess.Budgets.Entities` and `KMLabs.ZakaInsights.DTOs.Financial`.
- Keep feature code grouped by business area. Existing areas include `Auth`, `Budgets`, `Categorization`, `Documents`, `Financial`, `Salary`, `Savings`, `Settings`, provider banking areas and statement importer areas.
- Do not create generic dumping folders for new code. Place new classes under the matching feature folder and architectural role, such as `Services`, `Interfaces`, `Options`, `Jobs`, `Models`, `Entities`, `Configurations`, `Context`, `Migrations`, `Mapping` or `Controllers`.
- Cross-module event contracts and their messaging abstractions live in `KMLabs.ZakaInsights.Contracts`. Keep the project dependency-free and place integration events directly under its `Events` folder; implementations and business logic remain in their owning projects.

### DTOs and request models

- DTOs live in `KMLabs.ZakaInsights.DTOs` and are grouped by feature folder.
- Do not add a `Dto` suffix unless the surrounding feature already uses it. Existing DTOs are named for the thing they represent, such as `Budget`, `BudgetItem`, `TransactionCategory`, `PaySlip`, `FinancialSettings` and `GeneratedDocumentInfo`.
- Application-owned domain DTOs use the `ZIn` prefix to distinguish them from provider and third-party contracts, such as `ZInTransaction`, `ZInAccount`, `ZInStatementHistory`, `ZInCreditCard` and `ZInCreditCardOverview`.
- Provider-specific banking DTOs include the provider name, such as `CapitecBankTransaction`, `CapitecBankTransactionFilter`, `DiscoveryBankTransaction` and `DiscoveryBankTransactionSort`.
- Command-style DTOs use `Create...Request`, `Update...Request`, `Save...Request`, `Verify...Request`, `Reset...Request` or `...Response` according to the existing action and feature.
- Options/result-style DTOs use names such as `...Options`, `...Result`, `...Info`, `...State`, `...Filter`, `...Sort` and `...SortBy` when that is the established shape in the feature.

### Application services

- Service contracts live in `KMLabs.ZakaInsights.Application.Interfaces` and are named with an `I` prefix, such as `IBudgetService`, `IDocumentService`, `ISalaryService` and `ITransactionCategorizationService`.
- Service implementations live in `KMLabs.ZakaInsights.Application.Services` and use the same name without the `I` prefix, such as `BudgetService`, `DocumentService`, `SalaryService` and `TransactionCategorizationService`.
- Notification-specific application services use explicit names such as `AuthNotificationService`, `BudgetPeriodNotificationService` and `BudgetDocumentEmailSender`. Keep notification orchestration behind a dedicated service instead of mixing email composition directly into unrelated business services.
- Scheduled work lives under `KMLabs.ZakaInsights.Application.Jobs` and uses the `...Job` suffix, such as `BudgetCreationJob`, `BudgetDocumentDeliveryJob` and `PaySlipUploadReminderJob`.
- Application options use the `...Options` suffix and live in the appropriate `Options` folder. Default value helper models use `...Defaults` only where that pattern already exists.

### Data access

- Data access is grouped by bounded area under `KMLabs.ZakaInsights.DataAccess`, such as `Auth`, `Budgets`, `Categorization`, `Documents`, `Salary`, `Savings` and provider-specific folders under `Banks`.
- Entity classes live in `Entities`, EF configurations live in `Configurations`, DbContexts live in `Context`, migrations live in `Migrations` and enums live in `Enums`.
- EF configuration classes use the entity name plus `Configuration`, for example `BudgetConfiguration`, `PaySlipConfiguration` and `DiscoveryTransactionConfiguration`.
- DbContext classes use the area or provider name plus `DbContext`, for example `BudgetsDbContext`, `CategorizationDbContext`, `CapitecBankDbContext` and `DiscoveryBankDbContext`.
- Provider-specific banking data models stay inside their provider folder. Do not move Capitec-specific or Discovery-specific entity names into shared folders unless the concept is genuinely provider-neutral.

### API and web code

- API controllers live in `KMLabs.ZakaInsights.Api.Controllers` and use the `Controller` suffix, such as `BudgetsController`, `DocumentsController`, `FinancialDataController`, `SalaryController` and `TransactionCategoriesController`.
- Controller names should match the resource or business capability being managed, not an implementation detail.
- API registration helpers live under `Extensions`. Extension classes follow the target type naming pattern already used in the repo, such as `ServiceCollectionExtensions` and `...ServiceCollectionExtensions`.
- Blazor feature pages live under `KMLabs.ZakaInsights.Web.Features.<Feature>\Pages` with matching `.razor`, `.razor.cs` and `.razor.css` files where code-behind or scoped styling is needed.
- Shared UI components belong under `KMLabs.ZakaInsights.Web.Shared` or the relevant feature `Components` folder when they are feature-specific.

### Mapping

- Mapping code lives under `KMLabs.ZakaInsights.Application.Mapping`.
- AutoMapper profiles use the feature name plus `MappingProfile`, such as `BudgetMappingProfile`, `CategorizationMappingProfile`, `FinancialMappingProfile`, `SalaryMappingProfile` and `SavingsMappingProfile`.
- Use mapping profiles for entity-to-DTO projection and conversion. Do not reintroduce ad hoc `ToDto` or `ToDTO` methods.
- Use AutoMapper for all cross-model mapping, including entity-to-contract, calculated-model-to-contract and application-model-to-entity conversions. Do not manually construct or property-map destination models in services when an AutoMapper profile can perform the conversion.

## C# readability and file organization

- Write production code for human readability first. Do not compress conditionals, controller actions, service operations or configuration into one-line forms merely because the compiler permits it.
- Always use braces for `if`, `else`, loops and other control-flow bodies, including single-statement bodies. Put the controlled statement on its own line inside the braces.
- Use block-bodied constructors, controller actions and service methods. Expression-bodied methods are permitted only for a single, straightforward delegation or value return that does not contain control flow, object construction, query composition or a fluent call chain.
- Keep one top-level class, interface, record, enum or other declared type per source file. Supporting results, validation models and records must have their own correctly named files and folders rather than being declared beneath an interface or service.
- Format fluent call chains vertically with one call per line. In Entity Framework configurations, keep each property, index and relationship configuration in a separate statement, use blank lines between concerns, and place every chained configuration call on its own line.
- Keep `Program.cs` focused on application composition. Put authentication, authorization, options and other non-trivial service registration details in clearly named service-collection extension methods under the appropriate `Extensions` folder.
- Use AutoMapper profiles for entity-to-DTO and entity-to-contract mapping. Application services must inject `IMapper`; do not add manual mapping helpers, inline DTO construction or `ToDto` methods when a mapping profile can express the conversion.

## Testing

Testing in this repository must be suitable for an enterprise financial application. A passing happy-path test is not sufficient when request data, calculations, persistence, security or provider behavior can vary.

### Test projects and structure

- Application unit tests live in `KMLabs.ZakaInsights.Application.Tests`.
- Keep the unit-test folder structure aligned with the production architectural role. Put service tests under `Services`, adapter tests under `Adapters`, provider and provider-helper tests under `Providers`, and other tests under matching folders such as `Jobs`, `Mapping`, `Security` or `Utilities`.
- API integration tests live in `KMLabs.ZakaInsights.Api.IntegrationTests`. Controller fixtures belong under `Controllers`; reusable test hosts, deterministic substitutes and test-only infrastructure belong under `Support`.
- Data-access tests live in `KMLabs.ZakaInsights.DataAccess.Tests` and should be grouped by bounded data-access area.
- Use the existing NUnit naming pattern `Method_Scenario_ExpectedOutcome`. Test names must identify the behavior and condition being verified.
- Keep reusable test data explicit and strongly typed. Do not create generic fixture dumping grounds or obscure important values behind random data generators.

### Required behavioral coverage

- Cover every public service operation and API endpoint with its successful behavior and all meaningful failure paths.
- Include validation failures, missing and conflicting data, unauthorized access, invalid identifiers, boundary values, empty collections, cancellation and downstream exceptions where those outcomes are part of the contract.
- For financial requests, verify all material request fields reach the dependency or persistence layer. Do not assert only that a method was called.
- Validate returned data field by field where values affect customer-visible behavior or financial correctness. This includes amounts, signs, dates, balances, totals, percentages, account identifiers, provider keys, categories, descriptions, filters, sorting, pagination, nested components and summary values.
- Verify calculations with representative values and boundary cases. Reconcile totals and derived values instead of checking only that a result exists.
- Verify persistence and side effects explicitly: inserted or updated values, deleted records, token revocation, document identifiers, queue or notification requests, and the absence of side effects after a rejected operation.
- Cover provider parity intentionally. When behavior supports Capitec and Discovery, test both providers and their provider-specific data shapes. Shared behavior must not be inferred from one provider's tests.
- Cover both internal-transfer and cross-bank-transfer behavior, including enabled and disabled settings, matched and unmatched data, and the actual transactions included or excluded.
- Test helper classes in provider folders directly. Include null, empty, malformed, multiline, date, amount, ordering and boundary inputs relevant to the helper's contract.
- A test that checks only an enabled flag, HTTP status, non-null value, mock invocation or collection count is incomplete when the behavior produces meaningful data.

### Unit-test standards

- Unit tests should isolate the class under test while preserving realistic input and output shapes.
- Use SQLite in-memory contexts where EF Core queries, relationships, constraints or persistence behavior are part of a service operation. Inspect persisted entities after mutations.
- Mock external dependencies and orchestration boundaries, not the data or calculation being verified.
- Adapter tests must validate complete mapping in both directions that the adapter supports, including provider identifiers, filters, transaction values and account metadata.
- Negative tests must assert the specific exception type and message when the message is part of the application contract, and must verify that no unintended dependency calls or database writes occurred.
- Cancellation tests must use a cancelled token and verify cancellation propagates without partial persistence or notifications.
- Keep tests deterministic. Use fixed dates, explicit UTC values, stable cultures and controlled identifiers; do not depend on the current calendar date unless the clock itself is the behavior under test.

### API integration-test standards

- Exercise controllers through `WebApplicationFactory` and `HttpClient`. Do not call controller methods directly and describe those tests as integration tests.
- Run the real ASP.NET Core routing, model binding, authentication, authorization, filters, exception handling, serialization and content negotiation pipeline.
- Every protected controller must have unauthorized coverage. Every endpoint must have positive coverage, and endpoints with validation or documented error handling must have corresponding negative coverage.
- Validate response envelopes, messages and complete response data. For file endpoints, also validate bytes, content type, file name and content disposition. For multipart endpoints, validate extensions, empty or missing files, metadata and exact uploaded bytes. For SSE endpoints, validate event framing, escaping, completion and error events.
- Service substitutes may isolate a controller boundary, but tests must configure realistic return data and verify complete forwarded requests and side effects. Such tests do not replace persistence integration tests.
- Use isolated test state and reset it between tests. Tests must not depend on execution order or share mutable customer data.
- Keep one integration fixture per controller, or a clearly shared base fixture for controllers with intentionally identical provider behavior.

### Database and migration integration tests

- SQLite `EnsureCreated` tests validate the current EF model only. They do not validate PostgreSQL migrations, PostgreSQL-specific behavior, schemas or the upgrade path.
- Migration verification must use a disposable PostgreSQL database, apply the real migrations for every affected `DbContext`, and exercise the application against the migrated schema.
- Include both empty-database migration tests and supported upgrade-path tests when a schema change can affect existing installations.
- Do not disable migrations solely because the environment name is `Testing`. Use an explicit test-host setting so controller tests may opt out while PostgreSQL integration tests can run in the same environment with migrations enabled.
- Never point integration tests at a shared development, staging or production database.

### Verification and quality gates

- Run focused tests while developing, then run `dotnet test KMLabs.ZakaInsights.slnx --no-restore --verbosity:minimal` before finishing when dependencies are already restored.
- When adding a new test project or package, run restore once before the no-restore verification command.
- Report the number of passed, failed and skipped tests. Do not describe verification as successful when relevant tests were skipped or only a filtered subset was run.
- Resolve test-code compilation warnings introduced by the change. Report existing dependency or vulnerability warnings separately instead of hiding them.
- Run `git diff --check` before staging test changes.
- Do not weaken assertions, remove negative cases, replace data assertions with invocation-only assertions, or change production behavior merely to make a test pass. Reconcile failures against the intended contract.
- Do not commit failing or flaky tests.

## Database migrations

These instructions apply whenever a change modifies an Entity Framework Core model, entity configuration or database schema.

- Do not hand-write migration files. Generate migrations with `dotnet ef migrations add` so the migration and model snapshot are produced from the actual EF model.
- Use the correct `DbContext`, project, startup project and output directory for the schema being changed.
- Keep generated migrations focused on the requested model change. Do not combine unrelated schema changes in the same migration.
- Build the solution after generating a migration and inspect the generated migration before finishing.

### Migration commands

Use this pattern:

```powershell
dotnet ef migrations add <MigrationName> --context <DbContextName> --project KMLabs.ZakaInsights.Backend/KMLabs.ZakaInsights.DataAccess --startup-project KMLabs.ZakaInsights.Backend/KMLabs.ZakaInsights.Api --output-dir <MigrationsOutputDirectory>
```

Capitec migrations:

```powershell
dotnet ef migrations add <MigrationName> --context CapitecBankDbContext --project KMLabs.ZakaInsights.Backend/KMLabs.ZakaInsights.DataAccess --startup-project KMLabs.ZakaInsights.Backend/KMLabs.ZakaInsights.Api --output-dir Banks/Capitec/Migrations
```

Auth migrations:

```powershell
dotnet ef migrations add <MigrationName> --context AuthDbContext --project KMLabs.ZakaInsights.Backend/KMLabs.ZakaInsights.DataAccess --startup-project KMLabs.ZakaInsights.Backend/KMLabs.ZakaInsights.Api --output-dir Auth/Migrations
```

## Code documentation

These instructions apply to production code, package code, interfaces, controllers, services, records, options, scheduled jobs and public or reusable abstractions.

### XML documentation

- Document public interfaces, public classes, public records, public methods, public constructors, public properties and public enum members.
- Document internal abstractions when they are part of the application's architecture, cross-layer contracts or package-facing implementation.
- New documentation must follow the existing documentation style in the same project, namespace and file. Match the surrounding tone, level of detail, XML tag usage and phrasing patterns so documentation stays consistent.
- Use professional XML documentation that explains purpose, inputs, outputs and important behavior. Do not restate the obvious.
- Use `<inheritdoc />` for interface implementations and overrides when the interface or base member already contains the complete documentation.
- Use `<summary>`, `<param>`, `<returns>`, `<remarks>` and `<exception>` where they add useful context.
- Keep documentation customer-neutral and developer-facing. Do not include implementation notes from conversations, agent context, temporary decisions, personal reminders or explanation that was provided only to help the agent or user understand the task.
- Do not document private methods by default. Add private comments only when the logic is genuinely non-obvious and the comment helps future maintenance.
- Keep comments current with behavior. When changing behavior, update the related XML documentation in the same change.

### Documentation quality

- Describe what the code represents or guarantees, not how every line works.
- Mention important side effects, persistence changes, scheduled behavior, security behavior and cancellation behavior where relevant.
- Document validation rules and expected failure cases on service and controller methods when callers need to understand them.
- Do not expose sensitive details, secrets, infrastructure-only paths, local machine paths or environment-specific values in documentation.
- Avoid vague summaries such as “Handles the request” or “Gets the data.” Be specific enough that IntelliSense helps another developer use the API correctly.

### Controllers and services

- Controllers must document endpoint purpose, request parameters, cancellation tokens and returned response content.
- Application services must document business operations, especially operations that mutate data, trigger notifications, schedule work or enforce financial rules.
- Service interfaces should carry the primary contract documentation. Implementations should use `<inheritdoc />` unless they add behavior not present in the interface contract.
- Notification, queueing and scheduling services must document delivery guarantees, retry or scheduling behavior and cancellation expectations.

### Package documentation

- Package projects must produce XML documentation files for NuGet IntelliSense.
- Package README files should explain the package's purpose, setup and usage at the package level only. Keep repository logistics, local paths and one-off implementation context out of README files.
- Public package APIs must be documented before packing or publishing a package.

## Frontend design and interaction

These instructions apply to every frontend change in the application. ZakaInsights is a financial application, so the UI must feel structured, calm, trustworthy and efficient rather than decorative or marketing-led.

### Visual style

- Preserve the existing dark, high-contrast application aesthetic. Use the established colours, borders, typography, spacing, shadows and button styles already present in the app.
- Keep layouts clean and information-dense, but never cramped. Important content must have enough breathing room, predictable alignment and clear hierarchy.
- Do not introduce one-off palettes, decorative gradients, oversized marketing sections, visual gimmicks or unrelated styling systems.
- Always reuse existing control styles and interaction patterns for buttons, inputs, selects, toggles, tabs, pills, badges, tables, cards, dialogs, search boxes, icon pickers and list items.
- Introduce a new control style only when the application does not already have an equivalent control pattern. When a new style is needed, make it consistent with nearby controls and keep it reusable.
- Before styling a control, check the matching feature page, shared components and global styles for an existing class or pattern that already solves the same interaction.
- Use existing icon patterns and the configured icon library. Prefer icons for compact actions, category and budget markers, and familiar controls.
- Icons must support the content without taking centre stage. They should be visible, consistently sized and aligned, especially in list cards.
- Keep labels, badges and pills small when they are metadata. Recurring, system budget, override and similar markers must not dominate the row.
- Do not show the same data multiple times across a screen. Give each metric or fact one clear primary location, and repeat it only when the repetition is necessary for a distinct action, comparison or decision.
- Use customer-facing wording only. Do not expose implementation terms, agent context, developer-only explanations or backend concepts unless they are already product language.

### Layout and responsiveness

- Use existing page, panel, list, card, table, dialog and form patterns before creating new ones.
- Do not create horizontal page scrolling. Tables, panels and lists must fit their container or use an intentional internal scroll area.
- Fixed-width or dense views must define stable columns, wrapping and overflow behaviour so long names, dates, amounts and descriptions do not break the layout.
- List cards must keep a consistent height and alignment regardless of name length, marker presence or icon choice.
- Secondary controls such as search boxes must be compact and visually subordinate. Primary actions such as add buttons must keep their established size and prominence.
- Avoid placing cards inside cards unless the existing design already does so for that exact component type.
- Keep action buttons in predictable positions. Do not move unrelated controls while fixing a local layout issue.
- Text must not overlap, clip, wrap one letter per line, or push neighbouring content out of its panel.

### Dialogs, forms and scroll areas

- Dialog headers must stay fixed and must not scroll with the body. Dialog footers with save, cancel or submit actions must also stay fixed.
- Only the dialog body content should scroll. Use bounded, vertical scroll areas for long rules, categories, budgets and icon lists.
- Add and edit flows that contain multiple decisions should use a modal dialog instead of expanding inline in a table row.
- Group only related fields together. For example, a description match type and its text belong together; unrelated selectors should not be visually grouped just to fill a row.
- Icon pickers must be searchable, scrollable and compact. If no icon matches the search, show a short empty-state message without collapsing the picker.
- Dropdowns with many options must include search where appropriate and must use a bounded scroll area with sticky actions when needed.
- Preserve default behaviours unless the task explicitly changes them. If a new option is added, the existing default action must remain the default.

### Tables and financial data

- Tables must be easy to scan. Keep headers aligned with data, numeric values right-aligned where appropriate, and totals visibly connected to their columns.
- Balance columns should only display when they make financial sense for the selected context.
- Dates, providers, account numbers, descriptions, categories, in, out, fees and balances must not leak outside the table or force horizontal page scrolling.
- Row highlights must be subtle, consistent and meaningful. Different transaction states must use distinguishable colours that still fit the app aesthetic.
- Sorting should operate on the currently loaded data unless the user explicitly asks for a data refresh.
- Empty states should explain the absence of data briefly and professionally.

### Feedback and loading states

- Any backend request that can take noticeable time must show feedback. Use page or panel loading states for main data loads and button-level loading states for small submissions.
- Disable duplicate submissions while a save, delete, import, resend or verification action is in progress.
- Success and error messages must be specific, customer-facing and actionable. Do not use vague fallback wording when the application knows the actual outcome.

### Scope and verification

- Keep frontend changes scoped to the requested view or component. Do not restyle unrelated pages or controls while fixing a specific issue.
- Compare related views before changing shared components. Categories and budgets should use the same patterns where the product behaviour is equivalent.
- Verify the affected UI at the widths and states that matter for the change, including long names, empty states, many rows, selected rows and scroll boundaries.
- Before finishing a visual fix, check that no horizontal page scroll was introduced and that all fixed headers, scroll areas and footers behave correctly.

## PDF document parsing

These instructions apply to every PDF parsed or imported by the application. They are not specific to any one provider, bank statement, payslip or document type.

### Implementation and architecture

- Keep PDF parsing behind provider-specific importer abstractions. Application services, controllers and UI code must depend on importer interfaces and document models, not concrete parser implementations.
- Add new provider or document-type support by extending the importer architecture. Do not overload an existing provider parser with unrelated document assumptions.
- Derive parsing rules from actual provider PDF samples and the text extracted from those PDFs. Do not invent transaction prefixes, category names, section names, account types or document fields that are not present in the supplied documents.
- Keep parsed data strongly typed as early as possible. Monetary values, dates, account numbers, document periods and item types must not remain as loosely coupled strings beyond the parser boundary.
- Use enums for closed application concepts such as account type, statement type, item type or import source, and persist those enum-backed concepts consistently with the existing data model.
- Keep parser code focused on extraction and mapping. Duplicate detection, account lookup, replacement rules and persistence orchestration belong in the importer or application layer according to the existing architecture.
- Keep code documentation consistent with the surrounding project. Fully document new parser interfaces, provider implementations, records and members where the existing architecture requires XML documentation.

### Parsing accuracy

- Treat the rendered PDF and the extracted text as separate evidence. Use extracted text to understand token order and rendered pages to confirm visual columns, multiline rows, section boundaries and values.
- Multiline rows must be handled intentionally. A line break inside a date, type, description, category or amount must not cause adjacent columns to be merged into the wrong field.
- Optional fields must remain optional. Do not fail an import or misclassify a row because a provider leaves a valid field blank.
- Do not rely on broad keyword guessing when a document has fixed tables or sections. Prefer section-aware and column-aware parsing that matches the provider's actual layout.
- Parse dates with the provider's real month names and abbreviations, including variants such as `Sep` and `Sept`, and store dates in the application's expected kind and format.
- Preserve provider wording for user-facing recognition errors. If a document is not an official or recognised provider document, return the same style of error used by the existing importer for that document category.
- When the provider supplies document totals, reconcile parsed line items against those totals before considering the parser accurate.

### Required verification workflow

1. Use representative real PDFs for the affected provider and document type, including edge cases such as multiline rows, optional fields, custom date ranges and bonus or fee sections when applicable.
2. Extract text from the PDF and inspect the relevant raw lines before changing parser logic.
3. Render the relevant PDF pages to images when column placement, row wrapping or section boundaries affect parsing.
4. Verify that parsed fields match the visible PDF values for account identifiers, periods, dates, descriptions, types, categories, amounts, totals and provider-specific sections.
5. Confirm that existing provider documents still parse as before unless the user explicitly requested a behavior change.
6. Build the affected projects and run focused parser tests when the user allows testing. If the user explicitly says not to test or build, make only the requested code changes and state that verification was skipped.

## PDF document generation

These instructions apply to every PDF generated by the application. They are not specific to any one report or document type.

### Implementation and architecture

- Use QuestPDF for application PDF generation. Do not introduce a second PDF layout library unless the user explicitly requires it.
- Keep document generation behind a reusable application service and interface. Controllers, UI components, scheduled jobs and email delivery must call the same generation abstraction.
- Keep data retrieval and calculations separate from layout composition. Build a strongly typed, already-calculated document model before composing pages.
- Reuse shared page, header, footer, chart, table, typography and formatting components. Do not duplicate Standard, Advanced, preview, download, manual-email or scheduled-email layouts.
- Generate documents on demand unless persistent storage is explicitly required.
- Pass `CancellationToken` through data loading, optional analysis and generation work. User-initiated cancellation is an expected outcome and must not be reported as an application error.
- Keep code documentation consistent with the surrounding project. Fully document classes, records, interfaces, members and parameters where the existing architecture requires XML documentation, including internal abstractions.

### Content and calculations

- A displayed total and every value derived from it must use the same source of truth. Calculate totals, variances, percentages and aggregates once in the typed document model and reuse those values everywhere.
- Reconcile summary cards, charts, tables, narratives and detail sections before considering the document complete.
- Format values only at the rendering boundary. Keep monetary values, dates and percentages strongly typed during calculation.
- Use the application's established culture, currency, date and number formats. Round percentages for display; never expose raw floating-point precision.
- Only include customer-facing content. Do not expose implementation notes, generation timestamps, agent instructions, development context, raw model output or placeholder text unless the product requirement explicitly calls for it.
- When AI-authored content is required, provide the agent with already-calculated structured data and a section-specific purpose. Validate and deserialize the response into strongly typed content before rendering it. Never render raw agent output.

### Template fidelity

- When a reference PDF is supplied, treat it as the visual specification. Match its page size, margins, typography, colours, spacing, hierarchy, borders, icons, charts, tables, headers, footers and page numbering.
- Use separate image assets for distinct logos and icons. Embed assets at suitable resolution and preserve their aspect ratios.
- Charts must include every visual element present in the reference, including axes, baselines, ticks, labels, legends, data labels and empty-state treatment.
- Preserve hierarchy in tables. Parent and child rows must remain visually distinguishable using the reference's backgrounds, weight, indentation and graphical nesting markers.
- Design for real and worst-case content lengths. Prevent blank pages, clipped text, overlaps, orphaned headings, broken rows and unintended section duplication.

### Required verification workflow

1. Build the affected projects and resolve all compilation errors and relevant warnings.
2. Generate the latest PDF through the existing application generation path using representative application data. Do not add a throwaway executable or test harness unless the user explicitly requests one.
3. Store temporary verification artifacts under `tmp/pdfs/`.
4. Inspect PDF metadata and extracted text for page count, missing sections, duplicated content and malformed values. Text extraction is a structural check, not proof of visual correctness.
5. Render every page of the generated PDF to PNG, preferably with Poppler `pdftoppm`.
6. Visually inspect every rendered page. When a reference exists, render it at the same resolution and compare corresponding pages side by side.
7. Verify at minimum:
   - page size, margins, headers, footers and page numbering;
   - font hierarchy, colours, spacing, borders and alignment;
   - arithmetic consistency across cards, charts, tables and narratives;
   - chart axes, labels, legends, scaling and plotted values;
   - table hierarchy, wrapping, pagination and totals;
   - image sharpness and correct icon or logo usage;
   - absence of blank pages, overflow, clipping, overlap, placeholders and raw internal content.
8. Repeat generation, rendering and inspection after every meaningful layout or data change.
9. Do not state that a generated document matches a template or is correct unless the latest generated output has been rendered and visually inspected.

### Delivery and security

- Preview, download, manual email and automated delivery must use the same generated document bytes for the selected document type.
- Apply password protection only after the document content has been generated, using the user's configured document password and the project's established encryption settings.
- Never log, embed or expose document passwords.
- Filenames and email copy must clearly identify the customer-facing document type when multiple variants exist.
