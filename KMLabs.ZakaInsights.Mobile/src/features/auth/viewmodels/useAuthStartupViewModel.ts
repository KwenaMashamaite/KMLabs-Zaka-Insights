import { useCallback, useRef, useState } from 'react';
import { AuthStartupRoute } from '../models/AuthStartupRoute';
import { biometricAuthService } from '../services/BiometricAuthService';
import { resolveAuthStartup } from '../services/resolveAuthStartup';

interface UseAuthStartupViewModelOptions {
  onSplashComplete: () => Promise<boolean>;
  skipStartup: boolean;
}

export interface AuthStartupViewModel {
  phase: 'splash' | 'biometric' | 'auth' | 'error';
  initialRoute: AuthStartupRoute;
  completeSplash: () => Promise<void>;
  retryStartup: () => void;
  continueWithPassword: () => void;
  continueToVerification: (route: AuthStartupRoute) => void;
}

export function useAuthStartupViewModel({ onSplashComplete, skipStartup }: UseAuthStartupViewModelOptions): AuthStartupViewModel {
  const [phase, setPhase] = useState<AuthStartupViewModel['phase']>(skipStartup ? 'auth' : 'splash');
  const [initialRoute, setInitialRoute] = useState<AuthStartupRoute>({ name: 'Welcome' });
  const hasCompletedSplash = useRef(false);

  const completeSplash = useCallback(async () => {
    if (hasCompletedSplash.current) {
      return;
    }

    hasCompletedSplash.current = true;

    try {
      const decision = await resolveAuthStartup({
        restoreSession: onSplashComplete,
        getAvailability: () => biometricAuthService.getAvailability(),
        isBiometricEnabled: () => biometricAuthService.isEnabled(),
        hasAccountData: () => biometricAuthService.hasAccountData(),
      });

      if (decision === 'restored') {
        return;
      }

      if (decision === 'biometric') {
        setPhase('biometric');
        return;
      }

      setInitialRoute(decision === 'login' ? { name: 'Login' } : { name: 'Welcome' });
      setPhase('auth');
    } catch {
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
    initialRoute,
    completeSplash,
    retryStartup,
    continueWithPassword,
    continueToVerification,
  };
}
