import type { AuthProfile } from '../models/AuthApiTypes';
import type { AuthSession } from '../models/AuthSession';

export interface SessionRestorationDependencies {
  read: () => Promise<AuthSession | null>;
  clear: () => Promise<void>;
  verify: (accessToken: string) => Promise<AuthProfile | null>;
  now: () => number;
}

export function isAuthProfile(value: unknown): value is AuthProfile {
  if (typeof value !== 'object' || value === null) {
    return false;
  }

  const profile = value as Partial<AuthProfile>;
  return typeof profile.id === 'string' && profile.id.length > 0 &&
    typeof profile.name === 'string' &&
    typeof profile.surname === 'string' &&
    typeof profile.email === 'string' &&
    typeof profile.emailVerified === 'boolean';
}

function isUsableSession(value: unknown, now: number): value is AuthSession {
  if (typeof value !== 'object' || value === null) {
    return false;
  }

  const session = value as Partial<AuthSession>;
  return typeof session.accessToken === 'string' && session.accessToken.trim().length > 0 &&
    typeof session.expiresAt === 'string' && Number.isFinite(Date.parse(session.expiresAt)) &&
    Date.parse(session.expiresAt) > now && isAuthProfile(session.profile);
}

/** Restores only a locally unexpired session accepted by the server. Verification failures preserve it for retry. */
export async function restoreAuthSession(dependencies: SessionRestorationDependencies): Promise<AuthSession | null> {
  const saved = await dependencies.read();

  if (saved === null) {
    return null;
  }

  if (!isUsableSession(saved, dependencies.now())) {
    await dependencies.clear();
    return null;
  }

  const profile = await dependencies.verify(saved.accessToken);

  if (profile === null) {
    await dependencies.clear();
    return null;
  }

  if (!isAuthProfile(profile)) {
    throw new Error('The session could not be verified.');
  }

  if (profile.id !== saved.profile.id) {
    await dependencies.clear();
    return null;
  }

  return { ...saved, profile };
}
