# Expo HAS CHANGED

Read the exact versioned docs at https://docs.expo.dev/versions/v57.0.0/ before writing any code.

# Mobile Instructions (KMLabs.ZakaInsights.Mobile)

The [root AGENTS.md](../AGENTS.md) governs Git, issues, visual identity and verification. Scope: Expo React Native. Read Backend instructions for cross-workspace API changes.

## Structure and design

- Use `src/application/navigation` for app-shell routing, `src/theme` and existing tokens for theme, and `src/features/<feature>` for models, service clients, ViewModels, presentations and navigation. Presentation renders state and user actions; place request logic in ViewModels/services. Promote genuinely reusable primitives to `src/shared`.
- Use ZakaInsights components and its dark/light palette and assets. Reuse or introduce as scoped shared screen layout, panels, inputs, tabs, buttons, sheets and confirmations rather than copying inline styles or another product's UI. Retain labels, semantic finance colours and accessible focus/touch targets. Do not activate unavailable features or fabricate values.
- Use a consistent sheet host above app navigation with visible dismissal, Android Back and a keyboard-safe reachable footer; avoid stacking redundant modal wrappers. Protect in-flight writes from repeated actions. Reuse date/time picker patterns for applicable fields; preserve valid historical choices and date-only/time-zone semantics.
- Keep the existing app icon and Android adaptive icon assets unchanged unless the user explicitly requests an icon change. Review other imagery separately for crop, light/dark legibility and runtime size.

## Loading, refresh and app notifications

- Every changed data-loading screen, detail, tab, subtab or independently scrolling server-backed area must support pull-to-refresh. Reuse a shared mechanism or native `RefreshControl`. Refresh only the active data and necessary lightweight dependent metadata. Keep initial skeletons separate from the gesture spinner, preserve prior content, selection, filters and unsaved edits, and handle empty/short content, duplicate gestures, stale responses and failures.
- Revalidate data that can become stale on returning to a view without unnecessarily reloading inactive views. Show useful loading, no-data, error/retry and offline feedback. Keep prior valid data after refresh failures. Do not show raw server errors, URLs or exception text; ordinary connectivity failures never imply sign-out.
- If app notifications are added or changed, route taps to the correct screen and resource, keep ongoing notifications while their operation is active and dismiss handled non-ongoing notifications. Verify foreground/background/cold start, auth/ownership and unavailable destinations; preserve distinct actions and their confirmation requirements.

## API, storage and verification

- Reuse feature clients and `src/shared/http`; follow the actual API envelope, auth and enum/date/amount contracts. Do not add retries that can duplicate a write. Retain existing secure token/storage behavior. The bundled `EXPO_PUBLIC_API_BASE_URL` is public; do not put secrets in Expo public configuration or commit `.env`.
- Use `npx expo install` for SDK-compatible native dependencies after consulting the versioned docs. Changes to native modules require a fresh native build. Follow verified app/build version and CI conventions; only update version metadata when authorized by the release workflow.
- From the mobile folder, run `npx tsc --noEmit` and `npx expo export --platform android`. On a device or emulator, verify touched steps with both themes, narrow screens, larger text, keyboard and safe areas, and relevant loading/error/offline/empty states. Report any checks that could not run.
