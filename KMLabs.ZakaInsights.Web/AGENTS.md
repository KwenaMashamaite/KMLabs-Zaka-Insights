# Web Instructions (KMLabs.ZakaInsights.Web)

Scope: Blazor Server with MudBlazor. Read the [root AGENTS.md](../AGENTS.md) for repository workflow and [Backend instructions](../KMLabs.ZakaInsights.Backend/AGENTS.md) when modifying shared contracts.

## Structure and data

- Blazor feature pages live under `KMLabs.ZakaInsights.Web.Features.<Feature>\Pages` with matching `.razor`, `.razor.cs` and `.razor.css` files where code-behind or scoped styling is needed.
- Shared UI components belong under `KMLabs.ZakaInsights.Web.Shared` or the relevant feature `Components` folder when they are feature-specific.

- Use feature-local Blazor pages/components and scoped `.razor.css` where appropriate; promote genuinely reusable controls to `Shared`. Reuse existing layout, form, date input, dialog and table patterns instead of default library styling or one-off controls.
- The server-side Web app calls the API. Reuse the established client, auth/session and error paths. Match the existing contract and preserve serialization, authorization, date and currency types. Do not expose secrets or internal endpoints in client-side code.
- Preserve the existing save model on each form. For autosave, show saving/saved state and recover after failure; for explicit save, preserve drafts and disable repeat submissions. Preserve keyboard focus and avoid reset-on-error or accidental writes.
- Keep modal headers/footers reachable, scroll only bounded content, and verify responsive widths, long amounts/names, focus, loading/empty/error, permissions and reconnect behavior as applicable.

## C# and XML documentation

- Write production code for human readability first. Do not compress conditionals, event handlers, service operations or configuration into one-line forms merely because the compiler permits it.
- Always use braces for `if`, `else`, loops and other control-flow bodies, including single-statement bodies. Put the controlled statement on its own line inside the braces.
- Use block-bodied constructors, event handlers and service methods. Expression-bodied methods are permitted only for a single, straightforward delegation or value return that does not contain control flow, object construction, query composition or a fluent call chain.
- Keep one top-level class, interface, record, enum or other declared type per source file. Supporting results, validation models and records must have their own correctly named files and folders rather than being declared beneath an interface or service.

- Format multiline fluent chains vertically with one call per line. Keep `Program.cs` focused on composition; move non-trivial service registration into named extensions.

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

- Do not expose sensitive details, secrets, infrastructure-only paths, local machine paths or environment-specific values in documentation.
- Avoid vague summaries such as “Handles the request” or “Gets the data.” Be specific enough that IntelliSense helps another developer use the API correctly.

## Frontend design and interaction

These instructions apply to every Web UI change. ZakaInsights is a financial application, so the UI must feel structured, calm, trustworthy and efficient rather than decorative or marketing-led.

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

### Shared UI principles

- Build on existing components and tokens: preserve brand, assets, typography hierarchy, semantics and accessibility. Adopt shared interaction/layout patterns without importing another application's colours, terminology, or business logic. Reuse a component rather than copying it when a second feature needs it. Verify relevant themes, viewport sizes and keyboard/assistive-technology behavior.
- UI copy is for the person using the application, not the implementer. Do not reproduce ticket text, technical constraints, exception messages, hidden architecture or agent instructions. Preserve necessary consent, consequences and guidance; error feedback should be accurate and actionable.
- Preserve financial calculations, labels, precision, dates, currency, authorizations and existing workflows while restyling. Do not fabricate finance data or implement placeholder capabilities as a side effect of redesign work.

## Verification

- From repo root: `dotnet build KMLabs.ZakaInsights.Web/KMLabs.ZakaInsights.Web.csproj --verbosity minimal`. Run focused relevant tests and exercise the changed workflow on desktop and narrow layouts with representative non-sensitive data. Check affected API contracts and report tests not run.
