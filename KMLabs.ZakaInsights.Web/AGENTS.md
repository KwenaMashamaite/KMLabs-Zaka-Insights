# Web Instructions (KMLabs.ZakaInsights.Web)

Scope: Blazor Server with MudBlazor. Read the [root AGENTS.md](../AGENTS.md) for visual, responsive, accessibility and finance rules. Read the relevant backend instructions before modifying shared contracts.

## Structure and data

- Use feature-local Blazor pages/components and scoped `.razor.css` where appropriate; promote genuinely reusable controls to `Shared`. Reuse existing layout, form, date input, dialog and table patterns instead of default library styling or one-off controls.
- The server-side Web app calls the API. Reuse the established client, auth/session and error paths. Match the existing contract and preserve serialization, authorization, date and currency types. Do not expose secrets or internal endpoints in client-side code.
- Preserve the existing save model on each form. For autosave, show saving/saved state and recover after failure; for explicit save, preserve drafts and disable repeat submissions. Preserve keyboard focus and avoid reset-on-error or accidental writes.
- Keep modal headers/footers reachable, scroll only bounded content, and verify responsive widths, long amounts/names, focus, loading/empty/error, permissions and reconnect behavior as applicable.

## Verification

- From repo root: `dotnet build KMLabs.ZakaInsights.Web/KMLabs.ZakaInsights.Web.csproj --verbosity minimal`. Run focused relevant tests and exercise the changed workflow on desktop and narrow layouts with representative non-sensitive data. Check affected API contracts and report tests not run.
