import { useCallback, useState } from 'react';
import type { AuthSessionActivator, AuthTokenResponse } from '../models/AuthApiTypes';
import { AuthSession } from '../models/AuthSession';
import { biometricAuthService } from '../services/BiometricAuthService';
import { activateAuthenticatedSession } from '../services/activateAuthenticatedSession';
import { authTokenStore } from '../services/AuthTokenStore';
import { restoreSavedSession } from '../services/AuthSessionRestorer';
import { AuthApiError } from '../services/AuthApiClient';
import { completeSignOut, finishDeletedAccount } from '../services/authCleanup';

export interface AuthSessionViewModel {
  session: AuthSession | null;
  isAuthenticated: boolean;
  showWelcomeAfterSignOut: boolean;
  completeSplash: () => Promise<boolean>;
  authenticate: AuthSessionActivator;
  signOut: () => Promise<void>;
  finishAccountDeletion: () => Promise<void>;
  deletionNotice: { cleanupComplete: boolean } | null;
  dismissDeletionNotice: () => void;
  updateProfile: (profile: AuthSession['profile']) => void;
}

function toSession(token: AuthTokenResponse): AuthSession {
  return {
    accessToken: token.accessToken,
    expiresAt: token.expiresAt,
    profile: token.profile,
  };
}

export function useAuthSessionViewModel(): AuthSessionViewModel {
  const [deletionNotice, setDeletionNotice] = useState<{ cleanupComplete: boolean } | null>(null);
  const [session, setSession] = useState<AuthSession | null>(null);
  const [showWelcomeAfterSignOut, setShowWelcomeAfterSignOut] = useState(false);

  const completeSplash = useCallback(async () => {
    const restored = await restoreSavedSession();

    if (restored) {
      setSession(restored);
      return true;
    }

    return false;
  }, []);

  const authenticate = useCallback<AuthSessionActivator>(async (token, beforeActivation) => {
    await activateAuthenticatedSession(toSession(token), {
      save: async (nextSession) => {
        try {
          await authTokenStore.write(nextSession);
        } catch {
          throw new AuthApiError('Your session could not be saved on this phone. Please try signing in again.', 0);
        }
      },
      activate: (nextSession) => {
        setShowWelcomeAfterSignOut(false);
        setSession(nextSession);
      },
    }, beforeActivation);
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

  const finishAccountDeletion = useCallback(async () => {
    const cleanupComplete = await finishDeletedAccount(
      () => authTokenStore.clear(), () => biometricAuthService.clearAll(),
    );
    setShowWelcomeAfterSignOut(true);
    setDeletionNotice({ cleanupComplete });
    setSession(null);
  }, []);

  return {
    session,
    finishAccountDeletion,
    deletionNotice,
    dismissDeletionNotice: () => setDeletionNotice(null),
    isAuthenticated: session !== null,
    showWelcomeAfterSignOut,
    completeSplash,
    authenticate,
    signOut,
    updateProfile: (profile) => setSession((active) => active?.profile.id === profile.id ? { ...active, profile } : active),
  };
}
