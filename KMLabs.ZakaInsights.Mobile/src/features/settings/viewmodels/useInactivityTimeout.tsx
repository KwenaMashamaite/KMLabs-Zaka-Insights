import { createContext, type ReactNode, useCallback, useContext, useEffect, useMemo, useRef, useState } from 'react';
import * as SecureStore from 'expo-secure-store';
import { defaultInactivityTimeout, inactivityTimeoutOptions, parseInactivityTimeout, type InactivityTimeoutSeconds } from './inactivityTimeout';

const preferenceKey = 'zaka-insights.settings.inactivity-seconds';
const readDeadlineMs = 2_500;

interface InactivityTimeoutPreference {
  seconds: InactivityTimeoutSeconds;
  ready: boolean;
  setSeconds: (seconds: InactivityTimeoutSeconds) => Promise<void>;
}

const InactivityTimeoutContext = createContext<InactivityTimeoutPreference | null>(null);

/** Mobile-only preference retained separately from credentials and user data. */
export function InactivityTimeoutProvider({ children }: { children: ReactNode }) {
  const [seconds, update] = useState<InactivityTimeoutSeconds>(defaultInactivityTimeout);
  const [ready, setReady] = useState(false);
  const version = useRef(0);
  const pendingWrite = useRef(Promise.resolve());

  useEffect(() => {
    let disposed = false;
    let settled = false;
    const startVersion = version.current;
    const settle = (value: string | null) => {
      if (disposed || settled) return;
      settled = true;
      clearTimeout(timer);
      if (version.current === startVersion) update(parseInactivityTimeout(value));
      setReady(true);
    };
    // Fail closed to the default on a stalled device read; never wait indefinitely at launch.
    const timer = setTimeout(() => settle(null), readDeadlineMs);
    void SecureStore.getItemAsync(preferenceKey).then(settle, () => settle(null));
    return () => { disposed = true; clearTimeout(timer); };
  }, []);

  const setSeconds = useCallback((next: InactivityTimeoutSeconds): Promise<void> => {
    if (!inactivityTimeoutOptions.some((option) => option.seconds === next)) {
      return Promise.reject(new Error('Unsupported inactivity timeout.'));
    }
    version.current += 1;
    const write = pendingWrite.current.then(async () => {
      await SecureStore.setItemAsync(preferenceKey, String(next));
      update(next);
    });
    pendingWrite.current = write.catch(() => undefined);
    return write;
  }, []);

  const preference = useMemo(() => ({ seconds, ready, setSeconds }), [seconds, ready, setSeconds]);
  return <InactivityTimeoutContext.Provider value={preference}>{children}</InactivityTimeoutContext.Provider>;
}

export function useInactivityTimeout(): InactivityTimeoutPreference {
  const preference = useContext(InactivityTimeoutContext);
  if (!preference) throw new Error('Inactivity timeout preference is unavailable.');
  return preference;
}
