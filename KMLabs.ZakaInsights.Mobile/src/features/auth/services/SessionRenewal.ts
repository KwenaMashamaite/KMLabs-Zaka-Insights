import { AppError } from '../../../shared/errors/AppError';
import type { AuthSession } from '../models/AuthSession';
import { hasSessionExpired } from './authLifecycle';
import { isAuthProfile } from './restoreAuthSession';

const renewalWindowMs = 30_000;

interface SessionRenewalDependencies {
  refresh: (refreshToken: string) => Promise<AuthSession>;
  save: (session: AuthSession) => Promise<void>;
  onExpired: () => void;
  now: () => number;
}

function isDefinitiveRejection(error: unknown): boolean {
  return typeof error === 'object' && error !== null && 'statusCode' in error && error.statusCode === 401;
}

/**
 * One renewal per signed-in generation. Older clients remain usable across rotation, but
 * no request or renewal from a previous login can obtain the new account's access token.
 */
export class SessionRenewal {
  private active: AuthSession | null = null;
  private generation = 0;
  private acceptedOrigins = new Set<string>();
  private pending?: Promise<AuthSession>;
  private unsaved?: AuthSession;

  private readonly dependencies: SessionRenewalDependencies;

  public constructor(dependencies: SessionRenewalDependencies) { this.dependencies = dependencies; }

  public current(): AuthSession | null { return this.active; }

  public replace(session: AuthSession | null) {
    ++this.generation;
    this.active = session;
    this.pending = undefined;
    this.unsaved = undefined;
    this.acceptedOrigins.clear();
    if (session) this.acceptedOrigins.add(session.accessToken);
    return this.generation;
  }

  public isCurrent(generation: number): boolean { return generation === this.generation; }

  public updateProfile(profile: AuthSession['profile']) {
    if (this.active?.profile.id === profile.id) this.active = { ...this.active, profile };
  }

  public async retryPersistence(): Promise<void> {
    const unsaved = this.unsaved;
    if (!unsaved) return;
    this.unsaved = undefined;
    try {
      await this.dependencies.save(unsaved);
    } catch {
      if (this.active?.refreshToken === unsaved.refreshToken && !this.unsaved) this.unsaved = unsaved;
    }
  }

  public async access(origin: string, rejected?: string): Promise<string> {
    const active = this.active;
    if (!active || !this.acceptedOrigins.has(origin)) throw new AppError('cancelled');
    const now = this.dependencies.now();
    if (this.pending) return this.awaitRenewal(this.pending, active, rejected);
    if (active.refreshToken && (!active.refreshExpiresAt || hasSessionExpired(active.refreshExpiresAt, now))) {
      return this.expire();
    }

    const accessExpired = hasSessionExpired(active.expiresAt, now);
    const currentRejected = active.accessToken === rejected;
    // A delayed 401 from the previous bearer can reuse the replacement even
    // when the application's access-token lifetime itself is unusually short.
    if (rejected && !currentRejected && !accessExpired) return active.accessToken;
    const nearExpiry = Boolean(active.refreshToken && Date.parse(active.expiresAt) - now <= renewalWindowMs);
    if (!accessExpired && !currentRejected && !nearExpiry) return active.accessToken;
    if (!active.refreshToken) return this.expire();

    const generation = this.generation;
    const work = this.dependencies.refresh(active.refreshToken)
      .then(async (next) => {
        if (!this.isCurrent(generation)) throw new AppError('cancelled');
        const nowAfter = this.dependencies.now();
        if (!next.accessToken || !next.refreshToken || !next.refreshExpiresAt ||
            hasSessionExpired(next.expiresAt, nowAfter) || hasSessionExpired(next.refreshExpiresAt, nowAfter) ||
            !isAuthProfile(next.profile) || next.profile.id !== active.profile.id) throw new AppError('server');

        this.active = next;
        this.acceptedOrigins.add(next.accessToken);
        // A failed device write does not make the already-rotated old credential reusable.
        this.unsaved = next;
        await this.retryPersistence();
        if (!this.isCurrent(generation)) throw new AppError('cancelled');
        return next;
      })
      .catch((error: unknown) => {
        if (!this.isCurrent(generation)) throw new AppError('cancelled');
        if (isDefinitiveRejection(error)) return this.expire();
        throw error;
      })
      .finally(() => { if (this.pending === work) this.pending = undefined; });
    this.pending = work;
    return this.awaitRenewal(work, active, rejected);
  }

  private async awaitRenewal(work: Promise<AuthSession>, active: AuthSession, rejected?: string): Promise<string> {
    try {
      return (await work).accessToken;
    } catch (error) {
      // Only a proactive refresh may fall back to the still-valid bearer. A caller whose
      // response was already rejected must not replay with that same bearer.
      if (active.accessToken !== rejected && this.active === active &&
          !hasSessionExpired(active.expiresAt, this.dependencies.now())) return active.accessToken;
      throw error;
    }
  }

  private expire(): never {
    this.replace(null);
    this.dependencies.onExpired();
    throw new AppError('sessionExpired');
  }
}
