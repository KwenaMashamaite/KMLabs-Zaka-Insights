# Backend Instructions (KMLabs.ZakaInsights.Backend)

The [root AGENTS.md](../AGENTS.md) applies, including C# naming/formatting, testing, migrations, XML documentation, and the document parsing/generation standards. Check Web or Mobile instructions for cross-workspace contracts.

## Architecture and external interfaces

- Keep controllers thin: use the established routing, request/response contracts, validation and dependency registration. Domain behavior belongs in Application services, persistence and migrations in the owning DataAccess area, and cross-module contracts in the Contracts project. Follow the root AutoMapper and DTO rules.
- Verify ownership and permissions on the server for authenticated operations. Avoid compatibility breaks in serialized types, date and money semantics, API envelopes, file delivery and error contracts. Never trust caller-provided identifiers to establish access. Do not log sensitive financial records, credentials or protected documents.
- Keep long-running, integration and scheduled work cancellable and test deterministic timing, retries, duplicate delivery and side effects as applicable. Pass cancellation through to I/O. Use idempotency where a retry could repeat a write or notification.
- If changing assistant tools, reuse domain services, keep names unique and tool inputs precise, and enforce authorization and validity in the service, not only in a prompt. Verify permitted and denied paths end to end; do not introduce another application's assistant or permission model.

## Migrations and verification

- Follow the root instructions to generate EF migrations from the actual model using the correct context, migration project and startup project. Inspect generated metadata, operations and snapshot; verify the migration is discoverable for the intended context and no unintended model changes remain. Use disposable PostgreSQL for fresh and upgrade testing; SQLite model tests are not migration verification.
- From repo root: `dotnet build KMLabs.ZakaInsights.slnx --verbosity minimal`. Run focused application/data-access/API tests for the changed behavior, then `dotnet test KMLabs.ZakaInsights.slnx --no-restore --verbosity:minimal` when restored, following the root requirements. Document blocked or skipped cases.
