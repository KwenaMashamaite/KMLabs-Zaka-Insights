import { useCallback, useRef, useState } from 'react';
import { AuthStartupRoute } from '../models/AuthStartupRoute';
import { BiometricPreferenceReadError, biometricAuthService } from '../services/BiometricAuthService';
import { resolveAuthStartup } from '../services/resolveAuthStartup';
import { IntroPreferenceError, resolveIntroRoute } from '../services/introPreference';
import { introPreferenceStore } from '../services/IntroPreferenceStore';

interface UseAuthStartupViewModelOptions {
  onSplashComplete: () => Promise<boolean>;
  skipStartup: boolean;
}

export interface AuthStartupViewModel {
  phase: 'splash' | 'biometric' | 'auth' | 'error';
  errorReason: 'connection' | 'secure-storage' | 'intro-storage';
  initialRoute: AuthStartupRoute;
  completeSplash: () => Promise<void>;
  retryStartup: () => void;
  continueWithPassword: () => void;
  continueToVerification: (route: AuthStartupRoute) => void;
}

export function useAuthStartupViewModel({ onSplashComplete, skipStartup }: UseAuthStartupViewModelOptions): AuthStartupViewModel {
  const [phase, setPhase] = useState<AuthStartupViewModel['phase']>(skipStartup ? 'auth' : 'splash');
  const [initialRoute, setInitialRoute] = useState<AuthStartupRoute>({ name: 'Welcome' });
  const [errorReason, setErrorReason] = useState<AuthStartupViewModel['errorReason']>('connection');
  const hasCompletedSplash = useRef(false);

  const completeSplash = useCallback(async () => {
    if (hasCompletedSplash.current) {
      return;
    }

    hasCompletedSplash.current = true;

    try {
      let biometricEnabled = false;
      const decision = await resolveAuthStartup({
        restoreSession: onSplashComplete,
        getAvailability: () => biometricAuthService.getAvailability(),
        isBiometricEnabled: async () => {
          biometricEnabled = await biometricAuthService.isEnabledForStartup();
          return biometricEnabled;
        },
        hasAccountData: () => biometricAuthService.hasAccountData(),
      });

      if (decision === 'restored') {
        return;
      }

      if (decision === 'biometric') {
        setPhase('biometric');
        return;
      }

      const destination = decision === 'login' ? 'Login' : 'Welcome';
      const route = await resolveIntroRoute(destination, biometricEnabled, () => introPreferenceStore.hasSeen());
      setInitialRoute(route);
      setPhase('auth');
    } catch (error) {
      setErrorReason(error instanceof BiometricPreferenceReadError ? 'secure-storage' : error instanceof IntroPreferenceError ? 'intro-storage' : 'connection');
      hasCompletedSplash.current = false;
      setPhase('error');
    }
  }, [onSplashComplete]);

  const retryStartup = useCallback(() => {
    setPhase('splash');
    void completeSplash();
  }, [completeSplash]);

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
    initialRoute,
    completeSplash,
    retryStartup,
    continueWithPassword,
    continueToVerification,
  };
}
