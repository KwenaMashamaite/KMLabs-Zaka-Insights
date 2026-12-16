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
