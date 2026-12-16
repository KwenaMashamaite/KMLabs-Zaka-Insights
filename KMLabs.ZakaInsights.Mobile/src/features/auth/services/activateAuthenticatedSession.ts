import type { AuthSession } from '../models/AuthSession';

interface AuthSessionActivation {
  save: (session: AuthSession) => Promise<void>;
  activate: (session: AuthSession) => void;
}

/** Saves the verified session, then waits for sign-in setup before showing the authenticated app. */
export async function activateAuthenticatedSession(
  session: AuthSession,
  dependencies: AuthSessionActivation,
  beforeActivation?: () => Promise<void>,
): Promise<void> {
  await dependencies.save(session);
  await beforeActivation?.();
  dependencies.activate(session);
}
