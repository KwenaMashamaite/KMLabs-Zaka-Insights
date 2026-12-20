# Expo HAS CHANGED

Read the exact versioned docs at https://docs.expo.dev/versions/v57.0.0/ before writing any code.

# Mobile Instructions (KMLabs.ZakaInsights.Mobile)

Scope: Expo React Native. Read the [root AGENTS.md](../AGENTS.md) for repository workflow and [Backend instructions](../KMLabs.ZakaInsights.Backend/AGENTS.md) for cross-workspace API changes.

## Structure and design

- Use `src/application/navigation` for app-shell routing, `src/theme` and existing tokens for theme, and `src/features/<feature>` for models, service clients, ViewModels, presentations and navigation. Presentation renders state and user actions; place request logic in ViewModels/services. Promote genuinely reusable primitives to `src/shared`.
- Use ZakaInsights components and its dark/light palette and assets. Reuse or introduce as scoped shared screen layout, panels, inputs, tabs, buttons, sheets and confirmations rather than copying inline styles or another product's UI. Retain labels, semantic finance colours and accessible focus/touch targets. Do not activate unavailable features or fabricate values.
- Use a consistent sheet host above app navigation with visible dismissal, Android Back and a keyboard-safe reachable footer; avoid stacking redundant modal wrappers. Protect in-flight writes from repeated actions. Reuse date/time picker patterns for applicable fields; preserve valid historical choices and date-only/time-zone semantics.
- Keep the existing app icon and Android adaptive icon assets unchanged unless the user explicitly requests an icon change. Review other imagery separately for crop, light/dark legibility and runtime size.

### Visual design and interaction

- Use `kmlabs.components.reactnative` as the canonical implementation for reusable Mobile UI. Keep app-local adapters thin: supply ZakaInsights branding, colors, labels, navigation, and callbacks without duplicating the rendered control. Add missing domain-free behavior in the shared package with compatibility checks; keep finance-specific presentation and rules in the app.

- Panel navigation uses the KMLabs shared `UnderlineTabs` for fixed primary sections, `ScrollableTabs` for primary sections that do not fit, `FilledTabs` for second-level subpanels, and `ContentTabs` for third-level groups that join to their active panel. Use the shared `PanelTabs` adapter for this hierarchy. Keep every option on one horizontal row and preserve the app's theme. Boxed segmented controls are for genuine inputs and filters, not panel navigation. This does not change bottom app navigation.

- Build on existing components and tokens: preserve brand, assets, typography hierarchy, semantics and accessibility. Adopt shared interaction/layout patterns without importing another application's colours, terminology, or business logic. Reuse a component rather than copying it when a second feature needs it. Verify relevant themes, viewport sizes and keyboard/assistive-technology behavior.
- UI copy is for the person using the application, not the implementer. Do not reproduce ticket text, technical constraints, exception messages, hidden architecture or agent instructions. Preserve necessary consent, consequences and guidance; error feedback should be accurate and actionable.
- Preserve financial calculations, labels, precision, dates, currency, authorizations and existing workflows while restyling. Do not fabricate finance data or implement placeholder capabilities as a side effect of redesign work.

- Keep layouts clean and information-dense, but never cramped. Important content must have enough breathing room, predictable alignment and clear hierarchy.
- Do not introduce one-off palettes, decorative gradients, oversized marketing sections, visual gimmicks or unrelated styling systems.
- Always reuse existing control styles and interaction patterns for buttons, inputs, selects, toggles, tabs, pills, badges, tables, cards, dialogs, search boxes, icon pickers and list items.
- Introduce a new control style only when the application does not already have an equivalent control pattern. When a new style is needed, make it consistent with nearby controls and keep it reusable.
- Before styling a control, check the matching feature page, shared components and global styles for an existing class or pattern that already solves the same interaction.
- Use existing icon patterns and the configured icon library. Prefer icons for compact actions, category and budget markers, and familiar controls.
- Icons must support the content without taking centre stage. They should be visible, consistently sized and aligned, especially in list cards.
- Keep labels, badges and pills small when they are metadata. Recurring, system budget, override and similar markers must not dominate the row.
- Do not show the same data multiple times across a screen. Give each metric or fact one clear primary location, and repeat it only when the repetition is necessary for a distinct action, comparison or decision.

- Use existing page, panel, list, card, table, dialog and form patterns before creating new ones.
- Do not create unintended horizontal screen scrolling. Tables, panels and lists must fit their container or use an intentional internal scroll area.
- Fixed-width or dense views must define stable columns, wrapping and overflow behaviour so long names, dates, amounts and descriptions do not break the layout.
- List cards must keep a consistent height and alignment regardless of name length, marker presence or icon choice.
- Secondary controls such as search boxes must be compact and visually subordinate. Primary actions such as add buttons must keep their established size and prominence.
- Avoid placing cards inside cards unless the existing design already does so for that exact component type.
- Keep action buttons in predictable positions. Do not move unrelated controls while fixing a local layout issue.
- Text must not overlap, clip, wrap one letter per line, or push neighbouring content out of its panel.

- Apply long-form dialog rules using the existing mobile sheet or dialog pattern: keep the header and action footer fixed, and scroll only bounded body content. Use it for multi-step add or edit flows rather than expanding inline in a list.

- Group only related fields together. For example, a description match type and its text belong together; unrelated selectors should not be visually grouped just to fill a row.
- Icon pickers must be searchable, scrollable and compact. If no icon matches the search, show a short empty-state message without collapsing the picker.
- Dropdowns with many options must include search where appropriate and must use a bounded scroll area with sticky actions when needed.
- Preserve default behaviours unless the task explicitly changes them. If a new option is added, the existing default action must remain the default.

- Keep ledger amounts easy to compare, balance columns relevant to the selected context and totals aligned with their values. Use subtle, accessible transaction-state markers. Sort loaded data without forcing a refresh unless the feature explicitly requires it.

- Render empty, filtered-empty, unavailable, loading and initial error states as states, not as informational or error notices. Use `LoadBoundary`, `EmptyState`, `LoadingSkeleton` and `ErrorState` as appropriate. Show persistent statuses as part of the affected content. Don’t repeat an action that is already visible in the section header or toolbar.
- Keep notices for genuine guidance, warnings, action results and refresh failures when existing content can still be shown. Empty state copy should explain the absence of data briefly and professionally.

- Any backend request that can take noticeable time must show feedback. Use page or panel loading states for main data loads and button-level loading states for small submissions.
- Disable duplicate submissions while a save, delete, import, resend or verification action is in progress.
- Success and error messages must be specific, customer-facing and actionable. Do not use vague fallback wording when the application knows the actual outcome.

- Keep frontend changes scoped to the requested view or component. Do not restyle unrelated pages or controls while fixing a specific issue.
- Compare related views before changing shared components. Categories and budgets should use the same patterns where the product behaviour is equivalent.
- Verify the affected UI at the widths and states that matter for the change, including long names, empty states, many rows, selected rows and scroll boundaries.

## Loading, refresh and app notifications

- Every changed data-loading screen, detail, tab, subtab or independently scrolling server-backed area must support pull-to-refresh. Reuse a shared mechanism or native `RefreshControl`. Refresh only the active data and necessary lightweight dependent metadata. Keep initial skeletons separate from the gesture spinner, preserve prior content, selection, filters and unsaved edits, and handle empty/short content, duplicate gestures, stale responses and failures.
- Revalidate data that can become stale on returning to a view without unnecessarily reloading inactive views. Show useful loading, no-data, error/retry and offline feedback. Keep prior valid data after refresh failures. Do not show raw server errors, URLs or exception text; ordinary connectivity failures never imply sign-out.
- If app notifications are added or changed, route taps to the correct screen and resource, keep ongoing notifications while their operation is active and dismiss handled non-ongoing notifications. Verify foreground/background/cold start, auth/ownership and unavailable destinations; preserve distinct actions and their confirmation requirements.

## API, storage and verification

- Reuse feature clients and `src/shared/http`; follow the actual API envelope, auth and enum/date/amount contracts. Do not add retries that can duplicate a write. Retain existing secure token/storage behavior. The bundled `EXPO_PUBLIC_API_BASE_URL` is public; do not put secrets in Expo public configuration or commit `.env`.
- Use `npx expo install` for SDK-compatible native dependencies after consulting the versioned docs. Changes to native modules require a fresh native build. Follow verified app/build version and CI conventions; only update version metadata when authorized by the release workflow.
- From the mobile folder, run `npx tsc --noEmit` and `npx expo export --platform android`. On a device or emulator, verify touched steps with both themes, narrow screens, larger text, keyboard and safe areas, and relevant loading/error/offline/empty states. Report any checks that could not run.

## KMLabs Mobile Settings standard

Use the shared `SettingsLayout` for Settings, including its search results and main/nested selectors. Use `SettingsSection`, `SettingsGroup`, `SettingRow` and `SettingsNotice` for active inline panels. Follow the current PerfRevMate Settings layout and interactions, preserving ZakaInsights preferences and branding. Supply structured `InformationDocument` data to the shared title and setting-row help triggers; do not replace them with local tooltips or alternate icons.
