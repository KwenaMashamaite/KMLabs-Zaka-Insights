# ZakaInsights on Render: Singapore standby

Singapore is the closest supported alternative to Frankfurt by straight-line distance from Johannesburg. This is a manually provisioned standby, not automatic failover. The Frankfurt Blueprints, services and URLs are unchanged.

## Provision

1. Once these files are on `master`, create a **new** Render Blueprint instance from that branch using `deploy/render/singapore-api.yaml`. Do not edit the path or region of the existing Frankfurt Blueprint. The new service is named `zakainsights-api-singapore`.
2. Set the API environment to match the live deployment where needed: private package access, Neon and audit connections, RabbitMQ, API integrations, authentication and any enabled providers. For application-level database encryption, match `DataEncryption__Enabled`, `DataEncryption__ActiveKeyId` and all needed `DataEncryption__Keys__<id>` entries. Reuse the **same** Data Protection PFX and export password for the shared PostgreSQL key ring; see the [decision log](../../DECISION-LOG.md#001-persist-the-api-data-protection-key-ring-in-postgresql). Do not generate new keys for the same database or store credentials in GitHub files. Keep disk retention disabled.
3. Create another **new** Blueprint instance using `deploy/render/singapore-web.yaml`. Set `ZakaInsightsApi__BaseUrl` to the exact public HTTPS origin assigned to the Singapore API. Then set the Singapore API's `Cors__AllowedOrigins__0` to the Singapore Web origin. Copy any additional live origin and authentication callback settings only if needed for the intended traffic. Free web services cannot receive private-network traffic, so Web uses the API's public HTTPS address.
4. Check `/health` for both new services, confirm the deployed commit, and test sign-in, data reads and protected report generation with a designated test account. Configure the active mail provider before testing delivery. Both services track `master`, use the existing build filters and deploy after GitHub checks pass.

## Cut over and roll back

- The standby API starts with email queue processing, budget queue processing, and scheduled budget and payslip jobs disabled. Keep these disabled during verification. At cutover, stop those jobs and consumers on the old API before enabling them on the new one. If Frankfurt is inaccessible, leave standby jobs disabled until you can verify they won't run in both places. If a Blueprint is later re-synced, it reapplies its declared standby values; account for that before relying on manual overrides.
- Switch clients only after verification. Web in Singapore already points at the Singapore API. A native build configured with Frankfurt's `onrender.com` URL continues to use it until rebuilt with the new URL; a stable hostname can instead be repointed separately.
- To roll back, restore routing and background processing to the previous region, with only one region processing jobs. Keep database encryption settings and the key ring intact.
- Free instance hours are shared by all free services in a Render workspace. Check [Render's free-tier limits](https://render.com/docs/free#monthly-usage-limits) before leaving both regions running.
