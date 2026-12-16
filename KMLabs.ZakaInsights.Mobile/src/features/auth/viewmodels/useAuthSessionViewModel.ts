import { useCallback, useEffect, useRef, useState } from 'react';
import { AppState } from 'react-native';
import { useOnReconnect } from '../../../shared/connectivity/ConnectivityProvider';
import { AppError } from '../../../shared/errors/AppError';
import { toAppError } from '../../../shared/errors/errors';
import { sessionEvents } from '../../../shared/http/sessionEvents';
import type { AuthSessionActivator } from '../models/AuthApiTypes';
import type { AuthSession } from '../models/AuthSession';
import { biometricAuthService } from '../services/BiometricAuthService';
import { activateAuthenticatedSession } from '../services/activateAuthenticatedSession';
import { authTokenStore } from '../services/AuthTokenStore';
import { verifyAuthProfile } from '../services/AuthSessionRestorer';
import { authApiClient } from '../services/AuthApiClient';
import { finishDeletedAccount, runAuthCleanup } from '../services/authCleanup';
import { isAuthProfile } from '../services/restoreAuthSession';
import { SessionRenewal } from '../services/SessionRenewal';
import {
  LatestAuthOperation, RESUME_REVALIDATION_INTERVAL_MS, SECURE_OPERATION_TIMEOUT_MS,
  SESSION_VALIDATION_TIMEOUT_MS, hasSessionExpired, withAuthDeadline, withAuthNetworkDeadline,
} from '../services/authLifecycle';

export const SESSION_EXPIRED_NOTICE = 'Your session has ended. Please sign in again.';

export interface AuthSessionViewModel {
  session: AuthSession | null;
  isAuthenticated: boolean;
  showWelcomeAfterSignOut: boolean;
  signInNotice?: string;
  resumeError?: AppError;
  resumeBusy: boolean;
  retryResume: () => void;
  completeSplash: (biometricEmail?: string) => Promise<boolean>;
  authenticate: AuthSessionActivator;
  signOut: () => Promise<void>;
  finishAccountDeletion: () => Promise<void>;
  deletionNotice: { cleanupComplete: boolean } | null;
  dismissDeletionNotice: () => void;
  updateProfile: (profile: AuthSession['profile']) => void;
}

function validStoredSession(value: unknown): value is AuthSession {
  if (typeof value !== 'object' || value === null) return false;
  const stored = value as Partial<AuthSession>;
  return typeof stored.accessToken === 'string' && Boolean(stored.accessToken.trim()) &&
    typeof stored.expiresAt === 'string' && Number.isFinite(Date.parse(stored.expiresAt)) && isAuthProfile(stored.profile) &&
    (stored.refreshToken === undefined || typeof stored.refreshToken === 'string' && Boolean(stored.refreshToken.trim()) &&
      typeof stored.refreshExpiresAt === 'string' && Number.isFinite(Date.parse(stored.refreshExpiresAt)));
}

const cleanupSession = () => withAuthDeadline(authTokenStore.clear(), SECURE_OPERATION_TIMEOUT_MS);

export function useAuthSessionViewModel(): AuthSessionViewModel {
  const [deletionNotice, setDeletionNotice] = useState<{ cleanupComplete: boolean } | null>(null);
  const [session, setSession] = useState<AuthSession | null>(null);
  const [showWelcomeAfterSignOut, setShowWelcomeAfterSignOut] = useState(false);
  const [signInNotice, setSignInNotice] = useState<string>();
  const [resumeError, setResumeError] = useState<AppError>();
  const [resumeBusy, setResumeBusy] = useState(false);
  const [operations] = useState(() => new LatestAuthOperation());
  const lastValidatedAt = useRef(0);
  const resumeFlight = useRef<symbol | undefined>(undefined);
  const signingOut = useRef(false);

  const [renewal] = useState(() => new SessionRenewal({
    refresh: (token) => withAuthNetworkDeadline((signal) => authApiClient.refresh(token, signal), SESSION_VALIDATION_TIMEOUT_MS),
    save: (value) => withAuthDeadline(authTokenStore.write(value), SECURE_OPERATION_TIMEOUT_MS),
    now: Date.now,
    onExpired: () => {
      operations.cancel();
      resumeFlight.current = undefined;
      setResumeBusy(false);
      setResumeError(undefined);
      setSignInNotice(SESSION_EXPIRED_NOTICE);
      setSession(null);
      void cleanupSession().catch(() => undefined);
    },
  }));

  useEffect(() => {
    const unregister = sessionEvents.registerTokenProvider((origin, rejected) => renewal.access(origin, rejected));
    return () => { operations.cancel(); unregister(); };
  }, [operations, renewal]);

  const completeSplash = useCallback(async (biometricEmail?: string) => {
    const operation = operations.begin();
    try {
      const stored = await withAuthDeadline(authTokenStore.read(), SECURE_OPERATION_TIMEOUT_MS);
      if (!operation.isCurrent() || !stored) return false;
      if (!validStoredSession(stored)) {
        await cleanupSession();
        return false;
      }
      if (biometricEmail && stored.profile.email.toLowerCase() !== biometricEmail.trim().toLowerCase()) return false;

      renewal.replace(stored);
      const profile = await verifyAuthProfile(stored.accessToken, operation.signal);
      const active = renewal.current();
      if (!operation.isCurrent() || !active) return false;
      if (active.profile.id !== profile.id) throw new AppError('server');
      renewal.updateProfile(profile);
      lastValidatedAt.current = Date.now();
      setSignInNotice(undefined);
      setSession({ ...active, profile });
      return true;
    } catch (error) {
      const failure = toAppError(error);
      if (failure.kind === 'sessionExpired' || failure.kind === 'cancelled' || !operation.isCurrent()) return false;
      throw failure;
    }
  }, [operations, renewal]);

  const authenticate = useCallback<AuthSessionActivator>(async (token, beforeActivation) => {
    if (signingOut.current) throw new AppError('cancelled');
    operations.cancel();
    const generation = renewal.replace(null);
    if (!validStoredSession(token) || !token.refreshToken || !token.refreshExpiresAt || hasSessionExpired(token.refreshExpiresAt, Date.now())) {
      throw new AppError('server');
    }
    const next = { ...token };
    await activateAuthenticatedSession(next, {
      save: async (value) => {
        try {
          await withAuthDeadline(authTokenStore.write(value), SECURE_OPERATION_TIMEOUT_MS);
        } catch {
          throw new AppError('unexpected', { safeMessage: 'Your session could not be saved on this phone. Please try signing in again.' });
        }
        if (!renewal.isCurrent(generation)) throw new AppError('cancelled');
      },
      activate: (value) => {
        if (!renewal.isCurrent(generation)) throw new AppError('cancelled');
        renewal.replace(value);
        lastValidatedAt.current = Date.now();
        setSignInNotice(undefined);
        setResumeError(undefined);
        setShowWelcomeAfterSignOut(false);
        setSession(value);
      },
    }, beforeActivation);
  }, [operations, renewal]);

  const updateProfile = useCallback((profile: AuthSession['profile']) => {
    renewal.updateProfile(profile);
    setSession((shown) => {
      if (!shown || shown.profile.id !== profile.id) return shown;
      const previous = shown.profile;
      return previous.name === profile.name && previous.surname === profile.surname && previous.email === profile.email &&
        previous.emailVerified === profile.emailVerified ? shown : { ...shown, profile };
    });
  }, [renewal]);

  const validateResume = useCallback(async (force = false) => {
    const active = renewal.current();
    if (!active || resumeFlight.current || signingOut.current) return;
    const now = Date.now();
    if (!force && now - lastValidatedAt.current < RESUME_REVALIDATION_INTERVAL_MS && !hasSessionExpired(active.expiresAt, now)) return;

    const operation = operations.begin();
    const flight = Symbol();
    resumeFlight.current = flight;
    setResumeBusy(true);
    try {
      // Retry any secure-store write without replaying the already completed rotation.
      void renewal.retryPersistence();
      const profile = await verifyAuthProfile(active.accessToken, operation.signal);
      if (!operation.isCurrent()) return;
      if (renewal.current()?.profile.id !== profile.id) throw new AppError('server');
      updateProfile(profile);
      lastValidatedAt.current = Date.now();
      setResumeError(undefined);
    } catch (error) {
      if (!operation.isCurrent()) return;
      const failure = toAppError(error);
      if (failure.kind !== 'cancelled') setResumeError(failure);
    } finally {
      if (resumeFlight.current === flight) {
        resumeFlight.current = undefined;
        setResumeBusy(false);
      }
    }
  }, [operations, renewal, updateProfile]);

  const sessionAvailable = session !== null;
  useEffect(() => {
    if (!sessionAvailable) return;
    let previous = AppState.currentState;
    const listener = AppState.addEventListener('change', (next) => {
      const resumed = next === 'active' && previous !== 'active';
      previous = next;
      if (resumed) void validateResume();
    });
    return () => listener.remove();
  }, [sessionAvailable, validateResume]);

  const retryResume = useCallback(() => { void validateResume(true); }, [validateResume]);
  useOnReconnect(retryResume, Boolean(session && resumeError &&
    ['offline', 'network', 'timeout'].includes(resumeError.kind)));

  const signOut = useCallback(async () => {
    if (signingOut.current) return;
    signingOut.current = true;
    operations.cancel();
    resumeFlight.current = undefined;
    setResumeBusy(false);
    const refreshToken = renewal.current()?.refreshToken;
    renewal.replace(null);
    const revocation = refreshToken
      ? withAuthNetworkDeadline((signal) => authApiClient.logout(refreshToken, signal), SECURE_OPERATION_TIMEOUT_MS).catch(() => undefined)
      : Promise.resolve();
    try {
      await runAuthCleanup([
        cleanupSession,
        () => withAuthDeadline(biometricAuthService.clearAll(), SECURE_OPERATION_TIMEOUT_MS),
      ]);
      setShowWelcomeAfterSignOut(true);
      setSignInNotice(undefined);
      setResumeError(undefined);
      setSession(null);
    } finally {
      signingOut.current = false;
      await revocation;
    }
  }, [operations, renewal]);

  const finishAccountDeletion = useCallback(async () => {
    operations.cancel();
    renewal.replace(null);
    resumeFlight.current = undefined;
    setResumeBusy(false);
    const cleanupComplete = await finishDeletedAccount(cleanupSession,
      () => withAuthDeadline(biometricAuthService.clearAll(), SECURE_OPERATION_TIMEOUT_MS));
    setShowWelcomeAfterSignOut(true);
    setSignInNotice(undefined);
    setResumeError(undefined);
    setDeletionNotice({ cleanupComplete });
    setSession(null);
  }, [operations, renewal]);

  return {
    session, finishAccountDeletion, deletionNotice, dismissDeletionNotice: () => setDeletionNotice(null),
    isAuthenticated: session !== null, showWelcomeAfterSignOut, signInNotice,
    resumeError, resumeBusy, retryResume, completeSplash, authenticate, signOut, updateProfile,
  };
}
