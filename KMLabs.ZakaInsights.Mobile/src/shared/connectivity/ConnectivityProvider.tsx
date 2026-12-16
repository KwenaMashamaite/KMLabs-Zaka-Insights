import * as Network from 'expo-network';
import { createContext, type ReactNode, useContext, useEffect, useRef } from 'react';
import { isOfflineState } from './deviceNetwork';

type Subscribe = (listener: () => void) => () => void;
const Reconnect = createContext<Subscribe>(() => () => undefined);

/** Watch native connectivity once. Only a known offline-to-online transition triggers retry. */
export function ConnectivityProvider({ children }: { children: ReactNode }) {
  const offline = useRef<boolean | undefined>(undefined);
  const listeners = useRef(new Set<() => void>());
  const subscribe = useRef<Subscribe>((listener) => {
    listeners.current.add(listener);
    return () => { listeners.current.delete(listener); };
  }).current;

  useEffect(() => {
    let active = true;
    let observedEvent = false;
    const update = (state: Network.NetworkState) => {
      if (!active) return;
      const next = isOfflineState(state);
      const connected = state.isInternetReachable === true ||
        (state.isConnected === true && state.isInternetReachable !== false);
      if (!next && !connected) return;
      const reconnected = offline.current === true && !next;
      offline.current = next;
      if (reconnected) listeners.current.forEach(listener => listener());
    };
    const subscription = Network.addNetworkStateListener(state => {
      observedEvent = true;
      update(state);
    });
    void Network.getNetworkStateAsync().then(state => {
      if (!observedEvent) update(state);
    }).catch(() => undefined);
    return () => {
      active = false;
      subscription.remove();
    };
  }, []);

  return <Reconnect.Provider value={subscribe}>{children}</Reconnect.Provider>;
}

/** Subscribe only for safe, explicitly chosen recovery. Mutation notices never call this hook. */
export function useOnReconnect(callback: () => void, enabled = true) {
  const subscribe = useContext(Reconnect);
  const latest = useRef(callback);
  latest.current = callback;
  useEffect(() => enabled ? subscribe(() => latest.current()) : undefined, [enabled, subscribe]);
}
