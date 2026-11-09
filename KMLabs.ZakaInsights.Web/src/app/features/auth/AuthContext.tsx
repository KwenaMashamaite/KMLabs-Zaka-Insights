import {
  createContext,
  type ReactNode,
  useContext,
  useEffect,
  useMemo,
  useState,
} from "react";

import {
  getStoredSession,
  storeSession,
  type StoredSession,
} from "../../api/apiClient";
import { authApi } from "./authApi";

interface AuthContextValue {
  readonly isLoading: boolean;
  readonly session: StoredSession | null;
  readonly setSession: (session: StoredSession) => void;
  readonly signOut: () => Promise<void>;
}

const AuthContext = createContext<AuthContextValue>({
  isLoading: true,
  session: null,
  setSession: () => undefined,
  signOut: async () => undefined,
});

export function AuthProvider({ children }: { readonly children: ReactNode }) {
  const [session, setSessionState] = useState<StoredSession | null>(null);
  const [isLoading, setIsLoading] = useState(true);

  useEffect(() => {
    let active = true;
    const restored = getStoredSession();
    if (!restored) {
      setIsLoading(false);
      return;
    }

    const expiresSoon =
      Date.parse(restored.expiresAt) - Date.now() < 5 * 60 * 1000;
    (expiresSoon
      ? authApi.refresh()
      : authApi.profile().then((profile) => ({ ...restored, profile }))
    )
      .then((current) => {
        if (active) {
          storeSession(current);
          setSessionState(current);
        }
      })
      .catch(() => storeSession(null))
      .finally(() => active && setIsLoading(false));

    return () => {
      active = false;
    };
  }, []);

  useEffect(() => {
    const sync = () => setSessionState(getStoredSession());
    window.addEventListener("zakainsights-session-changed", sync);
    return () =>
      window.removeEventListener("zakainsights-session-changed", sync);
  }, []);

  const setSession = (next: StoredSession) => {
    storeSession(next);
    setSessionState(next);
  };

  const value = useMemo<AuthContextValue>(
    () => ({
      isLoading,
      session,
      setSession,
      signOut: async () => {
        try {
          await authApi.logout();
        } finally {
          storeSession(null);
          setSessionState(null);
        }
      },
    }),
    [isLoading, session],
  );

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>;
}

export function useAuth() {
  return useContext(AuthContext);
}
