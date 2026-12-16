import { useCallback, useRef, useState } from 'react';
import { useOnReconnect } from '../../../shared/connectivity/ConnectivityProvider';
import type { AppError } from '../../../shared/errors/AppError';
import { toAppError } from '../../../shared/errors/errors';
import { SECURE_OPERATION_TIMEOUT_MS, withAuthDeadline } from '../services/authLifecycle';
import { AuthStartupRoute } from '../models/AuthStartupRoute';
import { BiometricPreferenceReadError, biometricAuthService } from '../services/BiometricAuthService';
import { resolveAuthStartup } from '../services/resolveAuthStartup';
import { IntroPreferenceError, resolveIntroRoute } from '../services/introPreference';
import { introPreferenceStore } from '../services/IntroPreferenceStore';

interface UseAuthStartupViewModelOptions {
  onSplashComplete: () => Promise<boolean>;
  skipStartup: boolean;
  policyReady: boolean;
  prepareStartup: () => Promise<boolean>;
}

export interface AuthStartupViewModel {
  phase: 'splash' | 'biometric' | 'auth' | 'error';
  error?: AppError;
  showBiometricFailure: (error: unknown) => void;
  errorReason: 'connection' | 'secure-storage' | 'intro-storage';
  initialRoute: AuthStartupRoute;
  completeSplash: () => Promise<void>;
  retryStartup: () => void;
  continueWithPassword: () => void;
  continueToVerification: (route: AuthStartupRoute) => void;
}

export function useAuthStartupViewModel({ onSplashComplete, skipStartup, policyReady, prepareStartup }: UseAuthStartupViewModelOptions): AuthStartupViewModel {
  const [phase, setPhase] = useState<AuthStartupViewModel['phase']>(skipStartup ? 'auth' : 'splash');
  const [initialRoute, setInitialRoute] = useState<AuthStartupRoute>({ name: 'Welcome' });
  const [errorReason, setErrorReason] = useState<AuthStartupViewModel['errorReason']>('connection');
  const hasCompletedSplash = useRef(false);
  const [error, setError] = useState<AppError>();
  const biometricAttempt = useRef(false);

  const completeSplash = useCallback(async () => {
    if (!policyReady || hasCompletedSplash.current) {
      return;
    }

    hasCompletedSplash.current = true;
    setError(undefined);

    try {
      // Check persisted inactivity before an automatic biometric prompt is allowed.
      if (await prepareStartup()) {
        setInitialRoute({ name: 'Login' });
        setPhase('auth');
        return;
      }

      let biometricEnabled = false;
      const decision = await resolveAuthStartup({
        restoreSession: onSplashComplete,
        getAvailability: () => withAuthDeadline(biometricAuthService.getAvailability(), SECURE_OPERATION_TIMEOUT_MS),
        isBiometricEnabled: async () => {
          try {
            biometricEnabled = await withAuthDeadline(biometricAuthService.isEnabledForStartup(), SECURE_OPERATION_TIMEOUT_MS);
          } catch {
            throw new BiometricPreferenceReadError();
          }
          return biometricEnabled;
        },
        hasAccountData: () => withAuthDeadline(biometricAuthService.hasAccountData(), SECURE_OPERATION_TIMEOUT_MS),
      });

      if (decision === 'restored') {
        return;
      }

      if (decision === 'biometric') {
        biometricAttempt.current = true;
        setPhase('biometric');
        return;
      }

      const destination = decision === 'login' ? 'Login' : 'Welcome';
      const route = await resolveIntroRoute(destination, biometricEnabled, () => withAuthDeadline(introPreferenceStore.hasSeen(), SECURE_OPERATION_TIMEOUT_MS)
        .catch(() => { throw new IntroPreferenceError(); }));
      setInitialRoute(route);
      setPhase('auth');
    } catch (error) {
      setErrorReason(error instanceof BiometricPreferenceReadError ? 'secure-storage' : error instanceof IntroPreferenceError ? 'intro-storage' : 'connection');
      setError(error instanceof BiometricPreferenceReadError || error instanceof IntroPreferenceError ? undefined : toAppError(error));
      hasCompletedSplash.current = false;
      setPhase('error');
    }
  }, [onSplashComplete, policyReady, prepareStartup]);

  const retryStartup = useCallback(() => {
    setPhase('splash');
    void completeSplash();
  }, [completeSplash]);

  const showBiometricFailure = useCallback((reason: unknown) => {
    hasCompletedSplash.current = false;
    setErrorReason('connection');
    setError(toAppError(reason));
    setPhase('error');
  }, []);
  useOnReconnect(retryStartup, phase === 'error' && errorReason === 'connection' &&
    !biometricAttempt.current && error?.isConnectivity === true);

  const continueWithPassword = useCallback(() => {
    setInitialRoute({ name: 'Login' });
    setPhase('auth');
  }, []);

  const continueToVerification = useCallback((route: AuthStartupRoute) => {
    setInitialRoute(route);
    setPhase('auth');
  }, []);

  return {
    phase,
    errorReason,
    error,
    showBiometricFailure,
    initialRoute,
    completeSplash,
    retryStartup,
    continueWithPassword,
    continueToVerification,
  };
}
