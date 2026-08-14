import { useCallback, useEffect, useRef, useState } from 'react';
import { AuthTokenResponse } from '../models/AuthApiTypes';
import { AuthSession } from '../models/AuthSession';
import { biometricAuthService } from '../services/BiometricAuthService';
import { authTokenStore } from '../services/AuthTokenStore';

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

function isSessionValid(session: AuthSession): boolean {
  const expiry = Date.parse(session.expiresAt);
  return Boolean(session.accessToken) && Number.isFinite(expiry) && expiry > Date.now();
}

export function useAuthSessionViewModel(): AuthSessionViewModel {
  const [session, setSession] = useState<AuthSession | null>(null);
  const [showWelcomeAfterSignOut, setShowWelcomeAfterSignOut] = useState(false);
  const restorePromise = useRef<Promise<AuthSession | null>>(Promise.resolve(null));

  useEffect(() => {
    restorePromise.current = (async () => {
      let storedSession: AuthSession | null;

      try {
        storedSession = await authTokenStore.read();
      } catch {
        return null;
      }

      if (!storedSession || isSessionValid(storedSession)) {
        return storedSession;
      }

      await authTokenStore.clear();
      return null;
    })();

    return () => {
      restorePromise.current = Promise.resolve(null);
    };
  }, []);

  const completeSplash = useCallback(async () => {
    const storedSession = await restorePromise.current;

    if (storedSession) {
      setSession(storedSession);
    }

    return storedSession !== null;
  }, []);

  const authenticate = useCallback(async (token: AuthTokenResponse) => {
    const nextSession = toSession(token);
    await authTokenStore.write(nextSession);
    setShowWelcomeAfterSignOut(false);
    setSession(nextSession);
  }, []);

  const signOut = useCallback(async () => {
    restorePromise.current = Promise.resolve(null);

    await Promise.all([
      authTokenStore.clear(),
      biometricAuthService.clearAll(),
    ]);

    setShowWelcomeAfterSignOut(true);
    setSession(null);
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
