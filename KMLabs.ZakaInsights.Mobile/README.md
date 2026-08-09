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

Copy `.env.example` to `.env` and set `EXPO_PUBLIC_API_BASE_URL` to an API address reachable from the phone. The API cannot use `localhost` when the app is running in Expo Go on a physical device.

For the current LAN setup, start the API on the laptop interface and keep port `5261` open to the local network:

```powershell
dotnet run --project ..\KMLabs.ZakaInsights.Api --urls http://0.0.0.0:5261
```

Then restart Expo after changing `.env`:

```powershell
npx expo start --lan --port 8083
```

Google sign-in also requires an Android OAuth client ID in `.env`; the buttons remain non-operative with a customer-facing configuration message until it is supplied.
