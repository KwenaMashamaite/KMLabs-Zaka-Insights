import { useCallback, useEffect, useRef, useState } from 'react';
import { AppState } from 'react-native';
import { useOnReconnect } from '../../../shared/connectivity/ConnectivityProvider';
import { AppError } from '../../../shared/errors/AppError';
import { toAppError } from '../../../shared/errors/errors';
import { useInactivityTimeout } from '../../settings/viewmodels/useInactivityTimeout';
import { dueSessionEnd, hasUsableRefreshSession, validStoredSession, type SessionEndReason } from '../services/sessionInactivity';
import { sessionEvents } from '../../../shared/http/sessionEvents';
import type { AuthSessionActivator } from '../models/AuthApiTypes';
import type { AuthSession } from '../models/AuthSession';
import { biometricAuthService } from '../services/BiometricAuthService';
import { activateAuthenticatedSession } from '../services/activateAuthenticatedSession';
import { authTokenStore } from '../services/AuthTokenStore';
import { verifyAuthProfile } from '../services/AuthSessionRestorer';
import { authApiClient } from '../services/AuthApiClient';
import { finishDeletedAccount, runAuthCleanup } from '../services/authCleanup';
import { isDefinitiveRejection, SessionRenewal } from '../services/SessionRenewal';
import {
  LatestAuthOperation, RESUME_REVALIDATION_INTERVAL_MS, SECURE_OPERATION_TIMEOUT_MS,
  SESSION_VALIDATION_TIMEOUT_MS, hasSessionExpired, withAuthDeadline, withAuthNetworkDeadline,
} from '../services/authLifecycle';

export const SESSION_EXPIRED_NOTICE = 'Your session has ended. Please sign in again.';
export const INACTIVITY_NOTICE = 'You were signed out because the app was inactive. Sign in to continue.';

function endNotice(reason: SessionEndReason): string {
  return reason === 'inactivity' ? INACTIVITY_NOTICE : SESSION_EXPIRED_NOTICE;
}

export interface AuthSessionViewModel {
  session: AuthSession | null;
  isAuthenticated: boolean;
  showWelcomeAfterSignOut: boolean;
  signInNotice?: string;
  resumeError?: AppError;
  resumeBusy: boolean;
  retryResume: () => void;
  policyReady: boolean;
  prepareStartup: () => Promise<boolean>;
  recordInteraction: () => void;
  completeSplash: (biometricEmail?: string | null) => Promise<boolean>;
  authenticate: AuthSessionActivator;
  signOut: () => Promise<void>;
  finishAccountDeletion: () => Promise<void>;
  deletionNotice: { cleanupComplete: boolean } | null;
  dismissDeletionNotice: () => void;
  updateProfile: (profile: AuthSession['profile']) => void;
}

const cleanupSession = () => withAuthDeadline(authTokenStore.clear(), SECURE_OPERATION_TIMEOUT_MS);
const readSaved = () => withAuthDeadline(authTokenStore.readSnapshot(), SECURE_OPERATION_TIMEOUT_MS);
const resetBiometricRecovery = async () => {
  biometricAuthService.clearPendingCredential();
  await withAuthDeadline(biometricAuthService.clearCredential(), SECURE_OPERATION_TIMEOUT_MS);
};
const revokeSession = (refreshToken?: string) => refreshToken
  ? withAuthNetworkDeadline((signal) => authApiClient.logout(refreshToken, signal), SECURE_OPERATION_TIMEOUT_MS).catch(() => undefined)
  : Promise.resolve();

export function useAuthSessionViewModel(
  onSessionEnded: (reason: SessionEndReason, accountId: string) => void,
): AuthSessionViewModel {
  const { seconds, ready: policyReady } = useInactivityTimeout();
  const schedule = useRef(() => undefined as void);
  const selectedTimeout = useRef(seconds);
  selectedTimeout.current = seconds;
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
  const ending = useRef<Promise<void>>(Promise.resolve());

  const [renewal] = useState(() => new SessionRenewal({
    refresh: (token) => withAuthNetworkDeadline((signal) => authApiClient.refresh(token, signal), SESSION_VALIDATION_TIMEOUT_MS),
    save: (value) => withAuthDeadline(authTokenStore.write(value), SECURE_OPERATION_TIMEOUT_MS),
    now: Date.now,
    canStartRenewal: () => AppState.currentState !== 'background' && AppState.currentState !== 'inactive',
    onDeadlineChanged: () => schedule.current(),
    onExpired: (reason, active, pendingRotation) => {
      onSessionEnded(reason, active.profile.id);
      operations.cancel();
      resumeFlight.current = undefined;
      setResumeBusy(false);
      setResumeError(undefined);
      setSignInNotice(endNotice(reason));
      setSession(null);
      const end = async () => {
        let latest = active;
        let rejected = false;
        if (pendingRotation) {
          try { latest = await pendingRotation; }
          catch (error) { rejected = isDefinitiveRejection(error); }
        }
        if (reason === 'inactivity' && !rejected && hasUsableRefreshSession(latest, Date.now()) &&
            await withAuthDeadline(biometricAuthService.isEnabledForStartup(), SECURE_OPERATION_TIMEOUT_MS)) {
          await withAuthDeadline(authTokenStore.lock(latest), SECURE_OPERATION_TIMEOUT_MS);
          return;
        }
        await withAuthDeadline(authTokenStore.end(reason), SECURE_OPERATION_TIMEOUT_MS);
        void revokeSession(latest.refreshToken);
        await resetBiometricRecovery();
      };
      ending.current = end();
      // Startup awaits and reports a secure-storage failure; avoid a floating rejection
      // while the navigation tree replaces the protected screens.
      void ending.current.catch(() => undefined);
    },
  }));

  useEffect(() => {
    const unregister = sessionEvents.registerTokenProvider((origin, rejected) => renewal.access(origin, rejected));
    return () => { operations.cancel(); unregister(); };
  }, [operations, renewal]);

  useEffect(() => {
    if (policyReady) renewal.setInactivityTimeout(seconds);
  }, [policyReady, seconds, renewal]);

  const prepareStartup = useCallback(async () => {
    const operation = operations.begin();
    await ending.current;
    const { session: stored, reason } = await readSaved();
    if (!operation.isCurrent()) return true;
    if (reason) {

      setSignInNotice(endNotice(reason));
    }
    const enrolled = await withAuthDeadline(biometricAuthService.isEnabledForStartup(), SECURE_OPERATION_TIMEOUT_MS);
    if (!operation.isCurrent()) return true;
    if (enrolled && hasUsableRefreshSession(stored, Date.now()) && reason !== 'sessionEnded') {
      return false; // Require native authentication before accessing stored credentials.
    }
    if (enrolled) await resetBiometricRecovery();
    if (reason || enrolled) {
      if (stored && operation.isCurrent()) await withAuthDeadline(authTokenStore.end('sessionEnded'), SECURE_OPERATION_TIMEOUT_MS);
      return true;
    }
    if (stored && validStoredSession(stored) && dueSessionEnd(stored, selectedTimeout.current, Date.now())) {
      renewal.setInactivityTimeout(selectedTimeout.current);
      renewal.replace(stored);
      renewal.enforceDeadline();
      return true;
    }
    return false;
  }, [operations, renewal]);

  const recordInteraction = useCallback(() => renewal.recordInteraction(), [renewal]);

  const completeSplash = useCallback(async (biometricEmail?: string | null) => {
    const operation = operations.begin();
    try {
      await ending.current;
      const { session: stored, reason } = await readSaved();
      if (!operation.isCurrent()) return false;
      if (biometricEmail !== undefined) {
        const expireRecovery = async () => {
          if (!operation.isCurrent()) throw new AppError('cancelled');
          await withAuthDeadline(authTokenStore.end('sessionEnded'), SECURE_OPERATION_TIMEOUT_MS);
          await resetBiometricRecovery();
          if (!operation.isCurrent()) throw new AppError('cancelled');
          setSignInNotice(SESSION_EXPIRED_NOTICE);
          throw new AppError('sessionExpired');
        };
        if (!biometricEmail || !hasUsableRefreshSession(stored, Date.now()) || reason === 'sessionEnded' ||
            stored.profile.email.toLowerCase() !== biometricEmail.trim().toLowerCase()) {
          return await expireRecovery();
        }
        let fresh: AuthSession;
        try {
          // Validate the secure refresh session with the server without exposing
          // an access token to the normal request path while the app is locked.
          fresh = await withAuthNetworkDeadline(
            (signal) => authApiClient.refresh(stored.refreshToken, signal),
            SESSION_VALIDATION_TIMEOUT_MS, operation.signal,
          );
        } catch (failure) {
          if (isDefinitiveRejection(failure)) return await expireRecovery();
          throw failure;
        }
        if (!operation.isCurrent()) throw new AppError('cancelled');
        if (!hasUsableRefreshSession(fresh, Date.now()) || hasSessionExpired(fresh.expiresAt, Date.now()) ||
            fresh.profile.id !== stored.profile.id) throw new AppError('server');
        const next = { ...fresh, lastInteractionAt: Date.now() };
        await withAuthDeadline(authTokenStore.write(next), SECURE_OPERATION_TIMEOUT_MS);
        if (!operation.isCurrent()) throw new AppError('cancelled');
        renewal.setInactivityTimeout(selectedTimeout.current);
        renewal.replace(next);
        lastValidatedAt.current = Date.now();
        setSignInNotice(undefined);
        setResumeError(undefined);
        setSession(next);
        return true;
      }
      if (!stored || reason) return false;
      if (!validStoredSession(stored)) {
        await cleanupSession();
        return false;
      }

      renewal.setInactivityTimeout(selectedTimeout.current);
      renewal.replace(stored);
      if (renewal.enforceDeadline()) return false;
      const profile = await verifyAuthProfile(stored.accessToken, operation.signal);
      const active = renewal.current();
      if (!operation.isCurrent() || !active) return false;
      if (renewal.enforceDeadline()) return false;
      if (active.profile.id !== profile.id) throw new AppError('server');
      renewal.updateProfile(profile);
      lastValidatedAt.current = Date.now();
      setSignInNotice(undefined);
      setSession({ ...active, profile });
      return true;
    } catch (error) {
      const failure = toAppError(error);
      if (biometricEmail !== undefined) throw failure;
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
    const next = { ...token, lastInteractionAt: Date.now() };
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
        renewal.setInactivityTimeout(selectedTimeout.current);
        renewal.replace(value);
        if (renewal.enforceDeadline()) return;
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
    if (renewal.enforceDeadline()) return;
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
      if (!operation.isCurrent() || renewal.enforceDeadline()) return;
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

  useEffect(() => {
    let endTimer: ReturnType<typeof setTimeout> | undefined;
    let renewalTimer: ReturnType<typeof setTimeout> | undefined;
    const cancelTimers = () => { clearTimeout(endTimer); clearTimeout(renewalTimer); };
    schedule.current = () => {
      cancelTimers();
      const deadlines = renewal.deadlines();
      if (!deadlines) return;
      const now = Date.now();
      endTimer = setTimeout(() => { renewal.enforceDeadline(); }, Math.max(0, deadlines.endAt - now));
      if (deadlines.renewAt !== null && deadlines.renewAt > now) {
        renewalTimer = setTimeout(() => {
          if (renewal.enforceDeadline() || AppState.currentState !== 'active') return;
          void validateResume(true);
        }, deadlines.renewAt - now);
      }
    };
    if (policyReady) schedule.current();
    return () => { cancelTimers(); schedule.current = () => undefined; };
  }, [policyReady, renewal, validateResume]);

  useEffect(() => {
    if (!policyReady) return;
    let previous = AppState.currentState;
    const listener = AppState.addEventListener('change', (next) => {
      const resumed = next === 'active' && previous !== 'active';
      previous = next;
      if (!resumed) return;
      // OS suspension may have delayed both timers, so check elapsed time first.
      if (!renewal.enforceDeadline()) {
        schedule.current();
        void validateResume();
      }
    });
    return () => listener.remove();
  }, [policyReady, renewal, validateResume]);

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
    const revocation = revokeSession(refreshToken);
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
    resumeError, resumeBusy, retryResume, policyReady, prepareStartup, recordInteraction, completeSplash, authenticate, signOut, updateProfile,
  };
}
