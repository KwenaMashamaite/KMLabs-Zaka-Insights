# Mobile session and failure recovery (#366)

## Coverage and contracts

| Entry point / surface | Treatment |
| --- | --- |
| Password sign-in, email verification, Google sign-in/registration and sign-in OTP | Use the native credential-producing auth routes. Store access and refresh credentials and their expiries in SecureStore. Public retries require a deliberate user action. Verification and recovery requests discard late completions. |
| Splash, restoring after process restart, biometric startup, device lock and foreground resume | Bound validation and distinguish recoverable transport failures from definitive session rejection. Retry recoverable validation without clearing credentials. Legacy access-only sessions are usable while valid; after expiry they require a one-time sign-in to obtain a refresh session. |
| Authenticated JSON, binary PDF/download, streaming Chat, voice transcription and multipart imports | Use the common token provider. Renew ahead of expiry or once after a server rejection. Share an in-flight renewal. A safe GET may retry once; a failed write or non-replayable body is never resubmitted automatically. Cancellation doesn’t produce a failure notice. |
| Home, account and ledger lists/summary/categories/splits/rules, budgets, savings, insights, salary/benefits, reports, loans, settings and access tokens | Shared load boundaries distinguish failed initial reads from a successfully empty response. Retain existing data during a failed refresh; reconnect runs safe active reads only. Mutation failures keep valid drafts and avoid optimistic success copy. |
| Documents, salary and statement PDF previews | Distinguish missing/forbidden documents from unavailable servers, expired sessions and offline recovery. Retain the loaded PDF or password entry where available. |
| Chat and uploads | Retain input and attachments after a failed attempt where safe; preserve exact per-file outcomes or the previous stream state. Never automatically repeat an import, transcription, chat message or approval. |
| Registration, password recovery, verification and profile mutation feedback | Keep actionable business error guidance. Offline, timeout, rate limit and server faults are not shown as incorrect credentials or an empty response. |

The existing Web authentication contract is unchanged. The new native endpoints require the Backend version with the Auth database migration before the new Mobile build is installed. Mobile requires a fresh native Android build for the Expo connectivity module. No live data or credentials are required for local test fixtures.

## Owner device QA

- Sign in by password and verify available email/OTP, Google and biometric paths. With a short-lived test bearer, keep a populated page open until expiry, then refresh. Verify the same authenticated page and filters remain.
- Restart the process with a valid refresh session, resume after device lock, and repeat after disconnecting. An offline or timed-out refresh must show useful retry/reconnect guidance, not erase the session.
- Revoke or expire the test refresh session, then retry a protected read. Confirm one clear sign-in explanation and that Chat, uploads and account data are no longer reachable without signing in.
- In Light and Dark, exercise a failed first load, a failed refresh with retained data, a cancelled request and a forbidden item. Check narrow/large-text layouts and retry progress. Test Chat/voice, a protected PDF and a multi-file upload without accidentally replaying writes.
