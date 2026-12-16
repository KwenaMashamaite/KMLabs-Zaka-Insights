# ZakaInsights

ZakaInsights is a KMLabs monorepo for personal finance insights. It contains a .NET backend, a Blazor Server web app and an Expo mobile client.

## Projects

- `KMLabs.ZakaInsights.Backend` contains the API, application services, data access, migrations, statement importers and backend tests.
- `KMLabs.ZakaInsights.Web` contains the Blazor Server web app.
- [KMLabs.ZakaInsights.Mobile](KMLabs.ZakaInsights.Mobile/README.md) contains the Expo mobile client.

## Production

### Hosting

| Component | Provider | Notes |
| --- | --- | --- |
| API | [Render](https://render.com) | Docker web service `zakainsights-api` on the free plan, defined in [`KMLabs.ZakaInsights.Backend/render.yaml`](KMLabs.ZakaInsights.Backend/render.yaml). |
| Web app | [Render](https://render.com) | Docker web service `zakainsights-web` on the free plan, defined in [`KMLabs.ZakaInsights.Web/render.yaml`](KMLabs.ZakaInsights.Web/render.yaml). |
| Database | [Neon](https://neon.tech) | PostgreSQL for application data and a second database for auditing. |
| Message queue | [CloudAMQP](https://www.cloudamqp.com) | Hosted RabbitMQ for the email and budget finalization queues. |

The API is served at the Render hostname of the `zakainsights-api` service, `https://zakainsights-api.onrender.com` unless Render assigns a different name. Health is reported at `/health`. Database migrations are applied automatically when the API starts.

### API deployment

- The Render service builds `KMLabs.ZakaInsights.Backend/KMLabs.ZakaInsights.Api/Dockerfile` using the repository root as the build context.
- The service tracks `master` and deploys automatically only after the `ZakaInsights API CI` checks pass.
- Only changes to the backend, `KMLabs.ZakaInsights.slnx`, `NuGet.Config` or `global.json` trigger a build.
- When creating the Blueprint in Render, set the Blueprint file path to `KMLabs.ZakaInsights.Backend/render.yaml`.
- Secrets are never stored in git. Render prompts for every value marked `sync: false` in the Blueprint, including the GitHub Packages credentials, the Neon connection strings, the CloudAMQP credentials, the integration API key, the OpenAI API key and the SMTP password. These values override `appsettings.json`.
- Browser clients hosted on another origin are allowed through the `Cors:AllowedOrigins` setting. Set `Cors__AllowedOrigins__0` in Render to the exact web app origin, with scheme and no trailing slash, for example `https://app.example.com`, and add `Cors__AllowedOrigins__1` for further origins. When no origin is set, all cross-origin browser requests are blocked. The mobile client is not subject to CORS.
- The Render region must be chosen when the service is created and cannot be changed afterwards. Choose the region closest to the Neon database.

### Web app deployment

- The Render service builds `KMLabs.ZakaInsights.Web/Dockerfile` using the repository root as the build context, and reports health at `/health`.
- When creating the Blueprint in Render, set the Blueprint file path to `KMLabs.ZakaInsights.Web/render.yaml`.
- The service deploys automatically only after the branch's GitHub checks pass. Changes to the web app, the shared `KMLabs.ZakaInsights.DTOs` and `KMLabs.ZakaInsights.Domain` projects or `NuGet.Config` trigger a build. Changes to `KMLabs.ZakaInsights.Web/render.yaml` do not trigger the `ZakaInsights Web CI` workflow.
- The web server calls the API itself, so the browser never talks to the API directly and the API needs no CORS origin for the web app. The API address is not stored in the repository. Render prompts for `ZakaInsightsApi__BaseUrl`, along with the GitHub Packages build credentials, when the Blueprint is created; set it to the public API address with scheme and no trailing slash. To point the web app at a different API host, change the variable in the Render dashboard and redeploy.
- Render terminates TLS. `ASPNETCORE_FORWARDEDHEADERS_ENABLED` makes the app honor the forwarded `https` scheme, so HTTPS redirection, HSTS and secure cookies work behind Render's proxy.
- Google sign-in only works from origins registered on the Google OAuth client. Add the web service's Render address, for example `https://zakainsights-web.onrender.com`, to the client's authorized JavaScript origins.

### Limitations of the free plan

- **Cold starts and background jobs.** Render stops a free web service after about 15 minutes without traffic. The first request after that is slow. Scheduled work in the API, such as budget creation, budget document delivery and payslip upload reminders, runs only while the service is awake, so it can be delayed or missed.
- **No persistent disk.** The container file system is cleared on every restart and deploy. Stored documents are kept under `/tmp/documents` and are lost when that happens.
- **Data protection keys are not retained.** The API keeps its data protection keys in `/tmp/data-protection-keys`. After a restart, values protected with the previous keys cannot be read, which includes recoverable document passwords saved in user settings. Users must set those passwords again.
- **Non-root container.** The container user cannot write under `/app`, which is why writable paths are set to `/tmp` through environment variables.
- **Unencrypted queue connection.** `KMLabs.Queueing` has no TLS option, so the API connects to CloudAMQP over the plain AMQP port (5672). The CloudAMQP plan must allow that port.
- **Web sign-outs on restart.** The web app keeps its data protection keys inside the container. Every restart or deploy replaces them, so existing sign-in cookies stop working and users must sign in again.
- **Web live connection.** Blazor Server keeps a live connection to the browser. When the web service sleeps, restarts or redeploys, open pages lose that connection and must reconnect or reload.

Moving the API to a paid Render plan with a persistent disk, mounted and referenced by `DataProtection__KeyPath` and `DocumentStorage__RootPath`, removes its storage and sleep limitations. The web app has no setting for its key location, so keeping web sign-ins across restarts also needs a code change to persist its keys.

### Financial Chat provider administration

Provider settings appear in Web **Settings → AI preferences** only for an authorized session. Provision a SuperAdmin by supplying an existing, verified account's immutable user ID in the API host configuration under `Authorization:SuperAdminUserIds` (for example, environment key `Authorization__SuperAdminUserIds__0`). The list is empty by default. Do not use email addresses, personal access tokens, or integration API credentials to grant this access.

Provider API keys and endpoints stay in host configuration. OpenAI presets are selectable only when a direct OpenAI credential is configured. To offer Azure as a separate choice, the host must configure `Agent:AzureOpenAI:InteractiveHostedDeployment` with an existing deployment that supports the Responses API and hosted tools. Choosing **Use host configuration** clears the override. Selections apply to new interactive Financial Chat turns; background jobs and dictation keep their existing host configuration.

### Assistant usage and spend

The Web SuperAdmin panel shows local aggregate inference counts separately from provider billing. OpenAI billing requires `AiUsage__OpenAI__AdminApiKey` and the exact `AiUsage__OpenAI__ProjectId` on the API host. Do not use the regular chat API key. Unconfigured or unavailable billing is shown as unknown; the panel never falls back to organization-wide spend.

An optional `AiUsage__OpenAI__MonthlyBudgetUsd` and `AiUsage__OpenAI__Thresholds` array enable in-dashboard alerts for the verified project's UTC month. These are local monitoring thresholds, not changes to an OpenAI budget or limit. Repeated views record a crossing only once per provider, project, month and threshold. No email or external alert is sent.

### Financial Chat support references

When a chat response fails, find its **Support reference** on Web or Mobile. In API logs, search for the 32-character `TraceReference`. Client metadata is validated separately; the server issues a new support reference per request. Logs contain bounded action names, outcome, duration and selected provider/model, not prompts, attachments, customer IDs, argument values, financial data or provider response bodies.

For hosts already using OpenTelemetry, subscribe to the `KMLabs.ZakaInsights.FinancialChat` activity source if spans are useful. No exporter is added by default.
