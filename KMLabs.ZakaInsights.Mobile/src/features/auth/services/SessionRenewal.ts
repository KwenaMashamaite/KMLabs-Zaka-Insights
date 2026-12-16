import { AppError } from '../../../shared/errors/AppError';
import type { AuthSession } from '../models/AuthSession';
import { hasSessionExpired } from './authLifecycle';
import { isAuthProfile } from './restoreAuthSession';
import { dueSessionEnd, sessionDeadlines, type SessionEndReason } from './sessionInactivity';
import { defaultInactivityTimeout, type InactivityTimeoutSeconds } from '../../settings/viewmodels/inactivityTimeout';

const renewalWindowMs = 30_000;

interface SessionRenewalDependencies {
  refresh: (refreshToken: string) => Promise<AuthSession>;
  save: (session: AuthSession) => Promise<void>;
  onExpired: (reason: SessionEndReason, session: AuthSession, pendingRotation?: Promise<AuthSession>) => void;
  onDeadlineChanged?: () => void;
  canStartRenewal?: () => boolean;
  now: () => number;
}

export function isDefinitiveRejection(error: unknown): boolean {
  return typeof error === 'object' && error !== null && 'statusCode' in error && error.statusCode === 401;
}

/**
 * One renewal per signed-in generation. Older clients remain usable across rotation, but
 * no request or renewal from a previous login can obtain the new account's access token.
 */
export class SessionRenewal {
  private active: AuthSession | null = null;
  private generation = 0;
  private lockedGeneration?: number;
  private acceptedOrigins = new Set<string>();
  private pending?: Promise<AuthSession>;
  private persisting?: Promise<void>;
  private unsaved?: AuthSession;
  private timeout: InactivityTimeoutSeconds = defaultInactivityTimeout;

  private readonly dependencies: SessionRenewalDependencies;

  public constructor(dependencies: SessionRenewalDependencies) { this.dependencies = dependencies; }

  public current(): AuthSession | null { return this.active; }

  public setInactivityTimeout(seconds: InactivityTimeoutSeconds) {
    if (this.timeout === seconds) return;
    this.timeout = seconds;
    if (!this.enforceDeadline()) this.dependencies.onDeadlineChanged?.();
  }

  public replace(session: AuthSession | null) {
    ++this.generation;
    this.lockedGeneration = undefined;
    this.active = session;
    this.pending = undefined;
    this.persisting = undefined;
    this.unsaved = undefined;
    this.acceptedOrigins.clear();
    if (session) this.acceptedOrigins.add(session.accessToken);
    this.dependencies.onDeadlineChanged?.();
    return this.generation;
  }

  public isCurrent(generation: number): boolean { return generation === this.generation; }

  public deadlines() {
    return this.active ? sessionDeadlines(this.active, this.timeout, this.dependencies.now()) : null;
  }

  public enforceDeadline(): SessionEndReason | undefined {
    const active = this.active;
    if (!active) return undefined;
    const reason = dueSessionEnd(active, this.timeout, this.dependencies.now());
    if (reason) this.end(reason);
    return reason;
  }

  /** The only post-sign-in operation allowed to extend the inactivity deadline. */
  public recordInteraction(): void {
    const now = this.dependencies.now();
    const active = this.active;
    if (!active || this.enforceDeadline() || active.lastInteractionAt === now) return;
    this.active = { ...active, lastInteractionAt: now };
    this.unsaved = this.active;
    void this.retryPersistence();
    this.dependencies.onDeadlineChanged?.();
  }

  public updateProfile(profile: AuthSession['profile']) {
    if (this.active?.profile.id === profile.id) this.active = { ...this.active, profile };
  }

  /** One serialized write at a time; touch bursts coalesce to their latest timestamp. */
  public retryPersistence(): Promise<void> {
    if (this.persisting) return this.persisting;
    if (!this.unsaved) return Promise.resolve();
    const generation = this.generation;
    let failed = false;
    const flush = async () => {
      while (this.isCurrent(generation) && this.unsaved) {
        const value = this.unsaved;
        this.unsaved = undefined;
        try {
          await this.dependencies.save(value);
        } catch {
          failed = true;
          if (this.isCurrent(generation)) this.unsaved ??= value;
          return;
        }
      }
    };
    const pending = Promise.resolve().then(flush).finally(() => {
      if (this.persisting !== pending) return;
      this.persisting = undefined;
      if (!failed && this.unsaved && this.isCurrent(generation)) return this.retryPersistence();
    });
    this.persisting = pending;
    return pending;
  }

  public async access(origin: string, rejected?: string): Promise<string> {
    const active = this.active;
    if (!active || !this.acceptedOrigins.has(origin)) throw new AppError('cancelled');
    if (this.enforceDeadline()) throw new AppError('sessionExpired');
    const now = this.dependencies.now();
    const currentRejected = active.accessToken === rejected;
    if (this.pending) return this.awaitRenewal(this.pending, active, rejected);

    const accessExpired = hasSessionExpired(active.expiresAt, now);
    // A delayed 401 from the previous bearer does not consume the replacement.
    if (rejected && !currentRejected && !accessExpired) return active.accessToken;
    const canStart = this.dependencies.canStartRenewal?.() !== false;
    const nearExpiry = canStart && Boolean(active.refreshToken && Date.parse(active.expiresAt) - now <= renewalWindowMs);
    if (!accessExpired && !currentRejected && !nearExpiry) return active.accessToken;
    if (!active.refreshToken) return this.expire('sessionEnded');
    if (!canStart) throw new AppError('cancelled');

    const generation = this.generation;
    const work = this.dependencies.refresh(active.refreshToken)
      .then(async (next) => {
        if (this.isCurrent(generation)) this.enforceDeadline();
        if (!this.isCurrent(generation) && this.lockedGeneration !== generation) throw new AppError('cancelled');
        const nowAfter = this.dependencies.now();
        if (!next.accessToken || !next.refreshToken || !next.refreshExpiresAt ||
            hasSessionExpired(next.expiresAt, nowAfter) || hasSessionExpired(next.refreshExpiresAt, nowAfter) ||
            !isAuthProfile(next.profile) || next.profile.id !== active.profile.id) throw new AppError('server');

        const renewed = { ...next, lastInteractionAt: this.active?.lastInteractionAt ?? active.lastInteractionAt };
        // A rotation already sent before the inactivity lock can replace the saved
        // recovery credential, but must never expose a bearer to an unlocked caller.
        if (this.lockedGeneration === generation) return renewed;
        this.active = renewed;
        this.acceptedOrigins.add(renewed.accessToken);
        this.unsaved = renewed;
        this.dependencies.onDeadlineChanged?.();
        await this.retryPersistence();
        if (!this.isCurrent(generation)) throw new AppError('cancelled');
        if (this.enforceDeadline()) throw new AppError('sessionExpired');
        return renewed;
      })
      .catch((error: unknown) => {
        if (error instanceof AppError && error.kind === 'sessionExpired') throw error;
        if (this.lockedGeneration === generation) throw error;
        if (!this.isCurrent(generation)) throw new AppError('cancelled');
        if (isDefinitiveRejection(error)) return this.expire('sessionEnded');
        if (this.enforceDeadline()) throw new AppError('sessionExpired');
        throw error;
      })
      .finally(() => { if (this.pending === work) this.pending = undefined; });
    this.pending = work;
    return this.awaitRenewal(work, active, rejected);
  }

  private async awaitRenewal(work: Promise<AuthSession>, active: AuthSession, rejected?: string): Promise<string> {
    const generation = this.generation;
    try {
      const result = await work;
      if (!this.isCurrent(generation)) throw new AppError('cancelled');
      if (this.enforceDeadline()) throw new AppError('sessionExpired');
      return result.accessToken;
    } catch (error) {
      if (this.lockedGeneration === generation) throw new AppError('sessionExpired');
      // Only a proactive refresh may fall back to the still-valid bearer. A caller whose
      // response was already rejected must not replay with that same bearer.
      if (this.isCurrent(generation) && active.accessToken !== rejected && this.active?.accessToken === active.accessToken &&
          !hasSessionExpired(active.expiresAt, this.dependencies.now()) && !this.enforceDeadline()) return active.accessToken;
      throw error;
    }
  }

  private end(reason: SessionEndReason): void {
    if (!this.active) return;
    const active = this.active;
    const pendingRotation = reason === 'inactivity' ? this.pending : undefined;
    const generation = this.generation;
    this.replace(null);
    if (pendingRotation) this.lockedGeneration = generation;
    this.dependencies.onExpired(reason, active, pendingRotation);
  }

  private expire(reason: SessionEndReason): never {
    this.end(reason);
    throw new AppError('sessionExpired');
  }
}
