import { hasSessionExpired } from './authLifecycle';
import { isAuthProfile } from './restoreAuthSession';
import type { AuthSession } from '../models/AuthSession';
import type { InactivityTimeoutSeconds } from '../../settings/viewmodels/inactivityTimeout';

export type SessionEndReason = 'inactivity' | 'sessionEnded';

const date = (value: string | undefined): number => value ? Date.parse(value) : NaN;

export function sessionDeadlines(session: AuthSession, timeout: InactivityTimeoutSeconds, now: number) {
  const last = session.lastInteractionAt;
  const accessAt = date(session.expiresAt);
  // Unlike a fresh sign-in, a legacy restore or a backward calendar shift has no
  // reliable clock anchor. Never start a fresh inactivity period during startup.
  if (typeof last !== 'number' || !Number.isFinite(last) || last < 0 || last > now || !Number.isFinite(accessAt)) {
    return { endAt: now, endReason: 'sessionEnded' as const, renewAt: null };
  }

  const idleAt = last + timeout * 1_000;
  const refreshAt = date(session.refreshExpiresAt);
  const canRenew = Boolean(session.refreshToken) && Number.isFinite(refreshAt);
  const credentialAt = canRenew ? refreshAt : accessAt;
  return {
    endAt: Math.min(idleAt, credentialAt),
    endReason: idleAt <= credentialAt ? 'inactivity' as const : 'sessionEnded' as const,
    renewAt: canRenew && accessAt < Math.min(idleAt, credentialAt) ? accessAt : null,
  };
}

export function dueSessionEnd(session: AuthSession, timeout: InactivityTimeoutSeconds, now: number): SessionEndReason | undefined {
  const deadline = sessionDeadlines(session, timeout, now);
  return deadline.endAt <= now ? deadline.endReason : undefined;
}

export function validStoredSession(value: unknown): value is AuthSession {
  if (typeof value !== 'object' || value === null) return false;
  const stored = value as Partial<AuthSession>;
  return typeof stored.accessToken === 'string' && Boolean(stored.accessToken.trim()) &&
    typeof stored.expiresAt === 'string' && Number.isFinite(Date.parse(stored.expiresAt)) && isAuthProfile(stored.profile) &&
    (stored.refreshToken === undefined || typeof stored.refreshToken === 'string' && Boolean(stored.refreshToken.trim()) &&
      typeof stored.refreshExpiresAt === 'string' && Number.isFinite(Date.parse(stored.refreshExpiresAt)));
}

export function hasUsableRefreshSession(value: unknown, now: number): value is AuthSession & { refreshToken: string } {
  return validStoredSession(value) && Boolean(value.refreshToken && value.refreshExpiresAt &&
    !hasSessionExpired(value.refreshExpiresAt, now));
}
