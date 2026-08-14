import { useCallback, useRef, useState } from 'react';
import { AuthStartupRoute } from '../models/AuthStartupRoute';
import { biometricAuthService } from '../services/BiometricAuthService';

interface UseAuthStartupViewModelOptions {
  onSplashComplete: () => Promise<boolean>;
  skipStartup: boolean;
}

export interface AuthStartupViewModel {
  phase: 'splash' | 'biometric' | 'auth';
  initialRoute: AuthStartupRoute;
  completeSplash: () => Promise<void>;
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
    const restoredSession = await onSplashComplete();

    if (restoredSession) {
      return;
    }

    const [availability, biometricEnabled, hasAccountData] = await Promise.all([
      biometricAuthService.getAvailability(),
      biometricAuthService.isEnabled(),
      biometricAuthService.hasAccountData(),
    ]);

    if (availability.isAvailable && biometricEnabled) {
      setPhase('biometric');
      return;
    }

    if (biometricEnabled || hasAccountData) {
      setInitialRoute({ name: 'Login' });
    } else {
      setInitialRoute({ name: 'Welcome' });
    }
    setPhase('auth');
  }, [onSplashComplete]);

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
    continueWithPassword,
    continueToVerification,
  };
}
