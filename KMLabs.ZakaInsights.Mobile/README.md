# ZakaInsights Mobile

Expo React Native mobile client for ZakaInsights.

## Application structure

The design suite defines six ZakaInsights product areas: authentication, home, transactions, budgets, salary, and uploads. The mobile app is organized around those areas instead of treating authentication as the application shell:

- `src/application` owns navigation and the signed-in/signed-out application shell.
- `src/theme` owns shared light/dark tokens used by every feature.
- `src/features/auth` and `src/features/home` expose the currently implemented flows.
- `src/features/transactions`, `src/features/budgets`, `src/features/savings`, `src/features/salary`, and `src/features/uploads` are the feature boundaries for the remaining design flows.
- `src/shared` contains reusable UI that is not owned by one feature.

Each feature is intended to keep its own models, services, ViewModels, presentation components, and navigation. Design fixture values are not application state; populated screens must consume API-backed ViewModel state.

## Local API configuration

Copy `.env.example` to `.env` and set `EXPO_PUBLIC_API_BASE_URL` to an API address reachable from the phone, such as a tunnel or the deployed API. The API cannot use `localhost` when the app is running in Expo Go on a physical device. The app has no default API URL and fails at startup when the variable is missing.

For the current LAN setup, start the API on the laptop interface and keep port `5261` open to the local network:

```powershell
dotnet run --project ..\KMLabs.ZakaInsights.Api --urls http://0.0.0.0:5261
```

Then restart Expo after changing `.env`:

```powershell
npx expo start --lan --port 8083
```

Google sign-in also requires an Android OAuth client ID in `.env`; the buttons remain non-operative with a customer-facing configuration message until it is supplied.

## Production

The production Android build is the APK published by the mobile CI workflow. It talks to the deployed API, which is described in the repository README.

### Expo build target

The mobile CI reads the repository Actions variable `EXPO_BUILD_TARGET`:

| Value | Expo project | EAS project ID |
| --- | --- | --- |
| `mokwenathecroco` (default) | `@mokwenathecroco/zakainsights` | `17d76ffe-c574-4462-abb9-77442a74a0e7` |
| `zakainsights` | `@zakainsights/zakainsights` | `e61f0075-0324-460b-bfac-99bba733cbb0` |

Set the variable under **Settings → Secrets and variables → Actions → Variables**. The existing `EXPO_TOKEN` repository secret must authorize builds for the selected Expo project. Configure Android build credentials and the production environment variables in each target project before building.

The workflow changes the Expo owner and EAS project ID in the CI checkout only; the tracked `app.json`, application identity and APK release process remain unchanged. Unsupported target values fail before the EAS build starts.

The API, web and mobile workflows ignore changes limited to `README.md` and `AGENTS.md` in their push path filters. Code or workflow changes still trigger the applicable CI on `master`. Manual dispatch and existing version-tag triggers are unchanged.

### API URL

The API URL is injected at build time through `EXPO_PUBLIC_API_BASE_URL`. It is not stored in the repository and the app has no fallback value. Expo inlines `EXPO_PUBLIC_*` values into the app bundle, so the value is public. Never put secrets in it.

- **Local development:** set it in `.env`, which is gitignored.
- **Cloud builds:** `.env` is not uploaded to EAS, so the value comes from an EAS environment variable. The `production` profile in `eas.json` sets `"environment": "production"`, which makes the build read variables from the EAS `production` environment.

Set the variable before the first production build. Without it the build succeeds, but the app fails at launch because the URL is missing.

### Changing the API host

Update `EXPO_PUBLIC_API_BASE_URL` in the `production` environment, then run a new build. No code change is needed. Installed apps keep the URL they were built with until users install the new build.
