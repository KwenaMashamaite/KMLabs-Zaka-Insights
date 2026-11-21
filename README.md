# ZakaInsights

ZakaInsights is a KMLabs monorepo for personal finance insights. It contains a .NET backend, a React web client and an Expo mobile client.

## Projects

- `KMLabs.ZakaInsights.Backend` contains the API, application services, data access, migrations, statement importers and backend tests.
- [KMLabs.ZakaInsights.Web](KMLabs.ZakaInsights.Web/README.md) contains the React browser client.
- [KMLabs.ZakaInsights.Mobile](KMLabs.ZakaInsights.Mobile/README.md) contains the Expo mobile client.

## Production

### Hosting

| Component | Provider | Notes |
| --- | --- | --- |
| API | [Render](https://render.com) | Docker web service `zakainsights-api` on the free plan, defined in [`KMLabs.ZakaInsights.Backend/render.yaml`](KMLabs.ZakaInsights.Backend/render.yaml). |
| Database | [Neon](https://neon.tech) | PostgreSQL for application data and a second database for auditing. |
| Message queue | [CloudAMQP](https://www.cloudamqp.com) | Hosted RabbitMQ for the email and budget finalization queues. |

The API is served at the Render hostname of the `zakainsights-api` service, `https://zakainsights-api.onrender.com` unless Render assigns a different name. Health is reported at `/health`. Database migrations are applied automatically when the API starts.

### Deployment

- The Render service builds `KMLabs.ZakaInsights.Backend/KMLabs.ZakaInsights.Api/Dockerfile` using the repository root as the build context.
- The service tracks `master` and deploys automatically only after the `ZakaInsights API CI` checks pass.
- Only changes to the backend, `KMLabs.ZakaInsights.slnx`, `NuGet.Config` or `global.json` trigger a build.
- When creating the Blueprint in Render, set the Blueprint file path to `KMLabs.ZakaInsights.Backend/render.yaml`.
- Secrets are never stored in git. Render prompts for every value marked `sync: false` in the Blueprint, including the GitHub Packages credentials, the Neon connection strings, the CloudAMQP credentials, the integration API key, the OpenAI API key and the SMTP password. These values override `appsettings.json`.
- Browser clients hosted on another origin are allowed through the `Cors:AllowedOrigins` setting. Set `Cors__AllowedOrigins__0` in Render to the exact web app origin, with scheme and no trailing slash, for example `https://app.example.com`, and add `Cors__AllowedOrigins__1` for further origins. When no origin is set, all cross-origin browser requests are blocked. The mobile client is not subject to CORS.
- The Render region must be chosen when the service is created and cannot be changed afterwards. Choose the region closest to the Neon database.

### Limitations of the free plan

- **Cold starts and background jobs.** Render stops a free web service after about 15 minutes without traffic. The first request after that is slow. Scheduled work in the API, such as budget creation, budget document delivery and payslip upload reminders, runs only while the service is awake, so it can be delayed or missed.
- **No persistent disk.** The container file system is cleared on every restart and deploy. Stored documents are kept under `/tmp/documents` and are lost when that happens.
- **Data protection keys are not retained.** The API keeps its data protection keys in `/tmp/data-protection-keys`. After a restart, values protected with the previous keys cannot be read, which includes recoverable document passwords saved in user settings. Users must set those passwords again.
- **Non-root container.** The container user cannot write under `/app`, which is why writable paths are set to `/tmp` through environment variables.
- **Unencrypted queue connection.** `KMLabs.Queueing` has no TLS option, so the API connects to CloudAMQP over the plain AMQP port (5672). The CloudAMQP plan must allow that port.

Moving to a paid Render plan with a persistent disk, mounted and referenced by `DataProtection__KeyPath` and `DocumentStorage__RootPath`, removes the storage and sleep limitations.
