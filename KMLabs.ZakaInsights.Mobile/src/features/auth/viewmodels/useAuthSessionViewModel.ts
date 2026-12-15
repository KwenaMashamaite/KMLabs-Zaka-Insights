import { useCallback, useState } from 'react';
import { AuthTokenResponse } from '../models/AuthApiTypes';
import { AuthSession } from '../models/AuthSession';
import { biometricAuthService } from '../services/BiometricAuthService';
import { authTokenStore } from '../services/AuthTokenStore';
import { completeSignOut } from '../services/authCleanup';

export interface AuthSessionViewModel {
  session: AuthSession | null;
  isAuthenticated: boolean;
  showWelcomeAfterSignOut: boolean;
  completeSplash: () => Promise<boolean>;
  authenticate: (token: AuthTokenResponse) => Promise<void>;
  signOut: () => Promise<void>;
}

function toSession(token: AuthTokenResponse): AuthSession {
  return {
    accessToken: token.accessToken,
    expiresAt: token.expiresAt,
    profile: token.profile,
  };
}

export function useAuthSessionViewModel(): AuthSessionViewModel {
  const [session, setSession] = useState<AuthSession | null>(null);
  const [showWelcomeAfterSignOut, setShowWelcomeAfterSignOut] = useState(false);

  const completeSplash = useCallback(async () => {
    await authTokenStore.clear();
    return false;
  }, []);

  const authenticate = useCallback(async (token: AuthTokenResponse) => {
    const nextSession = toSession(token);
    setShowWelcomeAfterSignOut(false);
    setSession(nextSession);
  }, []);

  const signOut = useCallback(async () => {
    await completeSignOut(
      () => authTokenStore.clear(),
      () => biometricAuthService.clearAll(),
      () => {
        setShowWelcomeAfterSignOut(true);
        setSession(null);
      },
    );
  }, []);

  return {
    session,
    isAuthenticated: session !== null,
    showWelcomeAfterSignOut,
    completeSplash,
    authenticate,
    signOut,
  };
}
